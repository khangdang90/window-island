; Tạo dist\WindowIsland-Setup.exe từ thư mục publish\.
; Chạy: ISCC /DAppVersion=1.10.1 installer\setup.iss
#ifndef AppVersion
  #define AppVersion "1.10.1"
#endif

[Setup]
; Không đổi AppId: Windows dựa vào nó để biết bản mới là nâng cấp của bản cũ.
AppId={{6F0B7C52-3C1D-4E0B-9B57-5B0C1E7D4A21}
AppName=Window Island
AppVersion={#AppVersion}
AppPublisher=Khang Dang
; Nút Cập nhật đọc hai dòng này để nhận ra bộ cài trong USB và biết nó có mới hơn không.
VersionInfoVersion={#AppVersion}
VersionInfoProductName=Window Island
DefaultDirName={localappdata}\Programs\DynamicIsland
DisableDirPage=yes
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
SourceDir=..
OutputDir=dist
OutputBaseFilename=WindowIsland-Setup
SetupIconFile=src\DynamicIsland.App\Assets\app.ico
UninstallDisplayIcon={app}\DynamicIsland.exe
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=no

[Tasks]
Name: startup; Description: "Start with Windows (Khởi động cùng Windows)"
Name: desktopicon; Description: "Desktop icon (Biểu tượng trên màn hình nền)"; Flags: unchecked

[Files]
Source: "publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs

; Lối tắt mang tên cũ (trước 1.7.0)
[InstallDelete]
Type: files; Name: "{userprograms}\Dynamic Island.lnk"
Type: files; Name: "{userdesktop}\Dynamic Island.lnk"

[Icons]
Name: "{userprograms}\Window Island"; Filename: "{app}\DynamicIsland.exe"
Name: "{userdesktop}\Window Island"; Filename: "{app}\DynamicIsland.exe"; Tasks: desktopicon

[Registry]
; Cùng khóa với StartupService.cs. Dòng thứ hai để gỡ cài đặt luôn dọn sạch, kể cả khi bật trong app.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "DynamicIsland"; ValueData: """{app}\DynamicIsland.exe"""; Tasks: startup
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "DynamicIsland"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\DynamicIsland.exe"; Description: "Open Window Island (Mở ngay)"; Flags: nowait postinstall skipifsilent
; Nút Cập nhật trong app chạy bộ cài với /OPEN=1 để mở lại app sau khi cài im lặng.
Filename: "{app}\DynamicIsland.exe"; Flags: nowait; Check: ReopenAfterUpdate

[UninstallRun]
Filename: "{app}\DynamicIsland.exe"; Parameters: "--quit"; RunOnceId: "Quit"

[Code]
function ReopenAfterUpdate: Boolean;
begin
  Result := ExpandConstant('{param:OPEN|0}') = '1';
end;

// Nâng cấp khi app đang chạy: bảo bản cũ lưu dữ liệu và đóng trước khi chép đè.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Code: Integer;
begin
  if FileExists(ExpandConstant('{app}\DynamicIsland.exe')) then
    Exec(ExpandConstant('{app}\DynamicIsland.exe'), '--quit', '', SW_HIDE, ewWaitUntilTerminated, Code);
  Result := '';
end;
