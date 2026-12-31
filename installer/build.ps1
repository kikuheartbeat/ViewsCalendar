# Requires the tools directory from the WiX 3.14.1 NuGet package.
param([Parameter(Mandatory=$true)][string]$WixTools,[switch]$China)
$ErrorActionPreference = 'Stop'
$tools = (Resolve-Path -LiteralPath $WixTools).Path
$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root 'dist'
$work = Join-Path $dist ('msi-' + [guid]::NewGuid().ToString('N'))
$product = if ($China) { 'ViewsCalendarChina' } else { 'ViewsCalendar' }
$name = "$product-Setup-x64.msi"
Add-Type -AssemblyName System.IO.Compression.FileSystem
Push-Location -LiteralPath $root
try {
    $zip = "$dist\$product-win-x64.zip"
    $expected = (Get-Content -LiteralPath "$zip.sha256" -Raw).Split(' ')[0]
    if ((Get-FileHash -LiteralPath $zip).Hash -ne $expected) { throw 'Portable ZIP checksum mismatch' }
    [IO.Compression.ZipFile]::ExtractToDirectory($zip,$work)
    $app = "$work\$product"
    $version = [version](Get-Item -LiteralPath "$app\$product.exe").VersionInfo.FileVersion
    $dirs = [ordered]@{ INSTALLDIR=''; ArtDir='art'; DataDir='data'; FontsDir='data\fonts' }
    $guids = @{
        INSTALLDIR='48BC9236-5C09-4717-A2C7-AF2C2E8453BC'
        ArtDir='EA9C9099-F4A5-4D17-8B78-9F19BDD99811'
        DataDir='58F16BA9-C657-4CB7-B947-1247EA7D46C3'
        FontsDir='580E153E-44B6-41DF-B537-D1E536DED0E5'
    }
    if ($China) {
        $guids = @{
            INSTALLDIR='B30B3815-0B70-4FB1-985D-F42ADB43C9CE'
            ArtDir='A9EE594E-F5FB-4607-AD6E-7CA808A1D006'
            DataDir='E2F77098-CDEF-47B4-85F2-BB0A4DA98DB9'
            FontsDir='59961092-7F8E-47A0-B7CC-0865264270CD'
        }
    }
    $rows = @('<Wix xmlns="http://schemas.microsoft.com/wix/2006/wi"><Fragment><ComponentGroup Id="Payload">')
    foreach ($id in $dirs.Keys) {
        $rows += "<Component Id='$id.files' Directory='$id' Guid='$($guids[$id])'>"
        $rows += "<RegistryValue Root='HKCU' Key='Software\$product\Installer' Name='$id' Type='string' Value='$version' KeyPath='yes' />"
        $rows += "<RemoveFolder Id='$id.cleanup' On='uninstall' />"
        foreach ($file in Get-ChildItem -LiteralPath (Join-Path $app $dirs[$id]) -File) {
            $source = [Security.SecurityElement]::Escape($file.FullName)
            $language = if ($file.Extension -eq '.ttf') { " DefaultLanguage='0'" } else { '' }
            $rows += "<File Source='$source'$language />"
        }
        $rows += '</Component>'
    }
    $rows += '</ComponentGroup></Fragment></Wix>'
    Set-Content -LiteralPath "$work\Files.wxs" -Value $rows -Encoding UTF8
    & "$tools\candle.exe" -nologo -arch x64 "-dProductId=$product" "-dVersion=$($version.ToString(3))" -out "$work\obj\" installer\ViewsCalendar.wxs "$work\Files.wxs"
    if ($LASTEXITCODE) { throw 'WiX compilation failed' }
    & "$tools\light.exe" -nologo -ext WixUIExtension -cultures:zh-CN -spdb -out "$work\$name" "$work\obj\ViewsCalendar.wixobj" "$work\obj\Files.wixobj"
    if ($LASTEXITCODE) { throw 'WiX linking failed' }
    Move-Item -LiteralPath "$work\$name" -Destination "$dist\$name" -Force
    $hash = (Get-FileHash -LiteralPath "$dist\$name").Hash.ToLowerInvariant()
    Set-Content -LiteralPath "$dist\$name.sha256" -Value "$hash  $name" -Encoding ASCII
    Write-Output "$dist\$name  SHA256 $hash"
} finally {
    Pop-Location
    if ((Test-Path -LiteralPath $work) -and
        (Split-Path -Parent (Resolve-Path -LiteralPath $work).Path) -eq $dist -and
        (Split-Path -Leaf $work) -match '^msi-[a-f0-9]{32}$') {
        Remove-Item -LiteralPath $work -Recurse -Force
    }
}
