; =============================================================================
; INNO SETUP 6 SCRIPT — TOUR MANAGER PRO (QUẢN LÝ TOUR DU LỊCH BẠC LIÊU)
; Tự động đóng gói bản Self-Contained (.NET 8 win-x64) + Database_BacLieuTour.sql
; Tích hợp tự dò SQL Server (., .\SQLEXPRESS, LocalDB) & tự khởi tạo CSDL
; =============================================================================

#define MyAppName "Tour Manager Pro - Bạc Liêu Travel"
#define MyAppShortName "Tour Manager Pro"
#define MyAppVersion "2.0.0"
#define MyAppPublisher "Bạc Liêu Travel"
#define MyAppExeName "TourManagerPro.exe"

[Setup]
AppId={{8D4F6C9E-3B21-4E5A-9F1A-7C8E2B4D6A10}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppShortName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\TourManagerPro
DefaultGroupName={#MyAppShortName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=..
OutputBaseFilename=TourManagerPro_Setup
SetupIconFile=..\TourManagerPro\Assets\app_logo.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "Tạo biểu tượng ngoài màn hình Desktop"; GroupDescription: "Tùy chọn cài đặt:"; Flags: checkedonce
Name: "initdb"; Description: "Tự động kiểm tra SQL Server & khởi tạo CSDL QL_TOUR_BAC_LIEU (nếu máy chưa có)"; GroupDescription: "Cơ sở dữ liệu SQL Server:"

[Files]
; Toàn bộ ứng dụng đã Publish Self-Contained (đã gồm .NET 8 Runtime & Assets\Places)
Source: "..\publish\win-x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs
; Kịch bản khởi tạo CSDL 20 bảng + dữ liệu mẫu mới nhất
Source: "..\Database\Database_BacLieuTour.sql"; DestDir: "{app}\Database"; Flags: ignoreversion

[Icons]
Name: "{group}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\Gỡ cài đặt {#MyAppShortName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; Tự động dò SQL Server & khởi tạo QL_TOUR_BAC_LIEU ngay trong lúc cài đặt (KHÔNG ghi đè CSDL đã có)
Filename: "{app}\{#MyAppExeName}"; Parameters: "{code:GetInitDbParams}"; StatusMsg: "Đang kiểm tra SQL Server và tự động khởi tạo CSDL QL_TOUR_BAC_LIEU..."; Flags: runhidden waituntilterminated; Tasks: initdb
; Tùy chọn mở phần mềm sau khi hoàn tất cài đặt
Filename: "{app}\{#MyAppExeName}"; Description: "Khởi chạy {#MyAppShortName} ngay bây giờ"; Flags: nowait postinstall skipifsilent

[Code]
var
  SqlServerPage: TInputQueryWizardPage;

procedure InitializeWizard;
begin
  SqlServerPage := CreateInputQueryPage(
    wpSelectTasks,
    'Cấu hình máy chủ SQL Server',
    'Tự động dò tìm & khởi tạo cơ sở dữ liệu QL_TOUR_BAC_LIEU',
    'Để trống ô bên dưới để phần mềm tự động dò tìm SQL Server trên máy (., .\SQLEXPRESS, LocalDB) và tự khởi tạo CSDL nếu chưa có.' + #13#10 +
    'Chỉ cần nhập tên máy chủ nếu máy bạn dùng SQL Instance riêng (ví dụ: MYPC\SQL2022).'
  );
  SqlServerPage.Add('Tên máy chủ SQL Server (để trống = Tự động dò tìm):', False);
  SqlServerPage.Values[0] := '';
end;

function GetInitDbParams(Param: String): String;
var
  ServerVal: String;
begin
  ServerVal := Trim(SqlServerPage.Values[0]);
  if ServerVal <> '' then
    Result := '--init-db --server="' + ServerVal + '"'
  else
    Result := '--init-db';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ServerVal: String;
  ConfigPath: String;
begin
  if CurStep = ssPostInstall then
  begin
    ServerVal := Trim(SqlServerPage.Values[0]);
    if ServerVal <> '' then
    begin
      ConfigPath := ExpandConstant('{app}\dbconfig.txt');
      SaveStringToFile(ConfigPath, ServerVal, False);
    end;
  end;
end;
