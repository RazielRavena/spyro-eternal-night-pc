; Installer of the Eternal Night PC port (Inno Setup 6). It carries none of the game: the launcher, the build scripts,
; this project's fixes and a prepared copy of ps2-native-recomp's source (dist\recomp, from scripts\stage_installer.py).
; The game is built on the player's computer from the player's own disc image, by the launcher.
;   python3 scripts/stage_installer.py                                  (WSL or any Python 3 with git)
;   powershell -ExecutionPolicy Bypass -File scripts\build-installer.ps1 (builds the launcher, then runs ISCC)

#define Repo AddBackslash(SourcePath) + ".."
#define Stage Repo + "\dist\recomp"
#define GameName "SpyroEternalNight"
#if !FileExists(Repo + "\SpyroEternalNight.exe")
  #error SpyroEternalNight.exe is missing: run scripts\build-launcher.ps1 first
#endif
; the launcher's AssemblyFileVersion (launcher\Program.cs) is the version of the whole port
#define AppVersion GetVersionNumbersString(Repo + "\SpyroEternalNight.exe")
#if !FileExists(Stage + "\.spyro-prepared")
  #error dist\recomp is missing: run  python3 scripts/stage_installer.py  first
#endif

[Setup]
AppId={{F5E72ED4-DD4E-48AE-BC1F-F65268B5C710}
AppName=The Legend of Spyro: The Eternal Night - PC port
AppVersion={#AppVersion}
AppVerName=The Eternal Night PC port {#AppVersion}
AppPublisher=RazielRavena (fan project)
AppPublisherURL=https://github.com/RazielRavena/spyro-eternal-night-pc
AppSupportURL=https://github.com/RazielRavena/spyro-eternal-night-pc/issues
; Per-user install (no administrator): {autopf} is %LOCALAPPDATA%\Programs, where the launcher can write work\
PrivilegesRequired=lowest
DefaultDirName={autopf}\Spyro Eternal Night PC
DisableDirPage=no
DefaultGroupName=The Eternal Night PC port
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
AppMutex=SpyroEternalNightPCLauncher
CloseApplications=yes
UninstallDisplayIcon={app}\SpyroEternalNight.exe
UninstallDisplayName=The Eternal Night PC port
OutputDir={#Repo}\dist
OutputBaseFilename=SpyroEternalNight-PC-{#AppVersion}-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
LicenseFile={#Repo}\LICENSE
#if FileExists(Repo + "\launcher\app.ico")
SetupIconFile={#Repo}\launcher\app.ico
#endif

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[CustomMessages]
en.NoGame=This installs the launcher only, without any of the game. When it opens, choose a disc image (.iso) of your own The Eternal Night disc (USA, SLUS-21607); the game is then built on this computer, which takes 10 to 20 minutes, downloads about 300 MB of build tools and needs about 8 GB of free space.
pt.NoGame=Isto instala só o launcher, sem nada do jogo. Quando ele abrir, escolha a imagem (.iso) do seu próprio disco de The Eternal Night (EUA, SLUS-21607); o jogo é montado neste computador, o que leva de 10 a 20 minutos, baixa cerca de 300 MB de ferramentas e precisa de uns 8 GB livres.
en.NonAscii=The folder%n%n%1%n%nhas letters outside plain English (accents, other alphabets). The build tools may fail in such a folder. A folder such as C:\Games\Spyro Eternal Night PC is safer.%n%nUse this folder anyway?
pt.NonAscii=A pasta%n%n%1%n%ntem letras fora do inglês simples (acentos, outros alfabetos). As ferramentas da montagem podem falhar numa pasta assim. Uma pasta como C:\Jogos\Spyro Eternal Night PC é mais segura.%n%nUsar esta pasta mesmo assim?
en.DeleteWork=Also delete the game built on this computer and the downloaded build tools (the work folder, several GB)?%n%nYour memory card, its backups and your keys are copied first to:%n%1
pt.DeleteWork=Apagar também o jogo montado neste computador e as ferramentas baixadas (a pasta work, vários GB)?%n%nO seu memory card, os backups dele e as suas teclas são copiados antes para:%n%1
en.LaunchNow=Open the launcher
pt.LaunchNow=Abrir o launcher

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#Repo}\SpyroEternalNight.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Repo}\scripts\build-game.ps1"; DestDir: "{app}\scripts"; Flags: ignoreversion
Source: "{#Repo}\game\*"; DestDir: "{app}\game"; Flags: ignoreversion recursesubdirs
Source: "{#Repo}\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "{#Repo}\THIRD_PARTY_NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Repo}\README.md"; DestDir: "{app}"; Flags: ignoreversion
; ps2-native-recomp with this project's fixes. An update replaces its files and leaves what the build made or
; downloaded (tools, build, the game's folder); entries.txt is only written when missing, because port.sh adds the
; code it finds there (build-game.ps1 merges the project's own list in on every build)
Source: "{#Stage}\*"; DestDir: "{app}\work\recomp"; Excludes: "\games\{#GameName}\entries.txt"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "{#Stage}\games\{#GameName}\entries.txt"; DestDir: "{app}\work\recomp\games\{#GameName}"; Flags: onlyifdoesntexist uninsneveruninstall

[Icons]
Name: "{autoprograms}\The Eternal Night PC port"; Filename: "{app}\SpyroEternalNight.exe"
Name: "{autodesktop}\The Eternal Night PC port"; Filename: "{app}\SpyroEternalNight.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\SpyroEternalNight.exe"; Description: "{cm:LaunchNow}"; Flags: nowait postinstall skipifsilent

[Code]
var
  DeleteWork: Boolean;

procedure InitializeWizard;
begin
  { the first page says plainly that the game is not inside }
  WizardForm.WelcomeLabel2.Caption := WizardForm.WelcomeLabel2.Caption + #13#10#13#10 + CustomMessage('NoGame');
end;

function NextButtonClick(CurPageID: Integer): Boolean;
var
  Dir: String;
  I: Integer;
begin
  Result := True;
  if CurPageID = wpSelectDir then
  begin
    Dir := WizardDirValue;
    for I := 1 to Length(Dir) do
      if Ord(Dir[I]) > 127 then
      begin
        Result := SuppressibleMsgBox(FmtMessage(CustomMessage('NonAscii'), [Dir]), mbConfirmation, MB_YESNO, IDYES) = IDYES;
        Exit;
      end;
  end;
end;

function SavesFolder: String;
begin
  Result := ExpandConstant('{userdocs}\The Eternal Night PC saves');
end;

procedure CopyIfThere(const Source, Target: String);
begin
  if FileExists(Source) then
    FileCopy(Source, Target, False);
end;

{ the memory card, its backups (work\saves) and keys.ini go to Documents before work\ is deleted }
procedure KeepSaves;
var
  Work, GameDir, Target: String;
  Found: TFindRec;
begin
  Work := ExpandConstant('{app}\work');
  GameDir := Work + '\recomp\games\{#GameName}';
  Target := SavesFolder + '\' + GetDateTimeString('yyyy-mm-dd_hh-nn-ss', '-', '-');
  ForceDirectories(Target);
  CopyIfThere(GameDir + '\{#GameName}.ps2', Target + '\{#GameName}.ps2');
  CopyIfThere(GameDir + '\keys.ini', Target + '\keys.ini');
  CopyIfThere(Work + '\launcher.ini', Target + '\launcher.ini');
  if FindFirst(Work + '\saves\*.ps2', Found) then
  begin
    try
      repeat
        CopyIfThere(Work + '\saves\' + Found.Name, Target + '\' + Found.Name);
      until not FindNext(Found);
    finally
      FindClose(Found);
    end;
  end;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    DeleteWork := False;
    if DirExists(ExpandConstant('{app}\work')) then
      DeleteWork := SuppressibleMsgBox(FmtMessage(CustomMessage('DeleteWork'), [SavesFolder]), mbConfirmation,
        MB_YESNO or MB_DEFBUTTON2, IDNO) = IDYES;
    if DeleteWork then
      KeepSaves;
  end;
  if (CurUninstallStep = usPostUninstall) and DeleteWork then
  begin
    DelTree(ExpandConstant('{app}\work'), True, True, True);
    RemoveDir(ExpandConstant('{app}\scripts'));
    RemoveDir(ExpandConstant('{app}'));
  end;
end;
