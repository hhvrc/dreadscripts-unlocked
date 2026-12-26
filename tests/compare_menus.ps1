param(
    [Parameter(Mandatory)][string] $UnityEditor,
    [Parameter(Mandatory)][string] $Project
)
$ErrorActionPreference = 'Stop'
$editorDir = Split-Path -Parent $UnityEditor
Add-Type -Path (Join-Path $editorDir 'Data/il2cpp/build/deploy/Mono.Cecil.dll')

# Read attributes without executing any original plugin code or initialization hooks.
function Read-UnityMenuItems([string] $File) {
    $assembly = [Mono.Cecil.AssemblyDefinition]::ReadAssembly((Resolve-Path -LiteralPath $File).Path)
    try {
        foreach ($type in $assembly.MainModule.GetTypes()) {
            foreach ($method in $type.Methods) {
                foreach ($attribute in $method.CustomAttributes) {
                    if ($attribute.AttributeType.FullName -ne 'UnityEditor.MenuItem') { continue }
                    $arguments = $attribute.ConstructorArguments
                    $role = if ($arguments.Count -gt 1 -and $arguments[1].Value) { "validator" } else { "command" }
                    $priority = if ($arguments.Count -gt 2) { $arguments[2].Value } else { "default" }
                    "$role [$priority] $($arguments[0].Value)"
                }
            }
        }
    } finally { $assembly.Dispose() }
}

foreach ($name in 'ControllerEditor', 'ADOverhaul') {
    $original = if ($name -eq 'ADOverhaul') { 'ADOverhaul2022' } else { $name }
    $reference = @(Read-UnityMenuItems "$PSScriptRoot/../reverse-engineering/binaries/$original.dll" | Sort-Object)
    $candidate = @(Read-UnityMenuItems "$Project/Library/ScriptAssemblies/DreadScripts.$name.dll" | Sort-Object)
    if (!$reference.Count) { throw "No reference commands found for $name" }
    foreach ($path in $reference) {
        if (@($candidate | Where-Object { $_ -ceq $path }).Count -ne 1) {
            throw "Missing or repeated registration $path"
        }
        "PASS $path"
    }
    $commands = @($reference | Where-Object { $_.StartsWith("command ") }).Count
    "$name matched $commands commands and $($reference.Count - $commands) validators including priorities and shortcuts"
}
