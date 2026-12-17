using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Autodesk.Revit.Attributes;
using Autodesk.Revit.DB;
using Autodesk.Revit.DB.Electrical;
using Autodesk.Revit.UI;
using PushParameters.Logic;

namespace PushParameters
{
    /// <summary>
    /// Copies the shared/project parameters and Comments of one selected conduit
    /// to every conduit and conduit fitting connected to it in the same run.
    /// </summary>
    [Transaction(TransactionMode.Manual)]
    [Regeneration(RegenerationOption.Manual)]
    public class PushCommand : IExternalCommand
    {
        internal const string Title = "Push Parameters";
        internal const string NoSelectionText = "select a parameter first"; // user's exact text

        public Result Execute(ExternalCommandData commandData, ref string message, ElementSet elements)
        {
            UIDocument? uidoc = commandData.Application.ActiveUIDocument;
            if (uidoc == null) return Result.Cancelled;
            Document doc = uidoc.Document;

            // 1. Selection: exactly one Conduit.
            ICollection<ElementId> selIds = uidoc.Selection.GetElementIds();
            Conduit? source = selIds.Count == 1 ? doc.GetElement(selIds.First()) as Conduit : null;
            if (source == null)
            {
                TaskDialog.Show(Title, NoSelectionText);
                return Result.Cancelled;
            }

            // 2. Walk the run through conduits and conduit fittings only.
            List<ElementId> runIds = RunWalker.Walk(
                source.Id,
                id => ConnectedElementIds(doc.GetElement(id)),
                id => IsConduitOrFitting(doc.GetElement(id)));

            // 3. Source parameters that qualify.
            List<(Parameter P, ParamInfo Info)> sourceParams = new();
            foreach (Parameter p in source.Parameters)
            {
                ParamInfo info = Describe(p);
                if (ParamRules.IsPushableSource(info)) sourceParams.Add((p, info));
            }

            if (runIds.Count == 0 || sourceParams.Count == 0)
            {
                TaskDialog.Show(Title, runIds.Count == 0
                    ? "No connected conduits or conduit fittings were found on this conduit's run. Nothing changed."
                    : "The selected conduit has no filled shared/project parameters or Comments to push. Nothing changed.");
                return Result.Succeeded;
            }

            // 4. Push in one transaction.
            int conduitsUpdated = 0, fittingsUpdated = 0, unchanged = 0, valuesWritten = 0;
            var skipped = new List<string>();

            using (var t = new Transaction(doc, Title))
            {
                t.Start();
                foreach (ElementId id in runIds)
                {
                    Element target = doc.GetElement(id);
                    string label = $"{target.Category?.Name} {id.Value}";

                    if (doc.IsWorkshared)
                    {
                        CheckoutStatus status = WorksharingUtils.GetCheckoutStatus(doc, id, out string owner);
                        if (status == CheckoutStatus.OwnedByOtherUser)
                        {
                            skipped.Add($"{label}: owned by {owner}");
                            continue;
                        }
                    }

                    int written = 0;
                    var failed = new List<string>();
                    foreach (var (srcP, srcInfo) in sourceParams)
                    {
                        Parameter? tgtP = FindTarget(target, srcInfo);
                        if (tgtP == null) continue;
                        try
                        {
                            if (CopyValue(srcP, tgtP)) written++;
                        }
                        catch (Exception ex)
                        {
                            failed.Add($"{srcInfo.Name} ({ex.Message})");
                        }
                    }

                    if (failed.Count > 0) skipped.Add($"{label}: could not set {string.Join(", ", failed)}");

                    if (written > 0)
                    {
                        valuesWritten += written;
                        if (target is Conduit) conduitsUpdated++; else fittingsUpdated++;
                    }
                    else if (failed.Count == 0) unchanged++;
                }

                if (valuesWritten > 0) t.Commit(); else t.RollBack();
            }

            // 5. Summary.
            var sb = new StringBuilder();
            sb.AppendLine($"Run found: {runIds.Count} connected element(s).");
            sb.AppendLine($"Updated: {conduitsUpdated} conduit(s), {fittingsUpdated} fitting(s).");
            sb.AppendLine($"Parameter values written: {valuesWritten} (from {sourceParams.Count} source parameter(s): {string.Join(", ", sourceParams.Select(s => s.Info.Name))}).");
            if (unchanged > 0) sb.AppendLine($"Already matching or no matching parameter: {unchanged} element(s).");
            sb.AppendLine($"Skipped: {skipped.Count}");
            foreach (string s in skipped.Take(25)) sb.AppendLine("  - " + s);
            if (skipped.Count > 25) sb.AppendLine($"  ... and {skipped.Count - 25} more");

            var td = new TaskDialog(Title)
            {
                MainInstruction = valuesWritten > 0 ? "Parameters pushed" : "Nothing changed",
                MainContent = sb.ToString(),
            };
            td.Show();
            return Result.Succeeded;
        }

        // ---------- run walk helpers ----------

        private static bool IsConduitOrFitting(Element? e)
        {
            BuiltInCategory? bic = e?.Category?.BuiltInCategory;
            return bic == BuiltInCategory.OST_Conduit || bic == BuiltInCategory.OST_ConduitFitting;
        }

        private static ConnectorManager? GetConnectorManager(Element? e) => e switch
        {
            MEPCurve curve => curve.ConnectorManager,
            FamilyInstance fi => fi.MEPModel?.ConnectorManager,
            _ => null,
        };

        private static IEnumerable<ElementId> ConnectedElementIds(Element? e)
        {
            ConnectorManager? cm = GetConnectorManager(e);
            if (e == null || cm == null) yield break;

            foreach (Connector c in cm.Connectors)
            {
                if (c.ConnectorType == ConnectorType.Logical) continue;
                if (!c.IsConnected) continue;
                foreach (Connector r in c.AllRefs)
                {
                    if (r.ConnectorType == ConnectorType.Logical) continue;
                    Element? owner = r.Owner;
                    if (owner == null || owner.Id == e.Id) continue;
                    yield return owner.Id;
                }
            }
        }

        // ---------- parameter helpers ----------

        internal static ParamInfo Describe(Parameter p)
        {
            ParamKind kind;
            Guid guid = Guid.Empty;
            if (p.IsShared)
            {
                kind = ParamKind.Shared;
                guid = p.GUID;
            }
            else if (p.Definition is InternalDefinition idef && idef.BuiltInParameter != BuiltInParameter.INVALID)
            {
                kind = idef.BuiltInParameter == BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS
                    ? ParamKind.Comments
                    : ParamKind.OtherBuiltIn;
            }
            else if (p.Element?.Document?.GetElement(p.Id) is ParameterElement)
            {
                kind = ParamKind.Project; // non-shared project parameter (has a ParameterElement in the project)
            }
            else
            {
                kind = ParamKind.OtherBuiltIn; // e.g. a fitting family's own non-shared family parameter: never touched
            }

            ValueKind storage = p.StorageType switch
            {
                StorageType.String => ValueKind.String,
                StorageType.Integer => ValueKind.Integer,
                StorageType.Double => ValueKind.Double,
                StorageType.ElementId => ValueKind.ElementId,
                _ => ValueKind.None,
            };

            return new ParamInfo(kind, guid, p.Definition?.Name ?? "", storage, p.IsReadOnly, p.HasValue,
                storage == ValueKind.String ? p.AsString() : null);
        }

        private static Parameter? FindTarget(Element target, ParamInfo src)
        {
            IEnumerable<Parameter> candidates = src.Kind switch
            {
                ParamKind.Shared => new[] { target.get_Parameter(src.SharedGuid) },
                ParamKind.Comments => new[] { target.get_Parameter(BuiltInParameter.ALL_MODEL_INSTANCE_COMMENTS) },
                _ => target.GetParameters(src.Name),
            };
            return candidates.FirstOrDefault(p => p != null && ParamRules.IsMatchingTarget(src, Describe(p)));
        }

        /// <summary>Copies the value; returns true only when the target value actually changed.</summary>
        private static bool CopyValue(Parameter src, Parameter tgt)
        {
            switch (src.StorageType)
            {
                case StorageType.String:
                    string? s = src.AsString();
                    if (tgt.AsString() == s) return false;
                    return tgt.Set(s);
                case StorageType.Integer:
                    int i = src.AsInteger();
                    if (tgt.HasValue && tgt.AsInteger() == i) return false;
                    return tgt.Set(i);
                case StorageType.Double:
                    double d = src.AsDouble();
                    if (tgt.HasValue && Math.Abs(tgt.AsDouble() - d) < 1e-9) return false;
                    return tgt.Set(d);
                case StorageType.ElementId:
                    ElementId eid = src.AsElementId();
                    if (eid.Equals(tgt.AsElementId())) return false;
                    return tgt.Set(eid);
                default:
                    return false;
            }
        }
    }
}
