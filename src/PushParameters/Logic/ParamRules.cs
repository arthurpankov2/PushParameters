using System;

namespace PushParameters.Logic
{
    public enum ParamKind { Shared, Project, Comments, OtherBuiltIn }

    public enum ValueKind { None, String, Integer, Double, ElementId }

    /// <summary>Revit-free snapshot of one instance parameter.</summary>
    public sealed record ParamInfo(
        ParamKind Kind,
        Guid SharedGuid,
        string Name,
        ValueKind Storage,
        bool IsReadOnly,
        bool HasValue,
        string? StringValue);

    /// <summary>Rules that decide which parameters are pushed. Revit-free so they can be unit-tested.</summary>
    public static class ParamRules
    {
        /// <summary>Source parameter qualifies: shared, project or Comments, with a non-empty value.</summary>
        public static bool IsPushableSource(ParamInfo src)
        {
            if (src.Kind == ParamKind.OtherBuiltIn) return false;   // geometry, size, offset, level, system, type, Mark, workset, phase, design option...
            if (src.Storage == ValueKind.None) return false;
            if (!src.HasValue) return false;
            if (src.Storage == ValueKind.String && string.IsNullOrEmpty(src.StringValue)) return false;
            return true;
        }

        /// <summary>Target parameter is the same parameter as the source and can be written.</summary>
        public static bool IsMatchingTarget(ParamInfo src, ParamInfo tgt)
        {
            if (tgt.IsReadOnly) return false;
            if (tgt.Storage != src.Storage) return false;
            if (tgt.Kind != src.Kind) return false;
            return src.Kind switch
            {
                ParamKind.Shared => src.SharedGuid != Guid.Empty && tgt.SharedGuid == src.SharedGuid,
                ParamKind.Project => string.Equals(tgt.Name, src.Name, StringComparison.Ordinal),
                ParamKind.Comments => true,
                _ => false,
            };
        }
    }
}
