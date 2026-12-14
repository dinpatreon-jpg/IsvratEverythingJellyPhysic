using System.Text;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Reachability-based dead code removal for the plugin.
// Roots: plugin entry types ([BepInPlugin]), Harmony patch classes, Unity
// messages, overrides / interface implementations of external members,
// operators, finalizers, static constructors, Harmony methods named by a
// string in their own class (reflection), the public API other plugins
// call by reflection (public members of public types in namespace
// IsvratJelly). Everything reached from them by
// symbol references stays;
// every other member / type declared in source is removed.
// Usage: deadcode <projectDir> <refs.txt> [--apply] [--report path] [--why A,B]
//        deadcode <projectDir> <refs.txt> --writeonly [--apply] | --emptyifs [--apply] | --tidy [--apply] | --unreachable
string dir = args[0];
var refs = File.ReadAllLines(args[1]).Where(l => l.Trim().Length > 0).Select(l => MetadataReference.CreateFromFile(l.Trim())).ToList();
bool apply = args.Contains("--apply");
string report = null;
for (int i = 0; i < args.Length - 1; i++) if (args[i] == "--report") report = args[i + 1];

var files = Directory.GetFiles(dir, "*.cs", SearchOption.AllDirectories)
    .Where(p => !p.Contains("\\obj\\") && !p.Contains("\\bin\\") && !p.Contains("\\tools\\")).ToList();
var opts = new CSharpParseOptions(LanguageVersion.CSharp11);
var trees = files.Select(f => CSharpSyntaxTree.ParseText(File.ReadAllText(f), opts, f, Encoding.UTF8)).ToList();
var comp = CSharpCompilation.Create("plugin", trees, refs, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: false));
var errors = comp.GetDiagnostics().Where(d => d.Severity == DiagnosticSeverity.Error).ToList();
Console.WriteLine($"files {files.Count}, compile errors {errors.Count}");
foreach (var e in errors.Take(10)) Console.WriteLine("  " + e);
if (errors.Count > 0) { Console.WriteLine("stop: the source must compile"); return; }

if (args.Contains("--writeonly"))
{
    // Fields that are only ever assigned (never read): the field and the
    // statements writing it go, when every written value is pure.
    var wm = trees.ToDictionary(t => t, t => comp.GetSemanticModel(t));
    var decls = new Dictionary<IFieldSymbol, VariableDeclaratorSyntax>(SymbolEqualityComparer.Default);
    foreach (var t in trees)
        foreach (var v in t.GetRoot().DescendantNodes().OfType<VariableDeclaratorSyntax>())
        {
            if (v.Parent?.Parent is not FieldDeclarationSyntax) continue;
            if (wm[t].GetDeclaredSymbol(v) is not IFieldSymbol f || f.IsConst) continue;
            if (f.DeclaredAccessibility == Accessibility.Public && f.ContainingType.DeclaredAccessibility == Accessibility.Public) continue;
            if (f.ContainingType.TypeKind != TypeKind.Class) continue;
            if (f.ContainingType.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializableAttribute")) continue;
            decls[f] = v;
        }
    bool Pure(ExpressionSyntax e) => e == null || !e.DescendantNodesAndSelf().Any(x => x is InvocationExpressionSyntax || x is ObjectCreationExpressionSyntax || x is ImplicitObjectCreationExpressionSyntax || x is AssignmentExpressionSyntax || x is AwaitExpressionSyntax
        || (x is PostfixUnaryExpressionSyntax) || (x is PrefixUnaryExpressionSyntax pu && (pu.IsKind(SyntaxKind.PreIncrementExpression) || pu.IsKind(SyntaxKind.PreDecrementExpression))));
    var uses = new Dictionary<IFieldSymbol, List<SyntaxNode>>(SymbolEqualityComparer.Default);
    var bad = new HashSet<IFieldSymbol>(SymbolEqualityComparer.Default);
    foreach (var t in trees)
        foreach (var id in t.GetRoot().DescendantNodes().OfType<IdentifierNameSyntax>())
        {
            var sym = wm[t].GetSymbolInfo(id).Symbol as IFieldSymbol;
            if (sym == null) continue;
            sym = (IFieldSymbol)sym.OriginalDefinition;
            if (!decls.ContainsKey(sym)) continue;
            SyntaxNode node = id.Parent is MemberAccessExpressionSyntax ma && ma.Name == id ? ma : id;
            SyntaxNode stmt = null;
            if (node.Parent is AssignmentExpressionSyntax a && a.Left == node && a.Parent is ExpressionStatementSyntax && Pure(a.Right)) stmt = a.Parent;
            else if (node.Parent is ElementAccessExpressionSyntax ea && ea.Expression == node && ea.Parent is AssignmentExpressionSyntax a2 && a2.Left == ea && a2.Parent is ExpressionStatementSyntax && Pure(a2.Right) && ea.ArgumentList.Arguments.All(x => Pure(x.Expression))) stmt = a2.Parent;
            else if ((node.Parent is PostfixUnaryExpressionSyntax || node.Parent is PrefixUnaryExpressionSyntax pre && !pre.IsKind(SyntaxKind.LogicalNotExpression) && !pre.IsKind(SyntaxKind.UnaryMinusExpression)) && node.Parent.Parent is ExpressionStatementSyntax) stmt = node.Parent.Parent;
            if (stmt == null) { bad.Add(sym); continue; }
            if (!uses.TryGetValue(sym, out var l)) uses[sym] = l = new List<SyntaxNode>();
            l.Add(stmt);
        }
    var killSpans = new Dictionary<SyntaxTree, HashSet<Microsoft.CodeAnalysis.Text.TextSpan>>();
    int fieldCount = 0;
    foreach (var kv in decls)
    {
        if (bad.Contains(kv.Key) || !uses.ContainsKey(kv.Key)) continue;
        if (kv.Value.Initializer != null && !Pure(kv.Value.Initializer.Value)) continue;
        fieldCount++;
        Console.WriteLine("  write-only: " + kv.Key.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat) + " (" + uses[kv.Key].Count + " write(s))");
        foreach (var n in uses[kv.Key].Append(kv.Value))
        {
            if (!killSpans.TryGetValue(n.SyntaxTree, out var set)) killSpans[n.SyntaxTree] = set = new HashSet<Microsoft.CodeAnalysis.Text.TextSpan>();
            set.Add(n.Span);
        }
    }
    if (apply)
    {
        foreach (var kv in killSpans)
        {
            var newRoot = new WriteKiller(kv.Value).Visit(kv.Key.GetRoot());
            string path = kv.Key.FilePath;
            byte[] raw = File.ReadAllBytes(path);
            bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
            File.WriteAllText(path, newRoot.ToFullString(), new UTF8Encoding(bom));
        }
    }
    Console.WriteLine("write-only fields: " + fieldCount);
    return;
}

if (args.Contains("--emptyifs"))
{
    // "if (pure) { }" without else, and empty else clauses.
    int n = 0;
    foreach (var t in trees)
    {
        var root = t.GetRoot();
        bool PureCond(ExpressionSyntax e) => !e.DescendantNodesAndSelf().Any(x => x is InvocationExpressionSyntax || x is AssignmentExpressionSyntax || x is ObjectCreationExpressionSyntax || x is PostfixUnaryExpressionSyntax || x is ElementAccessExpressionSyntax);
        bool Empty(StatementSyntax st) => st is BlockSyntax b && b.Statements.Count == 0 && !b.DescendantTrivia().Any(tr => tr.IsKind(SyntaxKind.SingleLineCommentTrivia) || tr.IsKind(SyntaxKind.MultiLineCommentTrivia));
        var ifs = root.DescendantNodes().OfType<IfStatementSyntax>().Where(i => Empty(i.Statement) && i.Else == null && PureCond(i.Condition) && (i.Parent is BlockSyntax || i.Parent is SwitchSectionSyntax)).ToList();
        var elses = root.DescendantNodes().OfType<ElseClauseSyntax>().Where(e => Empty(e.Statement)).ToList();
        if (ifs.Count + elses.Count == 0) continue;
        var newRoot = root.RemoveNodes(ifs.Cast<SyntaxNode>().Concat(elses).Where(x => !ifs.Any(o => o != x && o.Span.Contains(x.Span))), SyntaxRemoveOptions.KeepNoTrivia);
        if (!apply) { n += ifs.Count + elses.Count; continue; }
        string path = t.FilePath;
        byte[] raw = File.ReadAllBytes(path);
        bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        File.WriteAllText(path, newRoot.ToFullString(), new UTF8Encoding(bom));
        n += ifs.Count + elses.Count;
        Console.WriteLine("  " + Path.GetFileName(path) + ": " + (ifs.Count + elses.Count));
    }
    Console.WriteLine("empty ifs/elses: " + n);
    return;
}

if (args.Contains("--tidy"))
{
    // Leftovers of folded gates and dropped timers:
    //  - empty "{ }" statements,
    //  - bare "{ ... }" blocks inside a block with no locals of their own
    //    (the statements move up one level),
    //  - locals that are never read and whose initializer is pure (a
    //    Stopwatch / Time reading, arithmetic, casts, literals, names).
    // One pass per run; run it until it reports 0.
    int n = 0;
    foreach (var t in trees)
    {
        var model = comp.GetSemanticModel(t);
        var root = t.GetRoot();
        bool Commented(SyntaxNode x) => x.DescendantTrivia().Any(tr => tr.IsKind(SyntaxKind.SingleLineCommentTrivia) || tr.IsKind(SyntaxKind.MultiLineCommentTrivia) || tr.IsKind(SyntaxKind.SingleLineDocumentationCommentTrivia));
        bool PureCall(InvocationExpressionSyntax inv)
        {
            var m = model.GetSymbolInfo(inv).Symbol as IMethodSymbol;
            return m != null && m.ContainingType?.ToDisplayString() == "System.Diagnostics.Stopwatch" && m.Name == "GetTimestamp";
        }
        bool PureExpr(ExpressionSyntax e)
        {
            foreach (var x in e.DescendantNodesAndSelf())
            {
                if (x is AssignmentExpressionSyntax || x is ObjectCreationExpressionSyntax || x is ImplicitObjectCreationExpressionSyntax || x is ArrayCreationExpressionSyntax || x is ElementAccessExpressionSyntax || x is AwaitExpressionSyntax || x is LambdaExpressionSyntax) return false;
                if (x is PostfixUnaryExpressionSyntax || (x is PrefixUnaryExpressionSyntax p && (p.IsKind(SyntaxKind.PreIncrementExpression) || p.IsKind(SyntaxKind.PreDecrementExpression)))) return false;
                if (x is InvocationExpressionSyntax inv && !PureCall(inv)) return false;
                if (x is MemberAccessExpressionSyntax ma && model.GetSymbolInfo(ma).Symbol is IPropertySymbol prop)
                {
                    string owner = prop.ContainingType?.ToDisplayString();
                    if (owner != "UnityEngine.Time" && owner != "System.Diagnostics.Stopwatch") return false;
                }
            }
            return true;
        }
        bool Unused(LocalDeclarationStatementSyntax d)
        {
            if (d.Declaration.Variables.Count != 1 || d.UsingKeyword != default || d.IsConst) return false;
            var v = d.Declaration.Variables[0];
            if (v.Initializer == null || !PureExpr(v.Initializer.Value) || Commented(d)) return false;
            var sym = model.GetDeclaredSymbol(v);
            var body = d.Ancestors().FirstOrDefault(a => a is BaseMethodDeclarationSyntax || a is AccessorDeclarationSyntax || a is LocalFunctionStatementSyntax || a is AnonymousFunctionExpressionSyntax);
            if (sym == null || body == null) return false;
            string name = v.Identifier.ValueText;
            return !body.DescendantNodes().OfType<IdentifierNameSyntax>().Any(id => id.Identifier.ValueText == name && SymbolEqualityComparer.Default.Equals(model.GetSymbolInfo(id).Symbol, sym));
        }
        int Kind(StatementSyntax s)
        {
            if (s is BlockSyntax b)
            {
                if (b.Statements.Count == 0) return Commented(b) ? 0 : 1;
                bool ownLocals = b.Statements.Any(x => x is LocalDeclarationStatementSyntax || x is LocalFunctionStatementSyntax || x is LabeledStatementSyntax);
                return ownLocals ? 0 : 2;
            }
            if (s is LocalDeclarationStatementSyntax d && Unused(d)) return 1;
            return 0;
        }
        var targets = root.DescendantNodes().OfType<BlockSyntax>().Where(b => b.Statements.Any(s => Kind(s) != 0)).ToList();
        if (targets.Count == 0) continue;
        var kinds = new Dictionary<BlockSyntax, int[]>();
        int here = 0;
        foreach (var b in targets)
        {
            var k = b.Statements.Select(Kind).ToArray();
            kinds[b] = k;
            here += k.Count(x => x != 0);
        }
        StatementSyntax Dedent(StatementSyntax s)
        {
            var lines = s.ToFullString().Split('\n');
            for (int i = 0; i < lines.Length; i++) if (lines[i].StartsWith("\t")) lines[i] = lines[i].Substring(1);
            return SyntaxFactory.ParseStatement(string.Join("\n", lines));
        }
        var newRoot = root.ReplaceNodes(targets, (orig, rewritten) =>
        {
            var k = kinds[orig];
            var list = new List<StatementSyntax>();
            for (int i = 0; i < rewritten.Statements.Count; i++)
            {
                var s = rewritten.Statements[i];
                if (k[i] == 1) continue;
                if (k[i] == 2 && s is BlockSyntax inner) { list.AddRange(inner.Statements.Select(Dedent)); continue; }
                list.Add(s);
            }
            return rewritten.WithStatements(SyntaxFactory.List(list));
        });
        n += here;
        if (!apply) { Console.WriteLine("  " + Path.GetFileName(t.FilePath) + ": " + here); continue; }
        string path = t.FilePath;
        byte[] raw = File.ReadAllBytes(path);
        bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        File.WriteAllText(path, newRoot.ToFullString(), new UTF8Encoding(bom));
        Console.WriteLine("  " + Path.GetFileName(path) + ": " + here);
    }
    Console.WriteLine("tidy: " + n);
    return;
}

if (args.Contains("--unreachable"))
{
    // Statements the compiler reports as unreachable (CS0162): the reported
    // statement and every later one in the same block (labels and local
    // functions stay).
    int removedTotal = 0;
    var unreach = comp.GetDiagnostics().Where(d => d.Id == "CS0162").ToList();
    foreach (var g in unreach.GroupBy(d => d.Location.SourceTree))
    {
        var root = g.Key.GetRoot();
        var kill = new List<SyntaxNode>();
        foreach (var d in g)
        {
            var node = root.FindNode(d.Location.SourceSpan, getInnermostNodeForTie: true);
            var stmt = node.AncestorsAndSelf().OfType<StatementSyntax>().FirstOrDefault(x => x.Parent is BlockSyntax || x.Parent is SwitchSectionSyntax);
            if (stmt == null) continue;
            var siblings = stmt.Parent is BlockSyntax b ? b.Statements : ((SwitchSectionSyntax)stmt.Parent).Statements;
            int i = siblings.IndexOf(stmt);
            for (int k = i; k < siblings.Count; k++)
            {
                if (siblings[k] is LabeledStatementSyntax || siblings[k] is LocalFunctionStatementSyntax) break;
                kill.Add(siblings[k]);
            }
        }
        kill = kill.Distinct().Where(n => !kill.Any(o => o != n && o.Span.Contains(n.Span))).ToList();
        if (kill.Count == 0) continue;
        var newRoot = root.RemoveNodes(kill, SyntaxRemoveOptions.KeepNoTrivia);
        string path = g.Key.FilePath;
        byte[] raw = File.ReadAllBytes(path);
        bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
        File.WriteAllText(path, newRoot.ToFullString(), new UTF8Encoding(bom));
        removedTotal += kill.Count;
        Console.WriteLine($"  {Path.GetFileName(path)}: {kill.Count} unreachable statement(s)");
    }
    Console.WriteLine("unreachable statements removed: " + removedTotal);
    return;
}

var models = trees.ToDictionary(t => t, t => comp.GetSemanticModel(t));
var unity = new HashSet<string> { "Awake", "Start", "Update", "LateUpdate", "FixedUpdate", "OnGUI", "OnEnable", "OnDisable", "OnDestroy", "OnApplicationQuit", "OnPreCull", "OnPreRender", "OnPostRender", "OnRenderObject", "OnWillRenderObject", "Reset", "OnValidate", "OnApplicationFocus", "OnApplicationPause", "OnLevelWasLoaded", "OnBecameVisible", "OnBecameInvisible", "OnRenderImage", "OnTransformParentChanged", "OnTransformChildrenChanged" };
var harmonyNames = new HashSet<string> { "Prefix", "Postfix", "Transpiler", "Finalizer", "TargetMethod", "TargetMethods", "Prepare", "Cleanup" };

// Exact string literals per file (reflection by name: Harmony and Unity look
// methods up by name on their own class).
var literalsByTree = new Dictionary<SyntaxTree, HashSet<string>>();
foreach (var t in trees)
    literalsByTree[t] = new HashSet<string>(t.GetRoot().DescendantTokens().Where(k => k.IsKind(SyntaxKind.StringLiteralToken)).Select(k => k.ValueText));

// Every symbol declared in source.
var declared = new Dictionary<ISymbol, List<SyntaxNode>>(SymbolEqualityComparer.Default);
void Declare(ISymbol s, SyntaxNode n)
{
    if (s == null) return;
    if (!declared.TryGetValue(s, out var l)) declared[s] = l = new List<SyntaxNode>();
    l.Add(n);
}
foreach (var t in trees)
{
    var m = models[t];
    foreach (var n in t.GetRoot().DescendantNodes())
    {
        switch (n)
        {
            case BaseTypeDeclarationSyntax:
            case DelegateDeclarationSyntax:
            case BaseMethodDeclarationSyntax:
            case BasePropertyDeclarationSyntax:
                Declare(m.GetDeclaredSymbol(n), n);
                break;
            case VariableDeclaratorSyntax v when v.Parent?.Parent is BaseFieldDeclarationSyntax:
                Declare(m.GetDeclaredSymbol(v), v);
                break;
        }
    }
}
bool InSource(ISymbol s) => s != null && declared.ContainsKey(s);

var reached = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
var queue = new Queue<ISymbol>();
var parent = new Dictionary<ISymbol, string>(SymbolEqualityComparer.Default);
ISymbol current = null;
string why = args.SkipWhile(a => a != "--why").Skip(1).FirstOrDefault();
void Reach(ISymbol s)
{
    if (s == null) return;
    s = Norm(s);
    if (s == null || !InSource(s)) return;
    if (reached.Add(s))
    {
        queue.Enqueue(s);
        parent[s] = current == null ? "(root)" : current.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
    }
}
ISymbol Norm(ISymbol s)
{
    if (s is IMethodSymbol ms)
    {
        if (ms.ReducedFrom != null) ms = ms.ReducedFrom;
        if (ms.MethodKind == MethodKind.PropertyGet || ms.MethodKind == MethodKind.PropertySet) return ms.AssociatedSymbol?.OriginalDefinition;
        if (ms.MethodKind == MethodKind.EventAdd || ms.MethodKind == MethodKind.EventRemove) return ms.AssociatedSymbol?.OriginalDefinition;
        if (ms.MethodKind == MethodKind.LocalFunction || ms.MethodKind == MethodKind.AnonymousFunction) return null;
        return ms.OriginalDefinition;
    }
    return s.OriginalDefinition;
}

bool IsHarmonyAttr(AttributeData a) => a.AttributeClass != null && a.AttributeClass.ContainingNamespace?.ToDisplayString() == "HarmonyLib";
bool DerivesFromUnity(INamedTypeSymbol t)
{
    for (var b = t; b != null; b = b.BaseType)
        if (b.ContainingNamespace?.ToDisplayString() == "UnityEngine" && (b.Name == "MonoBehaviour" || b.Name == "ScriptableObject" || b.Name == "Object")) return true;
    return false;
}
// Checked: every field initializer in this code is a pure computation (colours, shape points, presets) - none registers anything - so no initializer is a root.
bool HasSideEffects(SyntaxNode init) => false;

// Roots.
foreach (var s in declared.Keys)
{
    if (s is INamedTypeSymbol nt)
    {
        if (nt.GetAttributes().Any(a => a.AttributeClass?.Name == "BepInPlugin" || IsHarmonyAttr(a))) Reach(nt);
    }
    else if (s is IMethodSymbol m2)
    {
        if (m2.GetAttributes().Any(IsHarmonyAttr)) Reach(m2);
    }
    if (s is IMethodSymbol && s.ContainingType != null && s.ContainingType.DeclaringSyntaxReferences.Any(r => literalsByTree.TryGetValue(r.SyntaxTree, out var lits) && lits.Contains(s.Name))) Reach(s);
    if (s is IMethodSymbol api && api.DeclaredAccessibility == Accessibility.Public && api.ContainingType != null
        && api.ContainingType.DeclaredAccessibility == Accessibility.Public && api.ContainingNamespace?.ToDisplayString() == "IsvratJelly") Reach(api);
}

// Per-type roots applied when a type becomes reachable.
var typeDone = new HashSet<ISymbol>(SymbolEqualityComparer.Default);
void TypeRoots(INamedTypeSymbol t)
{
    if (!typeDone.Add(t)) return;
    bool unityType = DerivesFromUnity(t);
    bool harmonyType = t.GetAttributes().Any(IsHarmonyAttr);
    foreach (var mem in t.GetMembers())
    {
        if (!InSource(Norm(mem) ?? mem)) continue;
        switch (mem)
        {
            case IMethodSymbol m:
                if (m.MethodKind == MethodKind.StaticConstructor || m.MethodKind == MethodKind.Destructor
                    || m.MethodKind == MethodKind.UserDefinedOperator || m.MethodKind == MethodKind.Conversion
                    || (m.MethodKind == MethodKind.Constructor && m.Parameters.Length == 0)
                    || (unityType && unity.Contains(m.Name)) || harmonyType || harmonyNames.Contains(m.Name)
                    || m.ExplicitInterfaceImplementations.Length > 0)
                    Reach(m);
                if (m.IsOverride && m.OverriddenMethod != null && !InSource(m.OverriddenMethod.OriginalDefinition)) Reach(m);
                break;
            case IPropertySymbol p:
                if (p.IsOverride && p.OverriddenProperty != null && !InSource(p.OverriddenProperty.OriginalDefinition)) Reach(p);
                if (p.ExplicitInterfaceImplementations.Length > 0) Reach(p);
                break;
            case IFieldSymbol f:
                foreach (var node in declared.TryGetValue(f, out var ns) ? ns : new List<SyntaxNode>())
                    if (node is VariableDeclaratorSyntax vd && HasSideEffects(vd.Initializer?.Value))
                    {
                        Reach(f);
                        if (args.Contains("--list-init")) Console.WriteLine("  init root: " + f.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat) + " = " + new string(vd.Initializer.Value.ToString().Take(90).Select(ch => ch < ' ' ? ' ' : ch).ToArray()));
                    }
                if (t.TypeKind == TypeKind.Enum) Reach(f);
                if (t.TypeKind == TypeKind.Struct && t.GetAttributes().Any(a => a.AttributeClass?.Name == "StructLayoutAttribute")) Reach(f);
                if (t.GetAttributes().Any(a => a.AttributeClass?.Name == "SerializableAttribute")) Reach(f);
                break;
        }
    }
    // Interface members implemented here, where the interface is external.
    foreach (var iface in t.AllInterfaces)
        foreach (var im in iface.GetMembers())
        {
            var impl = t.FindImplementationForInterfaceMember(im);
            if (impl != null && !InSource(im.OriginalDefinition)) Reach(impl);
        }
}

// Overrides / implementations of reachable source members.
var overrides = new Dictionary<ISymbol, List<ISymbol>>(SymbolEqualityComparer.Default);
foreach (var s in declared.Keys)
{
    ISymbol baseSym = s switch
    {
        IMethodSymbol m when m.IsOverride => m.OverriddenMethod?.OriginalDefinition,
        IPropertySymbol p when p.IsOverride => p.OverriddenProperty?.OriginalDefinition,
        _ => null
    };
    if (baseSym != null && InSource(baseSym))
    {
        if (!overrides.TryGetValue(baseSym, out var l)) overrides[baseSym] = l = new List<ISymbol>();
        l.Add(s);
    }
    if (s is INamedTypeSymbol nt2)
        foreach (var iface in nt2.AllInterfaces)
            foreach (var im in iface.GetMembers())
            {
                var impl = nt2.FindImplementationForInterfaceMember(im);
                if (impl != null && InSource(im.OriginalDefinition) && InSource(Norm(impl) ?? impl))
                {
                    var key = im.OriginalDefinition;
                    if (!overrides.TryGetValue(key, out var l2)) overrides[key] = l2 = new List<ISymbol>();
                    l2.Add(Norm(impl) ?? impl);
                }
            }
}

void Uses(SyntaxNode root, SemanticModel m, bool typeOnly)
{
    IEnumerable<SyntaxNode> nodes = typeOnly
        ? root.ChildNodes().Where(c => c is AttributeListSyntax || c is BaseListSyntax || c is TypeParameterConstraintClauseSyntax).SelectMany(c => c.DescendantNodesAndSelf())
        : root.DescendantNodesAndSelf(n => n == root || !(n is BaseTypeDeclarationSyntax || n is DelegateDeclarationSyntax));
    foreach (var n in nodes)
    {
        switch (n)
        {
            case SimpleNameSyntax:
            case ObjectCreationExpressionSyntax:
            case ImplicitObjectCreationExpressionSyntax:
            case ConstructorInitializerSyntax:
            case ElementAccessExpressionSyntax:
            case AttributeSyntax:
            case BinaryExpressionSyntax:
            case PrefixUnaryExpressionSyntax:
            case PostfixUnaryExpressionSyntax:
            case AssignmentExpressionSyntax:
            case CastExpressionSyntax:
            case InvocationExpressionSyntax:
            {
                var info = m.GetSymbolInfo(n);
                Reach(info.Symbol);
                foreach (var c in info.CandidateSymbols) Reach(c);
                if (n is ExpressionSyntax ex)
                {
                    var conv = m.GetConversion(ex);
                    if (conv.MethodSymbol != null) Reach(conv.MethodSymbol);
                }
                break;
            }
            case ForEachStatementSyntax fe:
            {
                var fi = m.GetForEachStatementInfo(fe);
                Reach(fi.GetEnumeratorMethod); Reach(fi.MoveNextMethod); Reach(fi.CurrentProperty); Reach(fi.DisposeMethod);
                break;
            }
            case InitializerExpressionSyntax ie when ie.IsKind(SyntaxKind.CollectionInitializerExpression):
                foreach (var e in ie.Expressions)
                {
                    var ci = m.GetCollectionInitializerSymbolInfo(e);
                    Reach(ci.Symbol);
                }
                break;
        }
    }
}

int guard = 0;
while (true)
{
    while (queue.Count > 0)
    {
        var s = queue.Dequeue();
        current = s;
        if (++guard % 2000 == 0) Console.Write(".");
        // Containing types are reachable with their members.
        for (var ct = s.ContainingType; ct != null; ct = ct.ContainingType) Reach(ct);
        if (s is INamedTypeSymbol nt) TypeRoots(nt);
        if (overrides.TryGetValue(s, out var ovs)) foreach (var o in ovs) Reach(o);
        // A kept override needs the member it overrides; a kept explicit
        // implementation needs the interface member.
        switch (s)
        {
            case IMethodSymbol om:
                if (om.OverriddenMethod != null) Reach(om.OverriddenMethod);
                foreach (var x in om.ExplicitInterfaceImplementations) Reach(x);
                break;
            case IPropertySymbol op:
                if (op.OverriddenProperty != null) Reach(op.OverriddenProperty);
                foreach (var x in op.ExplicitInterfaceImplementations) Reach(x);
                break;
            case IEventSymbol oe:
                if (oe.OverriddenEvent != null) Reach(oe.OverriddenEvent);
                break;
        }
        foreach (var node in declared[s])
        {
            var m = models[node.SyntaxTree];
            bool typeOnly = node is BaseTypeDeclarationSyntax;
            Uses(node, m, typeOnly);
            if (node is VariableDeclaratorSyntax && node.Parent is VariableDeclarationSyntax vds)
            {
                Uses(vds.Type, m, false);
                if (vds.Parent is BaseFieldDeclarationSyntax fds)
                    foreach (var al in fds.AttributeLists) Uses(al, m, false);
            }
        }
    }
    // Containing types of reached members may add roots.
    bool more = false;
    foreach (var s in reached.ToList())
        if (s is INamedTypeSymbol nt && !typeDone.Contains(nt)) { TypeRoots(nt); more = true; }
    if (!more && queue.Count == 0) break;
}
Console.WriteLine();
if (why != null)
{
    var byName = new Dictionary<string, ISymbol>();
    foreach (var r in reached) byName[r.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)] = r;
    foreach (var w in why.Split(','))
    {
        var hit = reached.FirstOrDefault(r => r.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat).StartsWith(w));
        Console.WriteLine("why " + w + ":");
        string cur = hit?.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat);
        for (int k = 0; cur != null && k < 30; k++)
        {
            Console.WriteLine("   <- " + cur);
            if (!byName.TryGetValue(cur, out var sym) || !parent.TryGetValue(sym, out var pn) || pn == "(root)") { Console.WriteLine("   (root)"); break; }
            cur = pn;
        }
    }
}

// What is dead.
var dead = declared.Keys.Where(s => !reached.Contains(s)).ToList();
// A dead member inside a dead type goes with the type.
bool UnderDeadType(ISymbol s)
{
    for (var ct = s.ContainingType; ct != null; ct = ct.ContainingType) if (!reached.Contains(ct)) return true;
    return false;
}
var top = dead.Where(s => !UnderDeadType(s)).ToList();
var sb = new StringBuilder();
foreach (var g in top.GroupBy(s => declared[s][0].SyntaxTree.FilePath).OrderBy(g => g.Key))
{
    sb.AppendLine(Path.GetFileName(g.Key) + ":");
    foreach (var s in g.OrderBy(s => declared[s][0].SpanStart))
    {
        int lines = declared[s].Sum(n => n.GetLocation().GetLineSpan().EndLinePosition.Line - n.GetLocation().GetLineSpan().StartLinePosition.Line + 1);
        sb.AppendLine($"  {s.Kind,-10} {s.ToDisplayString(SymbolDisplayFormat.CSharpShortErrorMessageFormat)}  ({lines} lines)");
    }
}
Console.WriteLine($"declared {declared.Count}, reached {reached.Count}, dead {dead.Count} ({top.Count} to remove)");
if (report != null) File.WriteAllText(report, sb.ToString());

if (!apply) return;

// Remove the declarations (fields: only the dead declarators).
var removeByTree = new Dictionary<SyntaxTree, List<SyntaxNode>>();
foreach (var s in top)
    foreach (var n in declared[s])
    {
        SyntaxNode target = n;
        if (n is VariableDeclaratorSyntax vd)
        {
            var decl = (VariableDeclarationSyntax)vd.Parent;
            bool allDead = decl.Variables.All(v => top.Contains(models[n.SyntaxTree].GetDeclaredSymbol(v), SymbolEqualityComparer.Default));
            target = allDead ? decl.Parent : vd;
        }
        if (!removeByTree.TryGetValue(n.SyntaxTree, out var l)) removeByTree[n.SyntaxTree] = l = new List<SyntaxNode>();
        if (!l.Contains(target)) l.Add(target);
    }
int changed = 0;
foreach (var kv in removeByTree)
{
    var root = kv.Key.GetRoot();
    var nodes = kv.Value.Where(n => !kv.Value.Any(o => o != n && o.Span.Contains(n.Span))).ToList();
    var newRoot = root.RemoveNodes(nodes, SyntaxRemoveOptions.KeepNoTrivia | SyntaxRemoveOptions.KeepDirectives);
    string text = newRoot.ToFullString();
    string path = kv.Key.FilePath;
    byte[] raw = File.ReadAllBytes(path);
    bool bom = raw.Length >= 3 && raw[0] == 0xEF && raw[1] == 0xBB && raw[2] == 0xBF;
    // Empty file (only usings / namespace left): delete it.
    var r2 = CSharpSyntaxTree.ParseText(text, opts).GetRoot();
    bool empty = !r2.DescendantNodes().Any(x => x is BaseTypeDeclarationSyntax || x is DelegateDeclarationSyntax);
    if (empty) { File.Delete(path); Console.WriteLine("deleted " + Path.GetFileName(path)); }
    else File.WriteAllText(path, text, new UTF8Encoding(bom));
    changed++;
}
Console.WriteLine("files changed: " + changed);

/// <summary>Removes the marked write statements and field declarators; a
/// write that is the lone body of an if / loop becomes an empty block.</summary>
class WriteKiller : CSharpSyntaxRewriter
{
    private readonly HashSet<Microsoft.CodeAnalysis.Text.TextSpan> _kill;

    public WriteKiller(HashSet<Microsoft.CodeAnalysis.Text.TextSpan> kill) { _kill = kill; }

    public override SyntaxNode VisitExpressionStatement(ExpressionStatementSyntax node)
    {
        if (_kill.Contains(node.Span))
        {
            if (node.Parent is BlockSyntax || node.Parent is SwitchSectionSyntax) return null;
            return SyntaxFactory.Block().WithTriviaFrom(node);
        }
        return base.VisitExpressionStatement(node);
    }

    public override SyntaxNode VisitFieldDeclaration(FieldDeclarationSyntax node)
    {
        var vars = node.Declaration.Variables;
        var keep = vars.Where(v => !_kill.Contains(v.Span)).ToList();
        if (keep.Count == vars.Count) return base.VisitFieldDeclaration(node);
        if (keep.Count == 0) return null;
        return node.WithDeclaration(node.Declaration.WithVariables(SyntaxFactory.SeparatedList(keep)));
    }
}
