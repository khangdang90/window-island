# Đóng gói thư mục publish\ thành dist\WindowIsland-Store.msix để nộp lên Microsoft Store.
# Gói không cần ký: Store tự ký sau khi duyệt. Cần Windows SDK (có sẵn khi cài Visual Studio).
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$sdk = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64" | Where-Object { Test-Path "$_\makeappx.exe" } | Sort-Object { [version](Split-Path (Split-Path $_) -Leaf) } | Select-Object -Last 1
if (-not $sdk) { throw "Không tìm thấy Windows SDK (makeappx.exe)." }

$stage = Join-Path $root "dist\msix"
Remove-Item $stage -Recurse -Force -ErrorAction Ignore
New-Item -ItemType Directory -Force $stage | Out-Null
Copy-Item "$root\publish\*" $stage -Recurse
Copy-Item "$PSScriptRoot\assets" "$stage\Assets" -Recurse

$version = ([xml](Get-Content "$root\Directory.Build.props" -Raw)).Project.PropertyGroup.Version
$manifest = (Get-Content "$PSScriptRoot\AppxManifest.xml" -Raw).Replace('$version$', $version)
foreach ($value in (Get-Content "$PSScriptRoot\identity.json" -Raw | ConvertFrom-Json).PSObject.Properties) {
    $manifest = $manifest.Replace("`$$($value.Name)`$", [Security.SecurityElement]::Escape($value.Value))
}
Set-Content "$stage\AppxManifest.xml" $manifest -Encoding utf8

# resources.pri giúp Windows chọn đúng cỡ icon theo tỉ lệ màn hình
& "$sdk\makepri.exe" createconfig /cf "$root\dist\pri.xml" /dq en-US /o | Out-Null
& "$sdk\makepri.exe" new /pr $stage /cf "$root\dist\pri.xml" /mn "$stage\AppxManifest.xml" /of "$stage\resources.pri" /o | Out-Null
if ($LASTEXITCODE) { throw "makepri lỗi $LASTEXITCODE" }
& "$sdk\makeappx.exe" pack /d $stage /p "$root\dist\WindowIsland-Store.msix" /o | Select-Object -Last 5
if ($LASTEXITCODE) { throw "makeappx lỗi $LASTEXITCODE" }
Write-Host "OK   gói Store $version"
