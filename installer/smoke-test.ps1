# Cài, chạy thử, chụp ảnh từng trạng thái, rồi gỡ cài đặt. Dùng trên máy build; sẽ gỡ bản Window Island đang cài.
param([string]$Setup = "dist/WindowIsland-Setup.exe", [string]$Shots = "dist/screenshots", [ValidateSet("all", "demo", "real")][string]$Part = "all")
$ErrorActionPreference = "Stop"
. "$PSScriptRoot/test-tools.ps1"

$app = "$env:LOCALAPPDATA\Programs\DynamicIsland\DynamicIsland.exe"
$data = "$env:LOCALAPPDATA\DynamicIsland"
$run = "HKCU:\Software\Microsoft\Windows\CurrentVersion\Run"

Assert ((RunAndWait (Resolve-Path $Setup) "/VERYSILENT /SUPPRESSMSGBOXES /TASKS=startup" 180) -eq 0) "cài đặt im lặng"
Assert (Test-Path $app) "có file chương trình"
Assert ((Get-ItemProperty $run).DynamicIsland -eq "`"$app`"") "đăng ký khởi động cùng Windows"

if ($Part -ne "real") {
foreach ($state in "collapsed", "no-music", "peek", "alert", "media", "notes", "clock", "alarms", "stats", "usage", "shelf", "settings") {
    $p = Start-Process $app -ArgumentList "--demo $state" -PassThru
    Start-Sleep 3
    Assert (-not $p.HasExited) "demo $state chạy được"
    Screenshot $state
    if ($state -eq "collapsed") { Write-Host "Hiệu ứng chuyển động: $([System.Windows.SystemParameters]::ClientAreaAnimation)"; Start-Sleep -Milliseconds 170; Screenshot "collapsed-2" }
    if ($state -in "collapsed", "no-music") { Start-Sleep 8; Measure-Load $p "nhạc đang phát, hiện nhạc = $($state -eq 'collapsed')" }
    $p.Kill(); $p.WaitForExit()
}

foreach ($state in "peek", "alert", "notes", "clock", "alarms", "stats", "shelf", "settings") {
    $p = Start-Process $app -ArgumentList "--demo $state en" -PassThru
    Start-Sleep 3
    Assert (-not $p.HasExited) "demo tiếng Anh $state chạy được"
    Screenshot "en-$state"
    $p.Kill(); $p.WaitForExit()
}
}
if ($Part -eq "demo") {
    $null = RunAndWait (Join-Path (Split-Path $app) "unins000.exe") "/VERYSILENT /SUPPRESSMSGBOXES" 120
    exit 0
}

# Chạy thật
$p = Start-Process $app -PassThru
Start-Sleep 4
Assert (-not $p.HasExited) "app thật chạy được"
Set-Clipboard "thử clipboard"

# Thao tác bằng chuột và phím thật (tọa độ theo tỉ lệ 100%)
MoveTo $center 0
Screenshot "that-re-chuot"
Assert (-not (IsFocused $p)) "rê chuột không cướp bàn phím"
MoveTo $center 20; Click
Assert (IsFocused $p) "bấm vào thì mở và nhận bàn phím"
Keys "^2"
MoveTo ($center - 112) 75; Click   # nút + của tab Ghi chú
Keys "ghi chu tu dong"
Screenshot "that-ghi-chu"
Start-Sleep 1
Assert ((Get-Content "$data\notes.json" -Raw) -match "ghi chu tu dong") "ghi chú gõ vào được tự lưu"
Keys "^5"; Start-Sleep 2; Screenshot "that-may"
Keys "^6"; Screenshot "that-khay"
Keys "{ESC}"
Assert (-not (IsFocused $p)) "Esc trả bàn phím về app trước"
MoveTo $center 600
Keys "^% "
Assert (IsFocused $p) "Ctrl+Alt+Space mở island"
MoveTo 60 600; Click
Assert (-not (IsFocused $p)) "bấm ra ngoài thì mất focus"
Screenshot "that-thu-gon"
Measure-Load $p "tốc độ mạng BẬT"

# Tải file để thấy tốc độ mạng thật thay đổi
$download = Start-Job { $ProgressPreference = "SilentlyContinue"; 1..3 | ForEach-Object { Invoke-WebRequest "https://builds.dotnet.microsoft.com/dotnet/Sdk/10.0.100/dotnet-sdk-10.0.100-win-x64.zip" -OutFile "$env:TEMP\speed.bin" } }
Start-Sleep 3
Screenshot "that-dang-tai"
Stop-Job $download; Remove-Job $download -Force

# Tắt trong Cài đặt thì viên thuốc phải gọn lại
Keys "^% "; Keys "^7"
MoveTo ($center + 235) 85; Click   # English
MoveTo ($center + 244) 183; Click  # tốc độ mạng
MoveTo ($center + 244) 216; Click  # nhạc
Screenshot "that-tat-mang"
Keys "{ESC}"; MoveTo $center 600
Screenshot "that-tat-mang-thu-gon"
Measure-Load $p "tốc độ mạng TẮT"
Assert ((Get-Content "$data\settings.json" -Raw) -match '"ShowNetwork": false') "tắt được hiển thị tốc độ mạng"
Assert ((Get-Content "$data\settings.json" -Raw) -match '"ShowMusic": false') "tắt được hiển thị nhạc"
Assert ((Get-Content "$data\settings.json" -Raw) -match '"Language": "en"') "chuyển được sang tiếng Anh"
Assert ((RunAndWait $app "" 20) -eq 0) "mở lần hai tự thoát"
Start-Sleep 2
Assert (-not $p.HasExited) "bản đầu vẫn chạy"
$p.Refresh()
Write-Host ("RAM (working set): {0:N0} MB" -f ($p.WorkingSet64 / 1MB))

# Kéo viên thuốc bằng chuột: vào sát mép trái, về giữa, giật nhanh rồi thả ngay
function Drag($from, $to, $expected, $what, $steps = 10) {
    MoveTo $from 20
    [Win.Api]::mouse_event(2, 0, 0, 0, 0)
    1..$steps | ForEach-Object { [Win.Api]::SetCursorPos([int]($from + ($to - $from) * $_ / $steps), 20) | Out-Null; if ($steps -gt 1) { Start-Sleep -Milliseconds 40 } }
    [Win.Api]::mouse_event(4, 0, 0, 0, 0)
    # App ghi file rồi chờ đĩa ghi xong, máy build chậm có thể mất hơn một giây: chờ tới khi đúng, tối đa 5 giây
    $clock = [Diagnostics.Stopwatch]::StartNew()
    do {
        Start-Sleep -Milliseconds 100
        $offset = (Get-Content "$data\settings.json" -Raw -ErrorAction Ignore | ConvertFrom-Json).HorizontalOffset
    } while ($offset -ne $expected -and $clock.ElapsedMilliseconds -lt 5000)
    if ($offset -ne $expected) { Screenshot "that-keo-loi" }
    Assert ($offset -eq $expected) "$what (cần $expected, được $offset, sau $($clock.ElapsedMilliseconds) ms)"
}
$edge = $center - 78 - 6   # nửa viên thuốc nhỏ nhất và khe hở ở mép
Keys "{ESC}"; MoveTo $center 600   # mở lần hai ở trên đã bung bảng ra, thu gọn lại mới kéo được
foreach ($i in 1..5) {
    Drag $center 1 (-$edge) "lượt ${i}: kéo vào sát mép trái"
    if ($i -eq 1) { Start-Sleep 1; Screenshot "that-keo-sat-goc" }
    Assert (-not (IsFocused $p)) "kéo xong không tự mở ra"
    Drag 80 $center 0 "lượt ${i}: kéo về chính giữa"
}
foreach ($i in 1..3) {
    Drag $center ($center + 200) 200 "lượt ${i}: giật nhanh sang phải" 1
    Drag ($center + 200) $center 0 "lượt ${i}: giật nhanh về giữa" 1
}
MoveTo $center 600

# Cài đè khi đang chạy
Assert ((RunAndWait (Resolve-Path $Setup) "/VERYSILENT /SUPPRESSMSGBOXES" 180) -eq 0) "cài đè khi app đang chạy"
Assert $p.HasExited "bản cũ đã tự đóng"
$usage = (Get-Content "$data\usage.json" -Raw | ConvertFrom-Json).Days[0]
Assert ($usage.Down -gt 1MB -and $usage.Up -gt 0) "đếm được data trong ngày (tải xuống $([int]($usage.Down / 1MB)) MB)"

# Gỡ khi đang chạy; dữ liệu phải còn
New-Item -ItemType Directory -Force $data | Out-Null
Set-Content "$data\notes.json" '{"Notes":[{"Text":"giữ lại"}]}' -Encoding utf8
$p = Start-Process $app -PassThru
Start-Sleep 4
$null = RunAndWait (Join-Path (Split-Path $app) "unins000.exe") "/VERYSILENT /SUPPRESSMSGBOXES" 120
for ($i = 0; $i -lt 20 -and (Test-Path $app); $i++) { Start-Sleep 1 }
Assert (-not (Test-Path $app)) "gỡ sạch chương trình"
Assert $p.HasExited "app đã đóng khi gỡ"
Assert ($null -eq (Get-ItemProperty $run).DynamicIsland) "gỡ khởi động cùng Windows"
Assert ((Get-Content "$data\notes.json" -Raw) -match "giữ lại") "ghi chú vẫn còn sau khi gỡ"
Assert (-not (Test-Path "$data\error.log")) "không có lỗi ghi lại"
