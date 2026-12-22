param([switch]$RunTests)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = @(
    "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",
    "$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe"
) | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if (-not $csc) { throw 'Windows .NET Framework C# compiler was not found.' }
$out = Join-Path $root 'build'
New-Item -ItemType Directory -Path $out -Force | Out-Null
$sources = Get-ChildItem -LiteralPath $root -Filter '*.cs' | ForEach-Object { $_.FullName }
$refs = @('/reference:System.Windows.Forms.dll','/reference:System.Drawing.dll','/reference:System.Xml.Linq.dll','/reference:Accessibility.dll')
$common = @('/nologo','/platform:anycpu','/optimize+',"/win32manifest:$root\app.manifest") + $refs
& $csc @common '/target:winexe' "/out:$out\SAVITAR Display Control.exe" "/win32icon:$root\app.ico" @sources
if ($LASTEXITCODE -ne 0) { throw "Build failed ($LASTEXITCODE)" }
if ($RunTests) {
    & $csc @common '/target:exe' "/out:$out\diagnose.exe" @sources
    if ($LASTEXITCODE -ne 0) { throw 'Diagnostic executable build failed.' }
    $testPath = Join-Path $out ('test-settings-' + [Guid]::NewGuid().ToString('N') + '.xml')
    & "$out\diagnose.exe" --selftest $testPath
    if ($LASTEXITCODE -ne 0) { throw 'Self-test failed.' }
    & "$out\diagnose.exe" --diagnose
    if ($LASTEXITCODE -ne 0) { Write-Warning 'No monitor was detected during read-only diagnostics.' }
}
Write-Output "Build complete: $out\SAVITAR Display Control.exe"
