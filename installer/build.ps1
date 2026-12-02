$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent $PSScriptRoot
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$output = Join-Path $projectRoot 'dist\LaunchKit.exe'
if (-not (Test-Path -LiteralPath $compiler)) { throw 'The built-in Windows C# compiler was not found.' }
& $compiler /nologo /target:winexe /optimize+ /out:$output /reference:System.dll /reference:System.Drawing.dll /reference:System.Windows.Forms.dll /reference:System.Web.Extensions.dll (Join-Path $PSScriptRoot 'Program.cs')
if ($LASTEXITCODE -ne 0) { throw 'LaunchKit.exe compilation failed.' }
Write-Output $output
