; =====================================================================
;  Deploy\PayrollApp.iss  -  Installer ng Pacsports Payroll (Delivery 11)
; ---------------------------------------------------------------------
;  Kailangan: Inno Setup 6.3 o mas bago (https://jrsoftware.org/isinfo.php).
;  Paano:     patakbuhin ang Deploy\build-release.cmd (test + publish + ito),
;             o kaya: i-publish muna (FolderProfile), tapos buksan ito sa Inno Setup > Compile.
;  Output:    Deploy\Output\PayrollApp_Setup_<version>.exe
;
;  Ang ginagawa ng Setup:
;    - Naka-install sa C:\Program Files\PACSPORTS\Payroll (para sa LAHAT ng Windows user ng PC).
;      Kailangan ng administrator (UAC) - pareho rin sa first-time setup ng C:\ProgramData\PayrollApp.
;    - Self-contained: kasama na ang .NET 10 runtime. Walang ibang kailangang i-install.
;    - UPGRADE: patakbuhin lang ulit ang bagong Setup. Sinasara muna ang Payroll.exe kung bukas,
;      binubura ang mga lumang DLL sa install folder, tapos kinokopya ang bago.
;    - HINDI GINAGALAW ang C:\ProgramData\PayrollApp (PIN + database connection) - kahit sa upgrade
;      o sa uninstall. Hindi rin ito ginagawa ng Setup mismo: ang app (naka-admin) ang gumagawa at
;      nagse-secure nito (Users = Read lang). Kapag ang Setup ang gumawa, mamanahin ang default na
;      permissions ng ProgramData kung saan puwedeng gumawa ng file ang ordinaryong user.
;    - Bagong PC (wala pang PIN): may page para sa Settings PIN, tapos may checkbox sa dulo
;      para buksan agad ang Database Settings.
;    - Hindi rin binubura ang logs (%LOCALAPPDATA%\PayrollApp\Logs) at theme settings (%APPDATA%\PayrollApp).
;
;  HUWAG PALITAN ANG AppId - ito ang paraan ng Windows para malaman na upgrade ito ng parehong app.
; =====================================================================

#define AppName      "Pacsports Payroll"
#define AppPublisher "PACSPORTS"
#define AppExeName   "Payroll.exe"
#define PublishDir   SourcePath + "..\publish\win-x64"

#if !FileExists(PublishDir + "\" + AppExeName)
  #error Wala pang publish output sa publish\win-x64. Patakbuhin muna ang Deploy\build-release.cmd (o Publish > FolderProfile sa Visual Studio).
#endif

; Galing sa <VersionPrefix> ng Payroll.vbproj (hal. 1.11.0.0)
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
; Windows 10 version 1809 pataas (lahat ng Windows 11 ay pasok)
MinVersion=10.0.17763
OutputDir=Output
OutputBaseFilename=PayrollApp_Setup_{#AppVersion}
SetupIconFile=..\Payroll\App_Logo.ico
UninstallDisplayIcon={app}\{#AppExeName}
UninstallDisplayName={#AppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
; Isasara ang Payroll.exe kung bukas habang nag-a-upgrade
CloseApplications=yes
RestartApplications=no
; Huwag i-on ang SetupLogging: nakatala sa log ang mga command line, at ayaw nating mapunta roon ang PIN.

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[InstallDelete]
; Malinis na upgrade: tanggalin ang mga lumang file ng app bago kopyahin ang bago
; (para walang matirang DLL na wala na sa bagong version). Install folder LANG - hindi ang ProgramData.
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
; Elevated ito (naka-admin ang Setup) kaya walang PIN na hihingin - pareho ng "Payroll.exe --db-settings".
Filename: "{app}\{#AppExeName}"; Parameters: "--db-settings"; \
    Description: "Open Database Settings now (first-time setup of this PC)"; \
    Flags: postinstall waituntilterminated; Check: NeedsConnectionSetup
; Bubuksan bilang ang naka-login na Windows user (hindi admin)
Filename: "{app}\{#AppExeName}"; Description: "{cm:LaunchProgram,{#AppName}}"; \
    Flags: postinstall nowait skipifsilent runasoriginaluser

; Walang [UninstallDelete] para sa ProgramData - sinasadya (tingnan sa itaas).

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

  { Gagawin din nito ang C:\ProgramData\PayrollApp na naka-secure. May lalabas na mensahe galing sa app. }
  if not Exec(ExpandConstant('{app}\{#AppExeName}'),
              '--set-settings-pin "' + PinPage.Values[0] + '"',
              '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
    MsgBox('Could not set the Settings PIN (' + SysErrorMessage(ResultCode) + ').' + #13#10 +
           'Set it later with: Payroll.exe --set-settings-pin <PIN> (as Administrator).',
           mbError, MB_OK);
end;
