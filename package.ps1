# Build and verify a portable Windows release without touching the running app.
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.IO.Compression.FileSystem
$dist = Join-Path $PSScriptRoot 'dist'
$name = 'ViewsCalendar-win-x64.zip'
$work = Join-Path $dist ('stage-' + [guid]::NewGuid().ToString('N'))
$app = Join-Path $work 'ViewsCalendar'
$zip = Join-Path $work $name
$check = Join-Path $work 'check'
Push-Location -LiteralPath $PSScriptRoot
try {
    New-Item -ItemType Directory -Path "$app\art","$app\data\fonts" -Force | Out-Null
    & .\build.ps1 -OutputFile "$app\ViewsCalendar.exe"
    Copy-Item -LiteralPath '每日风景日历.md','docs\快速开始.txt' -Destination $app
    Copy-Item -LiteralPath 'data\cities.tsv','data\names.tsv','data\places.tsv','data\map.bin' -Destination "$app\data"
    Copy-Item -LiteralPath 'src\lib\Apache-2.0.txt' -Destination "$app\data\ZXing-Apache-2.0.txt"
    Copy-Item -Path 'data\fonts\*.ttf','data\fonts\*-OFL.txt' -Destination "$app\data\fonts"
    Get-ChildItem -LiteralPath art -File | Where-Object Name -Match '^(\d{2}|\d{4}-\d{2}-\d{2})\.png$' |
        Copy-Item -Destination "$app\art"

    # Keep one top-level directory and mark Chinese entry names as UTF-8.
    [IO.Compression.ZipFile]::CreateFromDirectory($app,$zip,[IO.Compression.CompressionLevel]::Optimal,$true,[Text.Encoding]::UTF8)
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$check)
    $unpacked = Join-Path $check 'ViewsCalendar'
    $process = Start-Process -FilePath "$unpacked\ViewsCalendar.exe" -WorkingDirectory $unpacked -ArgumentList '--check' -WindowStyle Hidden -Wait -PassThru
    $result = Get-Content -LiteralPath "$unpacked\preview\result.txt" -Raw -Encoding UTF8
    if ($process.ExitCode -ne 0 -or $result -notlike 'OK -*') { throw $result }
    Write-Output $result

    $hash = (Get-FileHash -LiteralPath $zip -Algorithm SHA256).Hash.ToLowerInvariant()
    Move-Item -LiteralPath $zip -Destination "$dist\$name" -Force
    Set-Content -LiteralPath "$dist\$name.sha256" -Value "$hash  $name" -Encoding ASCII
    Write-Output "$dist\$name  SHA256 $hash"
} finally {
    Pop-Location
    if ((Test-Path -LiteralPath $work) -and
        (Split-Path -Parent (Resolve-Path -LiteralPath $work).Path) -eq $dist -and
        (Split-Path -Leaf $work) -match '^stage-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
