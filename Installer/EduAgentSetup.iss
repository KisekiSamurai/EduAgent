; EduAgent 客户端安装程序
; 作者: Kiseki
; 使用 Inno Setup 编译

#define MyAppName "EduAgent 终端管控"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Kiseki"
#define MyAppURL "https://github.com/KisekiSamurai/EduAgent"
#define MyAppExeName "EduAgentPanel.exe"

[Setup]
AppId={{EduAgent-Kiseki-2026}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\EduAgent
DefaultGroupName={#MyAppName}
LicenseFile=
OutputDir=C:\Users\HY\Desktop\EduAgent\Installer\Output
OutputBaseFilename=EduAgentSetup-{#MyAppVersion}-Kiseki
SetupIconFile=
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=admin
ArchitecturesAllowed=x64
ArchitecturesInstallIn64BitMode=x64
VersionInfoVersion={#MyAppVersion}.0
VersionInfoCompany={#MyAppPublisher}
VersionInfoDescription={#MyAppName} 安装程序
VersionInfoCopyright=Copyright © 2026 {#MyAppPublisher}
VersionInfoProductName={#MyAppName}
VersionInfoProductVersion={#MyAppVersion}
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\{#MyAppExeName}
SignedUninstaller=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"
Name: "autostart"; Description: "开机自动启动客户端状态监控"; GroupDescription: "启动选项:"

[Files]
; 管理面板
Source: "C:\Users\HY\Desktop\EduAgent\publish-panel\EduAgentPanel.exe"; DestDir: "{app}"; Flags: ignoreversion sign
; 客户端 UI
Source: "C:\Users\HY\Desktop\EduAgent\publish-client\EduAgentStatus.exe"; DestDir: "{app}"; Flags: ignoreversion sign
; ModuleA
Source: "C:\Users\HY\Desktop\EduAgent\publish-modulea\ModuleA.exe"; DestDir: "{app}\Service"; Flags: ignoreversion sign
; ModuleB
Source: "C:\Users\HY\Desktop\EduAgent\publish-moduleb\ModuleB.exe"; DestDir: "{app}\Service"; Flags: ignoreversion sign
; 证书
Source: "C:\Users\HY\Desktop\EduAgent\Cert\EduAgent-Kiseki.cer"; DestDir: "{app}\Cert"; Flags: ignoreversion

[Icons]
Name: "{group}\EduAgent 管理面板"; Filename: "{app}\EduAgentPanel.exe"
Name: "{group}\EduAgent 终端状态"; Filename: "{app}\EduAgentStatus.exe"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\EduAgent 管理面板"; Filename: "{app}\EduAgentPanel.exe"; Tasks: desktopicon
Name: "{userstartup}\EduAgentStatus"; Filename: "{app}\EduAgentStatus.exe"; Tasks: autostart

[Run]
; 安装证书到受信任的根证书
Filename: "certutil"; Parameters: "-addstore -user ""Root"" ""{app}\Cert\EduAgent-Kiseki.cer"""; StatusMsg: "安装受信任证书..."; Flags: runhidden waituntilterminated
Filename: "certutil"; Parameters: "-addstore -user ""TrustedPublisher"" ""{app}\Cert\EduAgent-Kiseki.cer"""; StatusMsg: "安装发布者证书..."; Flags: runhidden waituntilterminated

; 注册 ModuleA 为 Windows 服务
Filename: "sc.exe"; Parameters: "create EduAgentService binPath= ""{app}\Service\ModuleA.exe"" start=auto DisplayName= ""EduAgent 终端管控服务"""; StatusMsg: "注册系统服务..."; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "failure EduAgentService reset=0 actions=restart/5000/restart/5000/restart/5000"; StatusMsg: "配置服务恢复策略..."; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "description EduAgentService ""EduAgent 终端管控系统客户端守护服务"""; StatusMsg: "设置服务描述..."; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "start EduAgentService"; StatusMsg: "启动服务..."; Flags: runhidden waituntilterminated

; 启动客户端 UI
Filename: "{app}\EduAgentStatus.exe"; Description: "启动终端状态监控"; Flags: nowait postinstall skipifsilent runascurrentuser
; 启动管理面板
Filename: "{app}\EduAgentPanel.exe"; Description: "启动管理面板"; Flags: nowait postinstall skipifsilent runascurrentuser

[UninstallRun]
; 停止并删除服务
Filename: "sc.exe"; Parameters: "stop EduAgentService"; Flags: runhidden waituntilterminated
Filename: "sc.exe"; Parameters: "delete EduAgentService"; Flags: runhidden waituntilterminated
; 清理 PAC 代理设置
Filename: "reg"; Parameters: "delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v AutoConfigURL /f"; Flags: runhidden waituntilterminated
Filename: "reg"; Parameters: "delete ""HKCU\Software\Microsoft\Windows\CurrentVersion\Internet Settings"" /v ProxyEnable /f"; Flags: runhidden waituntilterminated

[Registry]
; 记录安装路径
Root: HKLM; Subkey: "SOFTWARE\EduAgent"; ValueType: string; ValueName: "InstallPath"; ValueData: "{app}"; Flags: uninsdeletekey
Root: HKLM; Subkey: "SOFTWARE\EduAgent"; ValueType: string; ValueName: "Version"; ValueData: "{#MyAppVersion}"; Flags: uninsdeletekey

[Code]
// 检查是否已安装
function InitializeSetup(): Boolean;
var
  ResultCode: Integer;
begin
  Result := True;

  // 检查是否已安装旧版本
  if RegValueExists(HKLM, 'SOFTWARE\EduAgent', 'InstallPath') then
  begin
    if MsgBox('检测到已安装 EduAgent，是否覆盖安装？', mbConfirmation, MB_YESNO) = IDNO then
    begin
      Result := False;
    end
    else
    begin
      // 停止旧服务
      Exec('sc.exe', 'stop EduAgentService', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
      Exec('sc.exe', 'delete EduAgentService', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
      Sleep(2000);
    end;
  end;
end;

// 安装完成后的操作
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if CurStep = ssPostInstall then
  begin
    // 设置服务保护 (防止被普通用户停止)
    Exec('sc.exe', 'sdset EduAgentService D:(A;;CCLCSWRPWPDTLOCRRC;;;SY)(A;;CCDCLCSWRPWPDTLOCRSDRCWDWO;;;BA)(A;;CCLCSWLOCRRC;;;IU)(A;;CCLCSWLOCRRC;;;SU)', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
  end;
end;
