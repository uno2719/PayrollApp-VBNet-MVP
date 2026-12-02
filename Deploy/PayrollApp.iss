; =====================================================================
;  Deploy\PayrollApp.iss  -  Pacsports Payroll installer
; ---------------------------------------------------------------------
;  Requires: Inno Setup 7 (or 6.3+)  -  https://jrsoftware.org/isinfo.php
;  How:      run Deploy\build-release.cmd (tests + publish + this script).
;            To compile this script by itself, publish first so that
;            <repo>\publish\win-x64\Payroll.exe exists, then open this file in Inno Setup > Compile.
;            Different publish folder:  ISCC.exe /DPublishDir="D:\some\folder" PayrollApp.iss
;  Output:   Deploy\Output\PayrollApp_Setup_<version>.exe
;
;  What the Setup does:
;    - Installs to C:\Program Files\PACSPORTS\Payroll for ALL Windows users of the PC.
;      Needs administrator rights (UAC), the same as the first-time setup of C:\ProgramData\PayrollApp.
;    - Self-contained: the .NET 10 runtime is included. Nothing else needs to be installed.
;    - UPGRADE: just run the new Setup. It closes Payroll.exe if it is open, deletes the old
;      DLLs in the install folder, then copies the new files.
;    - NEVER touches C:\ProgramData\PayrollApp (Settings PIN + database connection), not even on
;      upgrade or uninstall. The Setup does not create that folder either: the app (running as admin)
;      creates and secures it (Users = read only). If the Setup created it, the folder would inherit
;      the default ProgramData permissions, which let ordinary users create files in it.
;    - New PC (no PIN yet): shows a Settings PIN page, and a checkbox at the end to open
;      Database Settings right away.
;    - Logs (%LOCALAPPDATA%\PayrollApp\Logs) and theme settings (%APPDATA%\PayrollApp) are not deleted either.
;
;  NEVER CHANGE THE AppId - it is how Windows knows this is an upgrade of the same app.
; =====================================================================

#define AppName      "Pacsports Payroll"
#define AppPublisher "PACSPORTS"
#define AppExeName   "Payroll.exe"
#ifndef PublishDir
  #define PublishDir SourcePath + "..\publish\win-x64"
#endif

#if !FileExists(PublishDir + "\" + AppExeName)
  #error No publish output: <repo>\publish\win-x64\Payroll.exe is missing. Run Deploy\build-release.cmd first (or Publish > FolderProfile in Visual Studio).
#endif

; Comes from <VersionPrefix> in Payroll.vbproj (e.g. 1.11.0.0)
#define AppVersion GetVersionNumbersString(PublishDir + "\" + AppExeName)

[Setup]
AppId={{4064F81F-0FC4-4E71-BB02-82357E1A3F20}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
VersionInfoVersion={#AppVersion}
VersionInfoCompany={#AppPublisher}
VersionInfoProductName={#AppName}
DefaultDirName={autopf}\PACSPORTS\Payroll
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 version 1809 or newer (every Windows 11 version qualifies)
MinVersion=10.0.17763
OutputDir=Output
OutputBaseFilename=PayrollApp_Setup_{#AppVersion}
SetupIconFile=..\Payroll\App_Logo.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Closes Payroll.exe if it is open during an upgrade
CloseApplications=yes
RestartApplications=no
; Do not turn on SetupLogging: the log records command lines, and the PIN must not end up there.

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Clean upgrade: delete the old app files before copying the new ones
; (so no DLL from an older version is left behind). Install folder ONLY - never ProgramData.
Type: files;          Name: "{app}\*.dll"
Type: files;          Name: "{app}\*.pdb"
Type: files;          Name: "{app}\*.json"
Type: filesandordirs; Name: "{app}\runtimes"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExeName}"
Name: "{autodesktop}\{#AppName}";  Filename: "{app}\{#AppExeName}"; Tasks: desktopicon

[Run]
; Runs elevated (the Setup is admin), so no PIN is asked - same as "Payroll.exe --db-settings".
Filename: "{app}\{#AppExeName}"; Parameters: "--db-settings"; \
    Description: "Open Database Settings now (first-time setup of this PC)"; \
    Flags: postinstall waituntilterminated; Check: NeedsConnectionSetup
; Opens as the signed-in Windows user (not as admin)
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; \
    Flags: postinstall nowait skipifsilent runasoriginaluser

; No [UninstallDelete] for ProgramData - on purpose (see the header).

[Code]
var
  PinPage: TInputQueryWizardPage;

function MachineFile(const FileName: String): String;
begin
  Result := ExpandConstant('{commonappdata}\PayrollApp\') + FileName;
end;

function PinAlreadySet: Boolean;
begin
  Result := FileExists(MachineFile('settingspin.json'));
end;

function NeedsConnectionSetup: Boolean;
begin
  Result := not FileExists(MachineFile('connectionsettings.json'));
end;

procedure InitializeWizard;
begin
  PinPage := CreateInputQueryPage(wpSelectTasks,
    'Application Settings PIN',
    'This PIN opens Database Settings from the Login screen (Ctrl+Shift+Alt+S).',
    'There is no Settings PIN on this computer yet. Enter one now (at least 4 characters, no spaces), ' +
    'or leave both boxes blank to skip. You can set it later with:' + #13#10 +
    '    Payroll.exe --set-settings-pin <PIN>   (Command Prompt as Administrator)');
  PinPage.Add('PIN:', True);
  PinPage.Add('Confirm PIN:', True);
end;

function ShouldSkipPage(PageID: Integer): Boolean;
begin
  Result := (PageID = PinPage.ID) and PinAlreadySet;
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Pin: String;
begin
  Result := True;
  if CurPageID <> PinPage.ID then Exit;

  Pin := PinPage.Values[0];
  if (Pin = '') and (PinPage.Values[1] = '') then Exit;   { skip }

  if Length(Pin) < 4 then
  begin
    MsgBox('The PIN must be at least 4 characters.', mbError, MB_OK);
    Result := False;
  end
  else if (Pos(' ', Pin) > 0) or (Pos('"', Pin) > 0) then
  begin
    MsgBox('The PIN cannot contain spaces or quotes.', mbError, MB_OK);
    Result := False;
  end
  else if Pin <> PinPage.Values[1] then
  begin
    MsgBox('The two PINs do not match.', mbError, MB_OK);
    Result := False;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
begin
  if CurStep <> ssPostInstall then Exit;
  if PinAlreadySet or (PinPage.Values[0] = '') then Exit;

  { This also creates C:\ProgramData\PayrollApp, secured. The app shows its own message. }
  if not Exec(ExpandConstant('{app}\{#AppExeName}'),
              '--set-settings-pin "' + PinPage.Values[0] + '"',
              '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    MsgBox('Could not set the Settings PIN (' + SysErrorMessage(ResultCode) + ').' + #13#10 +
           'Set it later with: Payroll.exe --set-settings-pin <PIN> (as Administrator).',
           mbError, MB_OK);
end;
