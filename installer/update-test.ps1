# Thử nút Cập nhật từ đầu đến cuối: cài một bản "cũ", cho nó tìm bản mới ở máy chủ giả trên máy này, bấm nút, chờ bản mới tự mở.
# publish-old\ là bản biên dịch với Version=0.9.0 và UpdateFeed trỏ về localhost (xem build.yml).
$ErrorActionPreference = "Stop"
. "$PSScriptRoot/test-tools.ps1"
$app = "$env:LOCALAPPDATA\Programs\DynamicIsland\DynamicIsland.exe"
$data = "$env:LOCALAPPDATA\DynamicIsland"
$version = ([xml](Get-Content "Directory.Build.props" -Raw)).Project.PropertyGroup.Version
function Version { (Get-Item $app).VersionInfo.FileVersion }

Remove-Item $data -Recurse -Force -ErrorAction Ignore
Assert ((RunAndWait (Resolve-Path "dist/WindowIsland-Setup.exe") "/VERYSILENT /SUPPRESSMSGBOXES /TASKS=startup" 180) -eq 0) "cài bản để thử cập nhật"
Copy-Item publish-old/* (Split-Path $app) -Recurse -Force
Remove-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run" DynamicIsland   # người dùng đã tắt khởi động cùng Windows
Assert ((Version) -like "0.9.0*") "đang là bản cũ $(Version)"

$web = "dist/web"; New-Item -ItemType Directory -Force $web | Out-Null
Copy-Item dist/WindowIsland-Setup.exe "$web/WindowIsland-Setup-$version.exe"
function Feed($hash) {
    @{ tag_name = "v$version"; assets = @(@{ name = "WindowIsland-Setup-$version.exe"; browser_download_url = "http://localhost:8123/WindowIsland-Setup-$version.exe"; digest = "sha256:$hash" }) } |
        ConvertTo-Json -Depth 5 | Set-Content "$web/latest.json"
}
$server = Start-Process python -ArgumentList "-m http.server 8123 --bind 127.0.0.1 --directory $web" -PassThru -WindowStyle Hidden
function Open-Settings { MoveTo $center 0; MoveTo $center 20; Click; Keys "^7" }
# Bấm Cập nhật, rồi chọn dòng đầu tiên bấm được trong menu ("Cập nhật và mở lại")
function Press-Update($shot) {
    MoveTo ($center + 68) 372; Click; Start-Sleep 3
    Screenshot $shot
    Keys "{DOWN}"; Keys "{ENTER}"
}
function Wait-Updated($old, $how) {
    for ($i = 0; $i -lt 90 -and -not ($old.HasExited -and (Version) -like "$version*" -and (Get-Process DynamicIsland -ErrorAction Ignore)); $i++) { Start-Sleep 1 }
    Assert ((Version) -like "$version*") "$how cài được bản $(Version)"
    Start-Sleep 4
    Assert ($old.HasExited -and (Get-Process DynamicIsland -ErrorAction Ignore)) "$how xong thì bản mới tự mở lại"
}
try {
    $p = Start-Process $app -PassThru
    Start-Sleep 5
    Open-Settings

    # File tải về không khớp mã SHA-256 thì không được cài
    Feed ("0" * 64)
    Press-Update "cap-nhat-github"
    Start-Sleep 10
    Screenshot "cap-nhat-sai-ma"
    Assert (-not $p.HasExited -and (Version) -like "0.9.0*") "từ chối bộ cài sai mã SHA-256"

    Feed (Get-FileHash dist/WindowIsland-Setup.exe).Hash
    Press-Update "cap-nhat-github-2"
    Wait-Updated $p "cập nhật từ GitHub"
    Assert ($null -eq (Get-ItemProperty "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run").DynamicIsland) "cập nhật không tự bật lại khởi động cùng Windows"

    # Không có mạng: tắt máy chủ, lấy bản mới từ thư mục đã chọn (cùng cách với USB)
    Stop-Process -Id $server.Id
    $null = RunAndWait $app "--quit" 20
    Start-Sleep 1
    Copy-Item publish-old/* (Split-Path $app) -Recurse -Force
    $usb = "$env:TEMP\usb"; New-Item -ItemType Directory -Force $usb | Out-Null
    Set-Content "$data\settings.json" (@{ UpdateFolder = $usb } | ConvertTo-Json) -Encoding utf8
    Copy-Item "$env:WINDIR\notepad.exe" "$usb\WindowIsland-Setup.exe"   # file khác trùng tên
    $p = Start-Process $app -PassThru
    Start-Sleep 5
    Open-Settings
    MoveTo ($center + 68) 372; Click; Start-Sleep 6
    Screenshot "cap-nhat-khong-mang"
    Keys "{ESC}"
    Assert (-not $p.HasExited -and (Version) -like "0.9.0*") "không có mạng, file lạ trong thư mục: không cài gì"

    Copy-Item dist/WindowIsland-Setup.exe "$usb\WindowIsland-Setup-$version.exe"   # để cạnh file lạ, app phải chọn đúng
    if (-not (IsFocused $p)) { Keys "^% "; Keys "^7" }
    Press-Update "cap-nhat-thu-muc"
    Wait-Updated $p "cập nhật từ thư mục"
    Open-Settings
    Screenshot "cap-nhat-xong"
    Assert (-not (Test-Path "$data\error.log")) "cập nhật không có lỗi ghi lại"
}
finally { Stop-Process -Id $server.Id -ErrorAction Ignore }
$null = RunAndWait (Join-Path (Split-Path $app) "unins000.exe") "/VERYSILENT /SUPPRESSMSGBOXES" 120
