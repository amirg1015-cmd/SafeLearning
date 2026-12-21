; ===== סקריפט ההתקנה של Safe Learning =====

#define MyAppName "Safe Learning"
#define MyAppVersion "1.0"
#define MyAppExeName "SafeLearning.exe"
; התיקייה הראשית של הפרויקט בשולחן העבודה
#define ProjectFolder "C:\Users\amirg\OneDrive\Desktop\Safe Learning"

[Setup]
; מזהה קבוע של התוכנה, כדי ש-Windows יזהה עדכונים והסרה
AppId={{8F3A2C1E-5B7D-4E9A-9C2F-1A6B3D4E5F70}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
; תיקיית ההתקנה: C:\Program Files\Safe Learning
DefaultDirName={autopf}\Safe Learning
DefaultGroupName=Safe Learning
UninstallDisplayIcon={app}\{#MyAppExeName}
; קובץ ההתקנה ייווצר בתיקייה Installer בתוך Safe Learning
OutputDir={#ProjectFolder}\Installer
OutputBaseFilename=SafeLearning_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
; התוכנה נבנתה ל-64 ביט
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
; אשף ההתקנה בעברית
Name: "hebrew"; MessagesFile: "compiler:Languages\Hebrew.isl"

[Tasks]
; תיבת סימון: ליצור קיצור דרך בשולחן העבודה
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
; הקובץ שיצרנו ב-Publish
Source: "{#ProjectFolder}\Publish\SafeLearning.exe"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
; קיצורי דרך בתפריט התחל ובשולחן העבודה
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
; בסוף ההתקנה: אפשרות לפתוח את התוכנה
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent