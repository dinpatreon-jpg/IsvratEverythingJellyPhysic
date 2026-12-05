# Audits the compiled plugin with Mono.Cecil (BepInEx\core\Mono.Cecil.dll):
# what it references, and that it has none of: network / web / sockets / pipes,
# native code (P/Invoke, function pointers, embedded files), runtime assembly
# loading or code generation, process starts, the registry.
# Usage: powershell -ExecutionPolicy Bypass -File audit_dll.ps1 <plugin.dll> <Mono.Cecil.dll> [report.txt]
# Exit code 1 (and FAIL lines) when anything forbidden is found.
param([string]$dll, [string]$cecil, [string]$report = "")
$ErrorActionPreference = "Stop"
[void][System.Reflection.Assembly]::LoadFrom($cecil)

$asm = [Mono.Cecil.AssemblyDefinition]::ReadAssembly($dll)
$mod = $asm.MainModule
$out = New-Object System.Collections.Generic.List[string]
$fail = New-Object System.Collections.Generic.List[string]

# Whole namespaces that must not appear at all.
$badNs = @("System.Net", "System.Web", "System.IO.Pipes", "System.Reflection.Emit", "System.CodeDom",
           "Microsoft.CSharp", "Microsoft.Win32", "UnityEngine.Networking", "System.Runtime.Remoting",
           "System.ServiceModel", "System.Management")
# Single types.
$badTypes = @("UnityEngine.WWW", "UnityEngine.WWWForm", "System.Diagnostics.Process",
              "System.Diagnostics.ProcessStartInfo", "System.AppDomain", "System.Uri",
              "System.Runtime.InteropServices.DllImportAttribute")
# Single members (declaring type :: name).
$badMembers = @{
  "System.Reflection.Assembly" = @("Load", "LoadFrom", "LoadFile", "LoadWithPartialName", "ReflectionOnlyLoad", "ReflectionOnlyLoadFrom", "UnsafeLoadFrom")
  "System.Type" = @("GetTypeFromProgID", "GetTypeFromCLSID")
  "System.Activator" = @("CreateInstanceFrom", "CreateComInstanceFrom")
  "System.Runtime.InteropServices.Marshal" = @("GetDelegateForFunctionPointer", "GetFunctionPointerForDelegate")
  "UnityEngine.Application" = @("OpenURL", "ExternalCall", "ExternalEval")
}

function Test-Ns([string]$ns) {
  foreach ($b in $badNs) { if ($ns -eq $b -or $ns.StartsWith($b + ".")) { return $true } }
  return $false
}

$out.Add("Audit of $([System.IO.Path]::GetFileName($dll)) ($($asm.Name.Name) $($asm.Name.Version))")
$out.Add("")
$out.Add("Referenced assemblies:")
foreach ($r in $mod.AssemblyReferences) { $out.Add("  $($r.Name) $($r.Version)") }

$out.Add("")
$out.Add("Native code:")
$out.Add("  module references (P/Invoke targets): $($mod.ModuleReferences.Count)")
foreach ($m in $mod.ModuleReferences) { $fail.Add("native module reference: $($m.Name)") }
$pinv = 0
foreach ($t in $mod.GetTypes()) { foreach ($m in $t.Methods) { if ($m.IsPInvokeImpl) { $pinv++; $fail.Add("P/Invoke method: $($t.FullName)::$($m.Name)") } } }
$out.Add("  P/Invoke methods: $pinv")
$out.Add("  embedded resources: $($mod.Resources.Count)")
foreach ($r in $mod.Resources) { $fail.Add("embedded resource: $($r.Name)") }

$nsUsed = New-Object System.Collections.Generic.SortedSet[string]
foreach ($tr in $mod.GetTypeReferences()) {
  $ns = $tr.Namespace
  if ([string]::IsNullOrEmpty($ns) -and $tr.DeclaringType -ne $null) { $ns = $tr.DeclaringType.Namespace }
  [void]$nsUsed.Add("$ns  [$($tr.Scope.Name)]")
  if (Test-Ns $ns) { $fail.Add("type from a forbidden namespace: $($tr.FullName)") }
  if ($badTypes -contains $tr.FullName) { $fail.Add("forbidden type: $($tr.FullName)") }
}
foreach ($mr in $mod.GetMemberReferences()) {
  $dt = $mr.DeclaringType.FullName
  if ($badMembers.ContainsKey($dt) -and ($badMembers[$dt] -contains $mr.Name)) { $fail.Add("forbidden call: $dt::$($mr.Name)") }
  if ($dt -eq "System.Type" -and $mr.Name -eq "GetType" -and $mr -is [Mono.Cecil.MethodReference] -and $mr.Parameters.Count -ge 1 -and $mr.Parameters[0].ParameterType.FullName -eq "System.String") {
    $fail.Add("type lookup by assembly-qualified name: System.Type::GetType(string)")
  }
  if ($dt -eq "System.Activator" -and $mr.Name -eq "CreateInstance" -and $mr -is [Mono.Cecil.MethodReference] -and $mr.Parameters.Count -ge 1 -and $mr.Parameters[0].ParameterType.FullName -eq "System.String") {
    $fail.Add("instance by assembly name: System.Activator::CreateInstance(string, ...)")
  }
}

# What antivirus heuristics read as a loader (release 1.0.2, after Windows
# Defender flagged the DLL): a request to skip .NET verification (unsafe code),
# unmanaged memory, pinned pointers, native function-pointer delegates.
$out.Add("")
$out.Add("Antivirus-sensitive features:")
$avCount = 0
foreach ($sd in $asm.SecurityDeclarations) { foreach ($sa in $sd.SecurityAttributes) { foreach ($pr in $sa.Properties) { if ($pr.Name -eq "SkipVerification") { $fail.Add("asks to skip .NET verification (SecurityPermission SkipVerification) - unsafe code"); $avCount++ } } } }
foreach ($a in $mod.CustomAttributes) { if ($a.AttributeType.FullName -eq "System.Security.UnverifiableCodeAttribute") { $fail.Add("module marked UnverifiableCode - unsafe code"); $avCount++ } }
$avMembers = @{
  "System.Runtime.InteropServices.Marshal" = @("AllocHGlobal", "FreeHGlobal", "Copy", "StructureToPtr", "PtrToStructure", "AllocCoTaskMem", "ReadByte", "WriteByte", "ReadInt32", "WriteInt32", "ReadIntPtr", "WriteIntPtr")
  "System.Runtime.InteropServices.GCHandle" = @("Alloc", "AddrOfPinnedObject")
  "System.IO.File" = @("SetLastWriteTimeUtc", "SetCreationTimeUtc", "SetLastWriteTime", "SetCreationTime", "SetAttributes")
}
foreach ($mr in $mod.GetMemberReferences()) {
  $dt = $mr.DeclaringType.FullName
  if ($avMembers.ContainsKey($dt) -and ($avMembers[$dt] -contains $mr.Name)) { $fail.Add("antivirus-sensitive call: $dt::$($mr.Name)"); $avCount++ }
}
foreach ($t in $mod.GetTypes()) { foreach ($a in $t.CustomAttributes) { if ($a.AttributeType.FullName -eq "System.Runtime.InteropServices.UnmanagedFunctionPointerAttribute") { $fail.Add("native function-pointer delegate: $($t.FullName)"); $avCount++ } } }
$out.Add("  unsafe code / skip verification, unmanaged memory, pinned pointers, native delegates, file time stamping: $avCount")
foreach ($k in @("Company", "Description", "Copyright")) {
  $has = $false
  foreach ($a in $asm.CustomAttributes) { if ($a.AttributeType.Name -eq "Assembly$($k)Attribute") { $has = $true } }
  if (-not $has) { $fail.Add("no Assembly$k (file details) - anonymous DLLs look worse to antivirus reputation checks") }
}
$out.Add("  file details (company, description, copyright): present")

$out.Add("")
$out.Add("Namespaces used from other assemblies:")
foreach ($n in $nsUsed) { $out.Add("  $n") }
$out.Add("")
$out.Add("Checked and absent: " + (($badNs + $badTypes) -join ", ") + ", Assembly.Load*, Type.GetType(string), Activator.CreateInstance(string), Marshal function pointers, Application.OpenURL, P/Invoke, embedded resources.")
$out.Add("")
if ($fail.Count -eq 0) { $out.Add("RESULT: clean") } else { $out.Add("RESULT: FAIL"); foreach ($f in $fail) { $out.Add("  FAIL $f") } }

$out | ForEach-Object { Write-Output $_ }
if ($report) { [System.IO.File]::WriteAllLines($report, $out) }
if ($fail.Count -gt 0) { exit 1 }
