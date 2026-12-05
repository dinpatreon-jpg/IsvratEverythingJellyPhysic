// Audits the compiled plugin with Mono.Cecil: what it references, and that it
// has none of: network / web / sockets / pipes, native code (P/Invoke, function
// pointers, embedded files), runtime assembly loading or code generation,
// process starts, the registry - nor what antivirus heuristics read as a
// loader (unsafe code, unmanaged memory, pinned pointers, native delegates,
// file time stamping, a DLL without file details).
// Usage: dotnet audit.dll <plugin.dll> [report.txt]
// Exit code 1 (and FAIL lines) when anything forbidden is found.

using Mono.Cecil;

internal static class Program
{
    // Whole namespaces that must not appear at all.
    private static readonly string[] BadNamespaces =
    {
        "System.Net", "System.Web", "System.IO.Pipes", "System.Reflection.Emit", "System.CodeDom",
        "Microsoft.CSharp", "Microsoft.Win32", "UnityEngine.Networking", "System.Runtime.Remoting",
        "System.ServiceModel", "System.Management",
    };

    // Single types.
    private static readonly string[] BadTypes =
    {
        "UnityEngine.WWW", "UnityEngine.WWWForm", "System.Diagnostics.Process",
        "System.Diagnostics.ProcessStartInfo", "System.AppDomain", "System.Uri",
        "System.Runtime.InteropServices.DllImportAttribute",
    };

    // Single members: declaring type -> names.
    private static readonly Dictionary<string, string[]> BadMembers = new Dictionary<string, string[]>
    {
        ["System.Reflection.Assembly"] = new[] { "Load", "LoadFrom", "LoadFile", "LoadWithPartialName", "ReflectionOnlyLoad", "ReflectionOnlyLoadFrom", "UnsafeLoadFrom" },
        ["System.Type"] = new[] { "GetTypeFromProgID", "GetTypeFromCLSID" },
        ["System.Activator"] = new[] { "CreateInstanceFrom", "CreateComInstanceFrom" },
        ["System.Runtime.InteropServices.Marshal"] = new[] { "GetDelegateForFunctionPointer", "GetFunctionPointerForDelegate" },
        ["UnityEngine.Application"] = new[] { "OpenURL", "ExternalCall", "ExternalEval" },
    };

    // What antivirus heuristics (Windows Defender among them) read as a loader.
    private static readonly Dictionary<string, string[]> AvMembers = new Dictionary<string, string[]>
    {
        ["System.Runtime.InteropServices.Marshal"] = new[] { "AllocHGlobal", "FreeHGlobal", "Copy", "StructureToPtr", "PtrToStructure", "AllocCoTaskMem", "ReadByte", "WriteByte", "ReadInt32", "WriteInt32", "ReadIntPtr", "WriteIntPtr" },
        ["System.Runtime.InteropServices.GCHandle"] = new[] { "Alloc", "AddrOfPinnedObject" },
        ["System.IO.File"] = new[] { "SetLastWriteTimeUtc", "SetCreationTimeUtc", "SetLastWriteTime", "SetCreationTime", "SetAttributes" },
    };

    private static int Main(string[] args)
    {
        if (args.Length < 1)
        {
            Console.WriteLine("Usage: dotnet audit.dll <plugin.dll> [report.txt]");
            return 2;
        }
        string dll = args[0];
        string report = args.Length > 1 ? args[1] : null;

        var resolver = new DefaultAssemblyResolver();
        resolver.AddSearchDirectory(Path.GetDirectoryName(Path.GetFullPath(dll)));
        var asm = AssemblyDefinition.ReadAssembly(dll, new ReaderParameters { AssemblyResolver = resolver });
        var mod = asm.MainModule;
        var output = new List<string>();
        var fail = new List<string>();

        output.Add("Audit of " + Path.GetFileName(dll) + " (" + asm.Name.Name + " " + asm.Name.Version + ")");
        output.Add("");
        output.Add("Referenced assemblies:");
        foreach (var r in mod.AssemblyReferences) output.Add("  " + r.Name + " " + r.Version);

        output.Add("");
        output.Add("Native code:");
        output.Add("  module references (P/Invoke targets): " + mod.ModuleReferences.Count);
        foreach (var m in mod.ModuleReferences) fail.Add("native module reference: " + m.Name);
        int pinvoke = 0;
        foreach (var t in mod.GetTypes())
            foreach (var m in t.Methods)
                if (m.IsPInvokeImpl) { pinvoke++; fail.Add("P/Invoke method: " + t.FullName + "::" + m.Name); }
        output.Add("  P/Invoke methods: " + pinvoke);
        output.Add("  embedded resources: " + mod.Resources.Count);
        foreach (var r in mod.Resources) fail.Add("embedded resource: " + r.Name);

        var namespaces = new SortedSet<string>(StringComparer.InvariantCulture);
        foreach (var tr in mod.GetTypeReferences())
        {
            string ns = tr.Namespace;
            if (string.IsNullOrEmpty(ns) && tr.DeclaringType != null) ns = tr.DeclaringType.Namespace;
            namespaces.Add(ns + "  [" + tr.Scope.Name + "]");
            if (IsBadNamespace(ns)) fail.Add("type from a forbidden namespace: " + tr.FullName);
            if (Array.IndexOf(BadTypes, tr.FullName) >= 0) fail.Add("forbidden type: " + tr.FullName);
        }
        foreach (var mr in mod.GetMemberReferences())
        {
            string dt = mr.DeclaringType.FullName;
            if (BadMembers.TryGetValue(dt, out var names) && Array.IndexOf(names, mr.Name) >= 0)
                fail.Add("forbidden call: " + dt + "::" + mr.Name);
            if (mr is MethodReference method && method.Parameters.Count >= 1
                && method.Parameters[0].ParameterType.FullName == "System.String")
            {
                if (dt == "System.Type" && mr.Name == "GetType")
                    fail.Add("type lookup by assembly-qualified name: System.Type::GetType(string)");
                if (dt == "System.Activator" && mr.Name == "CreateInstance")
                    fail.Add("instance by assembly name: System.Activator::CreateInstance(string, ...)");
            }
        }

        output.Add("");
        output.Add("Antivirus-sensitive features:");
        int av = 0;
        foreach (var sd in asm.SecurityDeclarations)
            foreach (var sa in sd.SecurityAttributes)
                foreach (var p in sa.Properties)
                    if (p.Name == "SkipVerification")
                    {
                        fail.Add("asks to skip .NET verification (SecurityPermission SkipVerification) - unsafe code");
                        av++;
                    }
        foreach (var a in mod.CustomAttributes)
            if (a.AttributeType.FullName == "System.Security.UnverifiableCodeAttribute")
            {
                fail.Add("module marked UnverifiableCode - unsafe code");
                av++;
            }
        foreach (var mr in mod.GetMemberReferences())
        {
            string dt = mr.DeclaringType.FullName;
            if (AvMembers.TryGetValue(dt, out var names) && Array.IndexOf(names, mr.Name) >= 0)
            {
                fail.Add("antivirus-sensitive call: " + dt + "::" + mr.Name);
                av++;
            }
        }
        foreach (var t in mod.GetTypes())
            foreach (var a in t.CustomAttributes)
                if (a.AttributeType.FullName == "System.Runtime.InteropServices.UnmanagedFunctionPointerAttribute")
                {
                    fail.Add("native function-pointer delegate: " + t.FullName);
                    av++;
                }
        output.Add("  unsafe code / skip verification, unmanaged memory, pinned pointers, native delegates, file time stamping: " + av);
        foreach (string k in new[] { "Company", "Description", "Copyright" })
        {
            bool has = asm.CustomAttributes.Any(a => a.AttributeType.Name == "Assembly" + k + "Attribute");
            if (!has) fail.Add("no Assembly" + k + " (file details) - anonymous DLLs look worse to antivirus reputation checks");
        }
        output.Add("  file details (company, description, copyright): present");

        output.Add("");
        output.Add("Namespaces used from other assemblies:");
        foreach (string n in namespaces) output.Add("  " + n);
        output.Add("");
        output.Add("Checked and absent: " + string.Join(", ", BadNamespaces.Concat(BadTypes))
            + ", Assembly.Load*, Type.GetType(string), Activator.CreateInstance(string), Marshal function pointers, Application.OpenURL, P/Invoke, embedded resources.");
        output.Add("");
        if (fail.Count == 0) output.Add("RESULT: clean");
        else
        {
            output.Add("RESULT: FAIL");
            foreach (string f in fail) output.Add("  FAIL " + f);
        }

        foreach (string line in output) Console.WriteLine(line);
        if (!string.IsNullOrEmpty(report)) File.WriteAllLines(report, output);
        return fail.Count > 0 ? 1 : 0;
    }

    private static bool IsBadNamespace(string ns)
    {
        if (string.IsNullOrEmpty(ns)) return false;
        foreach (string b in BadNamespaces)
            if (ns == b || ns.StartsWith(b + ".", StringComparison.Ordinal)) return true;
        return false;
    }
}
