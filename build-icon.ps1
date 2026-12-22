$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
$csc = @("$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe","$env:WINDIR\Microsoft.NET\Framework\v4.0.30319\csc.exe") | Where-Object { Test-Path -LiteralPath $_ } | Select-Object -First 1
if(-not $csc){throw 'Windows .NET Framework compiler not found.'}
$packer = Join-Path $root 'tools\IconPacker.exe'
& $csc /nologo /target:exe /reference:System.Drawing.dll "/out:$packer" "$root\tools\IconPacker.cs"
if($LASTEXITCODE -ne 0){throw 'Icon packer compilation failed.'}
& $packer "$root\assets\savitar-logo.png" "$root\app.ico"
if($LASTEXITCODE -ne 0){throw 'Icon generation failed.'}

