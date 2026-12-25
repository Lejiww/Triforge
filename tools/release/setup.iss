; Triforge's Windows setup (Inno Setup 6), made by tools/package-release.sh for x64 and x86:
;   ISCC /DVersion=1.0.0 /DNumber=1.0.0 /DArch=x64|x86 /DSource=<the package's Triforge folder> /DOut=<folder> setup.iss
; For the player alone, with no administrator's rights: Triforge keeps the profiles, saves and mods in its own folder,
; which must stay writable. An update replaces the program's files only; uninstalling leaves the player's.
#if Arch == "x64"
  #define Compatible "x64compatible"
#else
  #define Compatible "x86compatible"
#endif

[Setup]
AppId={{7C0B6B1E-5C0E-4B7C-9C2B-2E7B5B0A7F31}
AppName=Triforge
AppVersion={#Version}
AppVerName=Triforge {#Version}
AppPublisher=Lejiww
AppPublisherURL=https://github.com/Lejiww/Triforge
AppSupportURL=https://github.com/Lejiww/Triforge/issues
AppUpdatesURL=https://github.com/Lejiww/Triforge/releases/latest
VersionInfoVersion={#Number}
DefaultDirName={autopf}\Triforge
DefaultGroupName=Triforge
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed={#Compatible}
#if Arch == "x64"
ArchitecturesInstallIn64BitMode=x64compatible
#endif
MinVersion=10.0
LicenseFile={#Source}\LICENSE.txt
SetupIconFile={#Source}\Launcher\Icon.ico
UninstallDisplayIcon={app}\Launcher\TriforgeLauncher.exe
UninstallDisplayName=Triforge
WizardStyle=modern
Compression=lzma2/max
SolidCompression=yes
CloseApplications=yes
ChangesAssociations=yes
RestartApplications=no
OutputDir={#Out}
OutputBaseFilename=Triforge-{#Version}-win-{#Arch}-setup

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
en.WebView=The launcher's window needs Microsoft Edge WebView2, which is not on this computer. Setup will download it from Microsoft and install it.
fr.WebView=La fenêtre du launcher a besoin de Microsoft Edge WebView2, absent de cet ordinateur. L'installation va le télécharger chez Microsoft et l'installer.
en.WebViewFailed=Microsoft Edge WebView2 could not be installed. Triforge will be installed, but its launcher will not open until you install WebView2 from Microsoft's site.
fr.WebViewFailed=Microsoft Edge WebView2 n'a pas pu être installé. Triforge va être installé, mais son launcher ne s'ouvrira pas tant que WebView2 ne sera pas installé depuis le site de Microsoft.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

; An update: the program's own files of the version before go first (never Profiles, saves, Mods, LauncherData, settings)
[InstallDelete]
Type: filesandordirs; Name: "{app}\Launcher"
Type: filesandordirs; Name: "{app}\Editor"
Type: filesandordirs; Name: "{app}\DevPanel"
Type: filesandordirs; Name: "{app}\ModKit"
Type: filesandordirs; Name: "{app}\Content"
Type: filesandordirs; Name: "{app}\runtimes"
Type: files; Name: "{app}\*.dll"

[Files]
Source: "{#Source}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\Triforge"; Filename: "{app}\Launcher\TriforgeLauncher.exe"
Name: "{autodesktop}\Triforge"; Filename: "{app}\Launcher\TriforgeLauncher.exe"; Tasks: desktopicon

; A mod's file opens with Triforge; the files the mods open (seeds, settings) only list it under "Open with": what the player
; opens them with now stays
[Registry]
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe"; ValueType: string; ValueName: "FriendlyAppName"; ValueData: "Triforge"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\shell\open\command"; ValueType: string; ValueData: """{app}\Launcher\TriforgeLauncher.exe"" ""%1"""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".tfmod"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".aplttp"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".bps"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".sfc"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".smc"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".archipelago"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".yaml"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".yml"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".json"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".txt"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Applications\TriforgeLauncher.exe\SupportedTypes"; ValueType: string; ValueName: ".zip"; ValueData: ""
Root: HKA; Subkey: "Software\Classes\Triforge.Mod"; ValueType: string; ValueData: "Triforge mod"; Flags: uninsdeletekey
Root: HKA; Subkey: "Software\Classes\Triforge.Mod\DefaultIcon"; ValueType: string; ValueData: "{app}\Launcher\Icon.ico"
Root: HKA; Subkey: "Software\Classes\Triforge.Mod\shell\open\command"; ValueType: string; ValueData: """{app}\Launcher\TriforgeLauncher.exe"" ""%1"""
Root: HKA; Subkey: "Software\Classes\.tfmod\OpenWithProgids"; ValueType: string; ValueName: "Triforge.Mod"; ValueData: ""; Flags: uninsdeletevalue
Root: HKA; Subkey: "Software\Classes\.tfmod"; ValueType: string; ValueData: "Triforge.Mod"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\Launcher\TriforgeLauncher.exe"; Description: "{cm:LaunchProgram,Triforge}"; Flags: nowait postinstall skipifsilent
; An update made by the launcher (Model/ProgramUpdate), which gives /RELAUNCH=1: it opens again
Filename: "{app}\Launcher\TriforgeLauncher.exe"; Parameters: "--UPDATED=0"; Flags: nowait; Check: FromTheLauncher

[Code]
const
  WebViewKey = 'Microsoft\EdgeUpdate\Clients\{F3017226-FE2A-4295-8BDF-00C3A9A7E4C5}';
  WebViewSetup = 'https://go.microsoft.com/fwlink/p/?LinkId=2124703';

function FromTheLauncher: Boolean;
begin
  Result := ExpandConstant('{param:RELAUNCH|0}') = '1';
end;

function KeyHas(Root: Integer; Key: String): Boolean;
var V: String;
begin
  Result := RegQueryStringValue(Root, Key, 'pv', V) and (V <> '') and (V <> '0.0.0.0');
end;

function HasWebView: Boolean;
begin
  Result := KeyHas(HKLM32, 'SOFTWARE\' + WebViewKey) or KeyHas(HKCU, 'Software\' + WebViewKey);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var Code: Integer; Done: Boolean;
begin
  Result := '';
  if HasWebView then
    exit;
  SuppressibleMsgBox(CustomMessage('WebView'), mbInformation, MB_OK, IDOK);
  Done := False;
  try
    DownloadTemporaryFile(WebViewSetup, 'webview2.exe', '', nil);
    Done := Exec(ExpandConstant('{tmp}\webview2.exe'), '/silent /install', '', SW_SHOW, ewWaitUntilTerminated, Code);
  except
    Log(GetExceptionMessage);
  end;
  if not Done or not HasWebView then
    SuppressibleMsgBox(CustomMessage('WebViewFailed'), mbError, MB_OK, IDOK);
end;
