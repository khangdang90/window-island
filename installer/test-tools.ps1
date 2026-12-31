# Hàm dùng chung cho các script chạy thử: chuột, bàn phím, chụp màn hình, đo CPU.
if (-not $Shots) { $Shots = "dist/screenshots" }
Add-Type -AssemblyName System.Windows.Forms, System.Drawing, PresentationFramework

Add-Type -Namespace Win -Name Api -MemberDefinition @"
[DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
[DllImport("user32.dll")] public static extern void mouse_event(uint f, int x, int y, int d, System.IntPtr e);
[DllImport("user32.dll")] public static extern System.IntPtr GetForegroundWindow();
[DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(System.IntPtr h, out uint p);
[DllImport("user32.dll")] public static extern bool SystemParametersInfo(uint action, uint p, System.IntPtr value, uint flags);
"@
# Windows Server tắt sẵn hiệu ứng chuyển động; bật lên (chỉ trong phiên này) để giống máy Windows 11 thường.
[Win.Api]::SystemParametersInfo(0x1043, 0, [IntPtr]1, 0) | Out-Null
$center = [int]([System.Windows.Forms.Screen]::PrimaryScreen.Bounds.Width / 2)

New-Item -ItemType Directory -Force $Shots | Out-Null

function Assert($ok, $message) {
    if ($ok) { Write-Host "OK   $message"; return }
    if (Test-Path "$data\error.log") { Get-Content "$data\error.log" }
    throw "FAIL $message"
}
function RunAndWait($file, $arguments, $seconds = 60) {
    $p = Start-Process $file -ArgumentList $arguments -PassThru
    $null = $p.Handle
    Assert $p.WaitForExit($seconds * 1000) "$(Split-Path $file -Leaf) $arguments kết thúc"
    return $p.ExitCode
}
function MoveTo($x, $y) {
    [Win.Api]::SetCursorPos($x, $y) | Out-Null
    [Win.Api]::mouse_event(1, 1, 0, 0, 0) # nhích nhẹ để Windows gửi sự kiện di chuột
    Start-Sleep -Milliseconds 900
}
function Click { [Win.Api]::mouse_event(2, 0, 0, 0, 0); [Win.Api]::mouse_event(4, 0, 0, 0, 0); Start-Sleep -Milliseconds 900 }
function Keys($k) { [System.Windows.Forms.SendKeys]::SendWait($k); Start-Sleep -Milliseconds 700 }
function IsFocused($process) {
    $id = [uint32]0
    [Win.Api]::GetWindowThreadProcessId([Win.Api]::GetForegroundWindow(), [ref]$id) | Out-Null
    return $id -eq $process.Id
}
# Đo CPU trung bình (theo % của toàn bộ CPU, giống Task Manager) và RAM khi island thu gọn, không ai đụng tới.
function Measure-Load($process, $label, $seconds = 12) {
    $process.Refresh(); $before = $process.TotalProcessorTime.TotalMilliseconds
    $clock = [Diagnostics.Stopwatch]::StartNew()
    Start-Sleep $seconds
    $process.Refresh(); $used = $process.TotalProcessorTime.TotalMilliseconds - $before
    $percent = 100 * $used / $clock.ElapsedMilliseconds / [Environment]::ProcessorCount
    Write-Host ("DO   {0}: CPU {1:N2}% ({2} nhân), RAM {3:N0} MB riêng, {4:N0} MB working set" -f $label, $percent, [Environment]::ProcessorCount, ($process.PrivateMemorySize64 / 1MB), ($process.WorkingSet64 / 1MB))
}
function Screenshot($name) {
    $b = [System.Windows.Forms.Screen]::PrimaryScreen.Bounds
    $image = New-Object System.Drawing.Bitmap $b.Width, $b.Height
    $g = [System.Drawing.Graphics]::FromImage($image)
    $g.CopyFromScreen($b.Location, [System.Drawing.Point]::Empty, $b.Size)
    $image.Save((Join-Path (Resolve-Path $Shots) "$name.png"))
    $g.Dispose(); $image.Dispose()
}

