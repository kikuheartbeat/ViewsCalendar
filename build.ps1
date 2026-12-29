param([string]$OutputFile='ViewsCalendar.exe')
$ErrorActionPreference = 'Stop'
Set-Location -LiteralPath $PSScriptRoot
$fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$refs = 'WindowsBase','PresentationCore','PresentationFramework','System.Xaml','System.Device' | ForEach-Object {
    $path = Join-Path $fx "WPF\$_.dll"
    if (!(Test-Path $path)) { $path = Join-Path $fx "$_.dll" }
    "/reference:$path"
}
$files = Get-ChildItem -LiteralPath src -Filter '*.cs' | ForEach-Object FullName
$refs += '/reference:Microsoft.CSharp.dll','/reference:src/lib/zxing.dll','/resource:src/lib/zxing.dll,zxing.dll','/resource:src/lib/Apache-2.0.txt,ZXing.LICENSE'
if (Test-Path -LiteralPath 'src/pass.ico') { $refs += '/win32icon:src/pass.ico' }
& "$fx\csc.exe" /nologo /codepage:65001 /target:winexe /optimize+ /platform:x64 "/out:$OutputFile" /reference:System.Core.dll /reference:System.Windows.Forms.dll /reference:System.Drawing.dll @refs @files
if ($LASTEXITCODE) { throw 'Build failed' }
