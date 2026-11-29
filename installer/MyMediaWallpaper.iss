#define AppName "My Media Wallpaper"
#define AppVersion "0.1.0"
#define AppExe "MyMediaWallpaper.exe"
#define StartupValueName "MyMediaWallpaper_8F922D77_43AE_4E29_9EE0_02C7E774B591"
#ifndef SourceDir
  #define SourceDir "artifacts\publish"
#endif

[Setup]
AppId={{8F922D77-43AE-4E29-9EE0-02C7E774B591}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={localappdata}\Programs\My Media Wallpaper
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=artifacts\dist
OutputBaseFilename=MyMediaWallpaper-Setup-{#AppVersion}-win-x64
SetupIconFile=..\Resources\app.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UsePreviousTasks=yes
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "russian"; MessagesFile: "compiler:Languages\Russian.isl"

[Tasks]
Name: "autostart"; Description: "{cm:AutoStartTask}"; GroupDescription: "{cm:StartupOptions}"

[CustomMessages]
english.AutoStartTask=Start My Media Wallpaper when I sign in
russian.AutoStartTask=Запускать My Media Wallpaper при входе в Windows
english.StartupOptions=Startup options:
russian.StartupOptions=Параметры автозапуска:
english.StartupConflict=Could not change startup: another entry with the same name exists. It was left unchanged.
russian.StartupConflict=Не удалось изменить автозапуск: запись с таким именем уже существует. Она не была изменена.
english.StartupWriteFailed=Could not update the startup entry. Check Windows startup settings.
russian.StartupWriteFailed=Не удалось обновить запись автозапуска. Проверьте параметры автозагрузки Windows.
english.ExistingStartupShortcut=An existing MyMediaWallpaper startup shortcut was found. It was left unchanged, and the new startup entry was not enabled. After confirming the installed version works, remove the old shortcut yourself and run Setup again to enable the new startup entry.
russian.ExistingStartupShortcut=Найден существующий ярлык MyMediaWallpaper в автозагрузке. Он не изменён; новая запись автозапуска не включена. После проверки установленной версии удалите старый ярлык самостоятельно и снова запустите установщик, чтобы включить новый автозапуск.

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
const
  StartupKey = 'Software\Microsoft\Windows\CurrentVersion\Run';
  StartupValue = '{#StartupValueName}';

function ExpectedStartupCommand: String;
begin
  Result := '"' + ExpandConstant('{app}\{#AppExe}') + '" --startup';
end;

procedure UpdateStartup;
var
  Existing: String;
  Exists, IsOurs: Boolean;
begin
  Exists := RegValueExists(HKCU, StartupKey, StartupValue);
  IsOurs := False;
  if Exists and RegQueryStringValue(HKCU, StartupKey, StartupValue, Existing) then
    IsOurs := CompareText(Existing, ExpectedStartupCommand) = 0;

  if WizardIsTaskSelected('autostart') then
  begin
    if Exists and not IsOurs then
    begin
      Log('Startup value belongs to another command; left unchanged.');
      if not WizardSilent then MsgBox(CustomMessage('StartupConflict'), mbError, MB_OK);
    end
    else if not RegWriteStringValue(HKCU, StartupKey, StartupValue, ExpectedStartupCommand) then
    begin
      Log('Failed to write startup value.');
      if not WizardSilent then MsgBox(CustomMessage('StartupWriteFailed'), mbError, MB_OK);
    end;
  end
  else if IsOurs then
  begin
    if not RegDeleteValue(HKCU, StartupKey, StartupValue) then
    begin
      Log('Failed to remove startup value.');
      if not WizardSilent then MsgBox(CustomMessage('StartupWriteFailed'), mbError, MB_OK);
    end;
  end;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Existing: String;
begin
  if CurStep = ssPostInstall then
  begin
    if WizardIsTaskSelected('autostart') and FileExists(ExpandConstant('{userstartup}\MyMediaWallpaper.lnk')) then
    begin
      if RegQueryStringValue(HKCU, StartupKey, StartupValue, Existing) and
         (CompareText(Existing, ExpectedStartupCommand) = 0) then
        if not RegDeleteValue(HKCU, StartupKey, StartupValue) then
        begin
          Log('Failed to remove owned startup value while an old shortcut exists.');
          if not WizardSilent then MsgBox(CustomMessage('StartupWriteFailed'), mbError, MB_OK);
        end;
      Log('Existing user startup shortcut detected; new startup entry not enabled.');
      if not WizardSilent then MsgBox(CustomMessage('ExistingStartupShortcut'), mbInformation, MB_OK);
    end
    else UpdateStartup;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  Existing: String;
begin
  if CurUninstallStep = usUninstall then
    if RegQueryStringValue(HKCU, StartupKey, StartupValue, Existing) then
      if CompareText(Existing, ExpectedStartupCommand) = 0 then
        if not RegDeleteValue(HKCU, StartupKey, StartupValue) then
          Log('Failed to remove owned startup value.');
end;
