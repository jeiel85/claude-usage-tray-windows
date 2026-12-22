; Claude Usage Tray 설치 파일 (#390, docs/DECISIONS.md D-7)
; 빌드: pwsh tools/build-installer.ps1 -Exe <발행한 exe> -Version x.y.z    검사: tools/test-installer.ps1 (CI 러너 전용)
;
; - 관리자 권한 없이 본인 프로필 아래에만 설치한다. 위치를 고르게 하지 않는다 — D:\ 아래처럼 다른 계정이 쓸 수 있는 폴더를 막는 것이 목적이다.
; - 업데이트에는 쓰지 않는다. 자동 업데이트는 앱이 서명을 확인한 exe 만 바꾼다(D-1).
; - 사용자가 받는 파일은 이것을 품은 실행기(Launcher.cs)다. 설치·제거 엔진이 %TEMP% 가 아니라 본인 전용 폴더에서 돌게 한다.
; - PowerShell 을 부르지 않는다 — AhnLab V3 가 막는 PC 가 있다(#386).

#ifndef AppVersion
  #error AppVersion 이 필요합니다 (tools/build-installer.ps1 을 쓰세요)
#endif
#ifndef AppExe
  #error AppExe 가 필요합니다 (tools/build-installer.ps1 을 쓰세요)
#endif
#ifndef Uninstaller
  #error Uninstaller 가 필요합니다 (tools/build-installer.ps1 을 쓰세요)
#endif
#define AppName "Claude Usage Tray"
#define RunKey "Software\Microsoft\Windows\CurrentVersion\Run"

[Setup]
; AppId 는 바꾸지 않는다. InstalledApp.UninstallKey 와 같아야 한다.
AppId={{E030BCE7-1564-4EE2-AF66-88E30C366531}
AppName={#AppName}
AppVersion={#AppVersion}
UninstallDisplayName={#AppName}
UninstallDisplayIcon={app}\ClaudeUsageTray.exe
AppPublisher=jeiel85
AppPublisherURL=https://github.com/jeiel85/claude-usage-tray-windows
VersionInfoVersion={#AppVersion}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\ClaudeUsageTray
UsePreviousAppDir=no
DisableDirPage=yes
DisableProgramGroupPage=yes
UsePreviousTasks=no
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.17763
; 앱이 떠 있으면(포터블 포함) 종료해 달라고 하고 기다린다. 강제로 끄지 않는다.
AppMutex=ClaudeUsageTray_SingleInstance_v1
CloseApplications=no
SetupIconFile=..\ClaudeUsageTray\icon.ico
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
OutputBaseFilename=ClaudeUsageTray-Setup

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "ja"; MessagesFile: "compiler:Languages\Japanese.isl"
; 컴파일러에 들어 있지 않아 issrc is-6_7_1 태그의 Files/Languages/Unofficial 에서 그대로 가져왔다.
Name: "zh"; MessagesFile: "ChineseSimplified.isl"

[CustomMessages]
en.RuntimeMissing=The app needs the .NET Desktop Runtime (x64), which is not installed on this PC. Until you install it, the app will not start.%n%nOpen the .NET 10 download page now? Under "Run desktop apps", choose the x64 download.
ko.RuntimeMissing=이 PC 에는 앱 실행에 필요한 .NET Desktop Runtime(x64)이 없습니다. 설치하기 전에는 앱이 켜지지 않습니다.%n%n지금 .NET 10 다운로드 페이지를 열까요? 데스크톱 앱 실행 항목의 x64 를 받으시면 됩니다.
ja.RuntimeMissing=この PC には、アプリの実行に必要な .NET Desktop Runtime(x64)がありません。インストールするまでアプリは起動しません。%n%n.NET 10 のダウンロードページを開きますか？ デスクトップアプリ用の x64 を選んでください。
zh.RuntimeMissing=此电脑未安装应用所需的 .NET Desktop Runtime (x64)。安装之前应用无法启动。%n%n现在打开 .NET 10 下载页面吗？请选择用于运行桌面应用的 x64 版本。
en.DeleteOld=The app used to run from here:%n%n%1%n%nDelete that old file? Your settings and history are kept.
ko.DeleteOld=지금까지 앱을 이 위치에서 쓰고 있었습니다.%n%n%1%n%n이 옛 파일을 지울까요? 설정과 사용 기록은 그대로 남습니다.
ja.DeleteOld=これまでアプリは次の場所で使われていました。%n%n%1%n%nこの古いファイルを削除しますか？ 設定と使用履歴は残ります。
zh.DeleteOld=此前应用在以下位置运行：%n%n%1%n%n是否删除这个旧文件？设置和使用记录会保留。
en.RemoveFirewall=Also remove the Windows Firewall rules that were added for the phone connection? Windows will ask for administrator approval.
ko.RemoveFirewall=휴대폰 연결용으로 추가한 Windows 방화벽 규칙도 지울까요? 관리자 승인 창이 뜹니다.
ja.RemoveFirewall=スマートフォン接続用に追加した Windows ファイアウォールの規則も削除しますか？ 管理者の承認が求められます。
zh.RemoveFirewall=是否同时删除为手机连接添加的 Windows 防火墙规则？Windows 会请求管理员批准。

[Tasks]
; 이름만 다른 같은 항목 둘 중 하나만 보인다: 처음 설치하거나 이미 자동 시작을 쓰던 사람은 켜진 채로, 꺼 두고 쓰던 사람은 꺼진 채로.
Name: "autostart"; Description: "{cm:AutoStartProgram,{#AppName}}"; Check: AutostartByDefault
Name: "autostartoff"; Description: "{cm:AutoStartProgram,{#AppName}}"; Flags: unchecked; Check: not AutostartByDefault

[Files]
; 자동 업데이트로 더 새 버전이 되어 있으면 그대로 둔다(기본 동작). 같은 버전인데 내용이 다르면 바로잡는다.
Source: "{#AppExe}"; DestDir: "{app}"; DestName: "ClaudeUsageTray.exe"; Flags: replacesameversion
Source: "{#Uninstaller}"; DestDir: "{app}"; DestName: "uninstall.exe"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\ClaudeUsageTray.exe"

[Registry]
; 앱 설정의 "Windows 시작 시 자동 실행" 과 같은 값이다(SettingsWindow.SetStartup). 포터블이 쓰던 옛 경로도 여기서 바뀐다.
Root: HKCU; Subkey: "{#RunKey}"; ValueType: string; ValueName: "ClaudeUsageTray"; ValueData: """{app}\ClaudeUsageTray.exe"""; Tasks: autostart autostartoff
Root: HKCU; Subkey: "{#RunKey}"; ValueType: none; ValueName: "ClaudeUsageTray"; Flags: deletevalue; Tasks: not (autostart or autostartoff)

[Run]
Filename: "{app}\ClaudeUsageTray.exe"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent; Check: HasDesktopRuntime

[UninstallDelete]
; 설정(~\.claude\claude-usage-tray.json)과 기록(%AppData%\ClaudeUsageTray)은 남긴다. 아래는 앱이 언제든 다시 만드는 파일이다.
Type: files; Name: "{app}\ClaudeUsageTray.exe.bak"
Type: files; Name: "{app}\ClaudeUsageTray.exe.new"
Type: filesandordirs; Name: "{localappdata}\ClaudeUsageTray\native"
Type: filesandordirs; Name: "{localappdata}\ClaudeUsageTray\update"
Type: dirifempty; Name: "{localappdata}\ClaudeUsageTray"

[Code]
var
  PreviousExe: String; { 설치 전에 자동 시작이 가리키던 exe. 없으면 빈 문자열 }

function SetEnvironmentVariable(Name, Value: String): Boolean;
  external 'SetEnvironmentVariableW@kernel32.dll stdcall setuponly';

{ 실행기(Launcher.cs)가 돌려 둔 임시 폴더를 되돌린다. 그대로 두면 설치 끝에 켜는 앱이 곧 지워질 폴더를 %TEMP% 로 쓴다. }
procedure RestoreTemp;
begin
  if GetEnv('CUT_TMP') <> '' then SetEnvironmentVariable('TMP', GetEnv('CUT_TMP'));
  if GetEnv('CUT_TEMP') <> '' then SetEnvironmentVariable('TEMP', GetEnv('CUT_TEMP'));
  Log('install: temp for the app is ' + GetEnv('TMP'));
end;

{ 앱 목록의 제거도 실행기를 거치게 한다. }
procedure UseSafeUninstaller;
var
  Key, Command: String;
begin
  if CompareText(ExtractFileName(ExpandConstant('{uninstallexe}')), 'unins000.exe') <> 0 then Exit;
  Key := 'Software\Microsoft\Windows\CurrentVersion\Uninstall\' + ExpandConstant('{#SetupSetting("AppId")}') + '_is1';
  Command := '"' + ExpandConstant('{app}\uninstall.exe') + '"';
  if not RegWriteStringValue(HKCU, Key, 'UninstallString', Command)
    or not RegWriteStringValue(HKCU, Key, 'QuietUninstallString', Command + ' /SILENT') then
    Log('install: could not set the uninstall command');
end;

function AutostartExe: String;
begin
  Result := '';
  if RegQueryStringValue(HKCU, '{#RunKey}', 'ClaudeUsageTray', Result) then
    Result := RemoveQuotes(Trim(Result));
end;

function InitializeSetup: Boolean;
begin
  PreviousExe := AutostartExe;
  Log('install: autostart was "' + PreviousExe + '"');
  Result := True;
end;

function AutostartByDefault: Boolean;
begin
  Result := (PreviousExe <> '') or not FileExists(GetEnv('USERPROFILE') + '\.claude\claude-usage-tray.json');
end;

{ .NET 설치 프로그램은 설치한 버전을 아키텍처와 상관없이 32비트 레지스트리 쪽에 적는다. 앱은 9 이상이면 실행된다(csproj RollForward). }
function HasDesktopRuntime: Boolean;
var
  Versions: TArrayOfString;
  I: Integer;
begin
  Result := False;
  if RegGetValueNames(HKLM32, 'SOFTWARE\dotnet\Setup\InstalledVersions\x64\sharedfx\Microsoft.WindowsDesktop.App', Versions) then
    for I := 0 to GetArrayLength(Versions) - 1 do
      if StrToIntDef(Copy(Versions[I], 1, Pos('.', Versions[I]) - 1), 0) >= 9 then
        Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ErrorCode: Integer;
begin
  if CurStep <> ssPostInstall then Exit;
  RestoreTemp;
  UseSafeUninstaller;

  if (CompareText(ExtractFileName(PreviousExe), 'ClaudeUsageTray.exe') = 0)
    and (CompareText(PreviousExe, ExpandConstant('{app}\ClaudeUsageTray.exe')) <> 0)
    and FileExists(PreviousExe) then
  begin
    Log('install: moved from ' + PreviousExe);
    if SuppressibleMsgBox(FmtMessage(CustomMessage('DeleteOld'), [PreviousExe]), mbConfirmation, MB_YESNO, IDNO) = IDYES then
      if not DeleteFile(PreviousExe) then Log('install: could not delete ' + PreviousExe);
  end;

  if HasDesktopRuntime then
    Log('install: desktop runtime found')
  else begin
    Log('install: desktop runtime missing');
    if SuppressibleMsgBox(CustomMessage('RuntimeMissing'), mbInformation, MB_YESNO, IDNO) = IDYES then
      ShellExec('open', 'https://dotnet.microsoft.com/download/dotnet/10.0/runtime', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
  end;
end;

function FirewallRuleExists(const Name: String): Boolean;
var
  Code: Integer;
begin
  Result := Exec(ExpandConstant('{sys}\netsh.exe'), 'advfirewall firewall show rule name="' + Name + '"', '', SW_HIDE, ewWaitUntilTerminated, Code)
    and (Code = 0);
end;

{ 규칙 이름은 MobileFirewall 과 같다. 두 규칙을 승인 한 번으로 지우려고 cmd 하나로 묶는다. }
procedure RemoveFirewallRules;
var
  Delete: String;
  Code: Integer;
begin
  if not (FirewallRuleExists('Claude Usage Tray Mobile (LAN)') or FirewallRuleExists('Claude Usage Tray Mobile (Tailscale)')) then Exit;
  if SuppressibleMsgBox(CustomMessage('RemoveFirewall'), mbConfirmation, MB_YESNO, IDNO) <> IDYES then Exit;
  Delete := ExpandConstant('{sys}\netsh.exe') + ' advfirewall firewall delete rule name=';
  if not ShellExec('runas', ExpandConstant('{sys}\cmd.exe'),
    '/c "' + Delete + '"Claude Usage Tray Mobile (LAN)" & ' + Delete + '"Claude Usage Tray Mobile (Tailscale)""',
    '', SW_HIDE, ewWaitUntilTerminated, Code) then
    Log('uninstall: firewall rules kept (' + SysErrorMessage(Code) + ')');
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep <> usUninstall then Exit;
  { 다른 폴더의 포터블이 자동 시작을 쓰고 있으면 건드리지 않는다. }
  if CompareText(AutostartExe, ExpandConstant('{app}\ClaudeUsageTray.exe')) = 0 then
    RegDeleteValue(HKCU, '{#RunKey}', 'ClaudeUsageTray');
  RemoveFirewallRules;
end;
