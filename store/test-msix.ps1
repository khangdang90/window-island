# Cài thử gói Store trên máy build: ký bằng chứng chỉ tạm, cài, chạy, bật khởi động cùng Windows, gỡ. Cần quyền admin.
$ErrorActionPreference = "Stop"
$root = Split-Path $PSScriptRoot
. "$root\installer\test-tools.ps1"

$identity = Get-Content "$PSScriptRoot\identity.json" -Raw | ConvertFrom-Json
$signtool = Get-ChildItem "${env:ProgramFiles(x86)}\Windows Kits\10\bin\10.*\x64\signtool.exe" | Select-Object -Last 1
$package = "$root\dist\test-signed.msix"
Copy-Item "$root\dist\WindowIsland-Store.msix" $package
$cert = New-SelfSignedCertificate -Type Custom -Subject $identity.publisher -KeyUsage DigitalSignature -CertStoreLocation Cert:\CurrentUser\My -TextExtension "2.5.29.37={text}1.3.6.1.5.5.7.3.3", "2.5.29.19={text}"
Export-Certificate -Cert $cert -FilePath "$root\dist\test.cer" | Out-Null
Import-Certificate -FilePath "$root\dist\test.cer" -CertStoreLocation Cert:\LocalMachine\TrustedPeople | Out-Null
& $signtool sign /fd SHA256 /sha1 $cert.Thumbprint $package | Out-Null
Assert ($LASTEXITCODE -eq 0) "ký thử gói Store"

# Giả làm máy từng dùng bản thường, để thử việc chép ghi chú sang
$old = "$env:LOCALAPPDATA\DynamicIsland"
Remove-Item $old -Recurse -Force -ErrorAction Ignore
New-Item -ItemType Directory -Force $old | Out-Null
Set-Content "$old\notes.json" '{"Notes":[{"Text":"ghi chú từ bản thường"}]}' -Encoding utf8

if ($PSVersionTable.PSEdition -eq "Core") { Import-Module Appx -UseWindowsPowerShell -WarningAction Ignore }
Add-AppxPackage $package
$installed = Get-AppxPackage $identity.name
Assert ($null -ne $installed) "cài gói Store"
$data = "$env:LOCALAPPDATA\Packages\$($installed.PackageFamilyName)\LocalState\DynamicIsland"

Start-Process "shell:AppsFolder\$($installed.PackageFamilyName)!App"
Start-Sleep 6
$p = Get-Process DynamicIsland -ErrorAction Ignore
if (Test-Path "$data\error.log") { Get-Content "$data\error.log" }
Assert ($p -and $p.Path -like "*WindowsApps*") "bản Store chạy được"
Assert ((Get-Content "$data\notes.json" -Raw) -match "ghi chú từ bản thường") "chép ghi chú từ bản thường sang"

MoveTo $center 0; MoveTo $center 20; Click
Keys "^7"
MoveTo ($center + 244) 117; Click  # Khởi động cùng Windows
Screenshot "store-cai-dat"
Keys "{ESC}"
$state = "HKCU:\Software\Classes\Local Settings\Software\Microsoft\Windows\CurrentVersion\AppModel\SystemAppData\$($installed.PackageFamilyName)\DynamicIsland"
Assert ((Get-ItemProperty $state).State -eq 2) "bật được khởi động cùng Windows trong bản Store"
Assert (-not $p.HasExited) "bản Store vẫn chạy sau khi đổi cài đặt"
Assert (-not (Test-Path "$data\error.log")) "bản Store không có lỗi ghi lại"

Stop-Process -Id $p.Id
$installed | Remove-AppxPackage
Assert ($null -eq (Get-AppxPackage $identity.name)) "gỡ gói Store"
Remove-Item $package
Remove-Item $old -Recurse -Force
