# Lưu ảnh giới thiệu nền trong suốt cho README và trang Store, lấy app từ gói Store.
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
$shots = "$root\dist\screenshots\pictures"
New-Item -ItemType Directory -Force $shots | Out-Null
Copy-Item "$root\dist\WindowIsland-Store.msix" "$root\dist\store.zip"
Expand-Archive "$root\dist\store.zip" "$root\dist\store" -Force
foreach ($lang in "en", "vi") {
    foreach ($state in "collapsed", "peek", "media", "notes", "clock", "alarms", "stats", "shelf", "settings") {
        Start-Process "$root\dist\store\DynamicIsland.exe" "--demo $state $lang `"$shots\$lang-$state.png`"" -Wait
        if (-not (Test-Path "$shots\$lang-$state.png")) { throw "FAIL thiếu ảnh $lang-$state" }
    }
}
Write-Host "OK   18 ảnh giới thiệu"
