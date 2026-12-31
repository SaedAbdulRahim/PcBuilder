; ============================================================================
; PcBuilder — Teknik Servis ve Yapay Zeka Destekli Sistem Toplama Otomasyonu
; Fırat Üniversitesi - Yazılım Mühendisliği Bölümü (YMH219)
; Geliştiren: 260541332 Saed ABDUL RAHIM
; Inno Setup 6 Kurulum Betiği (.iss)
; ============================================================================

#define MyAppName "PcBuilder — Teknik Servis ve Sistem Toplama Otomasyonu"
#define MyAppShortName "PcBuilder"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Saed ABDUL RAHIM (Fırat Üniversitesi YMH219)"
#define MyAppURL "https://github.com/SaedAbdulRahim/PcBuilder"
#define MyAppExeName "PcBuilder.UI.exe"
#define BuildOutputDir "..\PcBuilder.UI\bin\Debug\net10.0-windows"

[Setup]
AppId={{8F4C9B12-5D3A-4E71-9C24-260541332001}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppShortName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppShortName}
DefaultGroupName={#MyAppShortName}
DisableProgramGroupPage=yes
OutputDir=.
OutputBaseFilename=PcBuilder-Setup
SetupIconFile=..\PcBuilder.UI\Assets\app.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/normal
SolidCompression=yes
WizardStyle=modern
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "turkish"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; Uygulama ikili dosyaları (geliştiriciye özel appsettings.json gizli anahtarları hariç tutulur)
Source: "{#BuildOutputDir}\*"; DestDir: "{app}"; Excludes: "appsettings.json,*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs
; Örnek yapılandırma şablonunu hedef dizinde appsettings.json yoksa kopyala
Source: "..\PcBuilder.UI\appsettings.example.json"; DestDir: "{app}"; DestName: "appsettings.json"; Flags: onlyifdoesntexist uninsneveruninstall

[Icons]
Name: "{autoprograms}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppShortName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "notepad.exe"; Parameters: """{app}\appsettings.json"""; Description: "PostgreSQL ve Gemini ayarları için appsettings.json dosyasını düzenle"; Flags: postinstall shellexec skipifsilent unchecked
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppShortName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent
