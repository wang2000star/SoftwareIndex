#define MyAppName "软件索引"
#ifndef MyAppVersion
  #error MyAppVersion must be provided by build.ps1
#endif
#ifndef MyAppFileVersion
  #error MyAppFileVersion must be provided by build.ps1
#endif
#define MyAppPublisher "SoftwareIndex"
#define MyAppExeName "软件索引.exe"
#define MyAppId "{{6ACEBB3F-0FD4-4B59-A3C2-1D1BA881C39F}"
#ifndef PayloadDir
  #define PayloadDir "..\dist\payload"
#endif

[Setup]
AppId={#MyAppId}
AppName={cm:AppShortcutName}
AppVersion={#MyAppVersion}
AppVerName={cm:AppShortcutName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
VersionInfoVersion={#MyAppFileVersion}
VersionInfoProductTextVersion={#MyAppVersion}
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} 安装程序
VersionInfoProductName={#MyAppName}
VersionInfoCopyright=Copyright (C) 2026 SoftIndex contributors
DefaultDirName={localappdata}\Programs\SoftIndex
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
AllowNoIcons=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
MinVersion=10.0.17763
OutputDir=..\dist
OutputBaseFilename=SoftwareIndex-{#MyAppVersion}-win-x64-setup
SetupIconFile=..\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
LicenseFile=..\LICENSE
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes
RestartApplications=no
UsePreviousAppDir=yes
UsePreviousTasks=yes
AppMutex=SoftIndex.SingleInstance.7F2A

[Languages]
Name: "chinesesimplified"; MessagesFile: "ChineseSimplified.isl"
Name: "english"; MessagesFile: "compiler:Default.isl"

[CustomMessages]
chinesesimplified.AppShortcutName=软件索引
english.AppShortcutName=SoftwareIndex
chinesesimplified.WebView2Missing=未检测到 Microsoft Edge WebView2 Runtime。%n软件索引的界面需要这个系统组件。%n%n是否现在打开微软官方下载页面？
english.WebView2Missing=Microsoft Edge WebView2 Runtime was not found.%nSoftwareIndex needs it to display its interface.%n%nOpen Microsoft's download page now?

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: checkedonce

[Files]
Source: "{#PayloadDir}\*"; DestDir: "{app}"; Excludes: "*.xml,*.pdb,portable.flag,data\*"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{cm:AppShortcutName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"
Name: "{autodesktop}\{cm:AppShortcutName}"; Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{cm:AppShortcutName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  WebView2ClientKey = 'SOFTWARE\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebView2ClientKeyWow = 'SOFTWARE\WOW6432Node\Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';

function IsWebView2Installed: Boolean;
begin
  Result :=
    RegKeyExists(HKLM64, WebView2ClientKeyWow) or
    RegKeyExists(HKLM32, WebView2ClientKey) or
    RegKeyExists(HKCU, WebView2ClientKey);
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if (CurStep = ssPostInstall) and (not IsWebView2Installed) then
  begin
    if SuppressibleMsgBox(CustomMessage('WebView2Missing'), mbConfirmation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', 'https://go.microsoft.com/fwlink/p/?LinkId=2124703', '', '',
        SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;
