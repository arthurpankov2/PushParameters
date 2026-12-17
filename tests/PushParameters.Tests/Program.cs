using PushParameters.Logic;

int failures = 0;
void Check(string name, bool ok)
{
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name}");
    if (!ok) failures++;
}

// ---------- RunWalker ----------
// Graph: C1 = selected conduit. C=conduit, F=fitting, J=junction box, T=cable tray, E=equipment
//   C1 - F1 - C2 - F2 - C3
//   C2 - J1 - C9            (J1 is a junction box: walk must stop there, C9 not reached)
//   C3 - T1                 (other category)
//   F2 - C4 - F3 - C2       (loop back to C2)
//   C5 isolated
var edges = new (string, string)[]
{
    ("C1","F1"),("F1","C2"),("C2","F2"),("F2","C3"),
    ("C2","J1"),("J1","C9"),
    ("C3","T1"),
    ("F2","C4"),("C4","F3"),("F3","C2"),
};
var adj = new Dictionary<string, List<string>>();
foreach (var (a, b) in edges)
{
    (adj.TryGetValue(a, out var la) ? la : adj[a] = new()).Add(b);
    (adj.TryGetValue(b, out var lb) ? lb : adj[b] = new()).Add(a);
}
IEnumerable<string> N(string n) => adj.TryGetValue(n, out var l) ? l : Enumerable.Empty<string>();
bool IsRun(string n) => n[0] is 'C' or 'F';

var run = RunWalker.Walk("C1", N, IsRun).OrderBy(x => x).ToList();
Check("walk finds whole conduit/fitting run", run.SequenceEqual(new[] { "C2", "C3", "C4", "F1", "F2", "F3" }));
Check("walk excludes start element", !run.Contains("C1"));
Check("walk stops at junction box (C9 beyond J1 not reached)", !run.Contains("J1") && !run.Contains("C9"));
Check("walk stops at cable tray", !run.Contains("T1"));
Check("walk terminates on loops, no duplicates", run.Count == run.Distinct().Count());
Check("isolated conduit not reached", !run.Contains("C5"));
Check("unconnected start gives empty run", RunWalker.Walk("C5", N, IsRun).Count == 0);

// ---------- ParamRules ----------
var g1 = Guid.NewGuid(); var g2 = Guid.NewGuid();
ParamInfo P(ParamKind k, string name, ValueKind s = ValueKind.String, string? v = "x", bool ro = false, bool has = true, Guid? g = null)
    => new(k, g ?? Guid.Empty, name, s, ro, has, s == ValueKind.String ? v : null);

var sharedSrc = P(ParamKind.Shared, "AWP_Area", g: g1);
var projSrc = P(ParamKind.Project, "Circuit Tag");
var commSrc = P(ParamKind.Comments, "Comments");

Check("shared with value is pushable", ParamRules.IsPushableSource(sharedSrc));
Check("project with value is pushable", ParamRules.IsPushableSource(projSrc));
Check("Comments is pushable", ParamRules.IsPushableSource(commSrc));
Check("built-in (Mark/size/offset/level...) is NOT pushable", !ParamRules.IsPushableSource(P(ParamKind.OtherBuiltIn, "Mark")));
Check("empty string is NOT pushable", !ParamRules.IsPushableSource(P(ParamKind.Shared, "A", v: "", g: g1)));
Check("null string is NOT pushable", !ParamRules.IsPushableSource(P(ParamKind.Shared, "A", v: null, g: g1)));
Check("no value (HasValue=false) is NOT pushable", !ParamRules.IsPushableSource(P(ParamKind.Project, "N", ValueKind.Integer, has: false)));
Check("integer with value is pushable", ParamRules.IsPushableSource(P(ParamKind.Project, "N", ValueKind.Integer)));

Check("shared matches same GUID", ParamRules.IsMatchingTarget(sharedSrc, P(ParamKind.Shared, "AWP_Area", g: g1)));
Check("shared matches same GUID even if renamed", ParamRules.IsMatchingTarget(sharedSrc, P(ParamKind.Shared, "Other name", g: g1)));
Check("shared does NOT match other GUID with same name", !ParamRules.IsMatchingTarget(sharedSrc, P(ParamKind.Shared, "AWP_Area", g: g2)));
Check("shared does NOT match project param with same name", !ParamRules.IsMatchingTarget(sharedSrc, P(ParamKind.Project, "AWP_Area")));
Check("project matches same name", ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Project, "Circuit Tag")));
Check("project name match is case-sensitive", !ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Project, "circuit tag")));
Check("project does NOT match shared param with same name", !ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Shared, "Circuit Tag", g: g1)));
Check("Comments matches Comments", ParamRules.IsMatchingTarget(commSrc, P(ParamKind.Comments, "Comments")));
Check("Comments does NOT match project param named Comments", !ParamRules.IsMatchingTarget(commSrc, P(ParamKind.Project, "Comments")));
Check("read-only target rejected", !ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Project, "Circuit Tag", ro: true)));
Check("different storage type rejected", !ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Project, "Circuit Tag", ValueKind.Integer)));
Check("built-in target never matched", !ParamRules.IsMatchingTarget(P(ParamKind.OtherBuiltIn, "Mark"), P(ParamKind.OtherBuiltIn, "Mark")));
Check("empty target value is still a valid target", ParamRules.IsMatchingTarget(projSrc, P(ParamKind.Project, "Circuit Tag", v: "", has: false)));

Console.WriteLine(failures == 0 ? "ALL TESTS PASSED" : $"{failures} TEST(S) FAILED");
return failures == 0 ? 0 : 1;
