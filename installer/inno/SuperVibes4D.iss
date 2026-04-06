; ════════════════════════════════════════════════════════════════════
; SuperVibes 4D — Inno Setup installer script
;
; DO NOT compile this file directly — run Build-And-Package.ps1 instead.
; That script builds the DLL and passes the correct paths to iscc.exe.
;
; End users need ONLY Revit 2025.  No .NET SDK, no Visual Studio.
; ════════════════════════════════════════════════════════════════════

; ── Overridable defines (passed via /D flags from Build-And-Package.ps1) ──
#ifndef AppVersion
  #define AppVersion "1.0.0"
#endif
#ifndef BuildOut
  #define BuildOut "..\..\src\SuperVibes4D\bin\Release\net8.0-windows"
#endif
#ifndef ResSrc
  #define ResSrc "..\..\src\SuperVibes4D\Resources"
#endif
#ifndef OutputDir
  #define OutputDir "..\output"
#endif

; ── Fixed defines ──────────────────────────────────────────────────
#define AppName      "SuperVibes 4D"
#define AppPublisher "SuperVibes"
#define AppGUID      "A1B2C3D4-E5F6-7890-ABCD-EF1234567890"


; ── Setup section ──────────────────────────────────────────────────
[Setup]
AppId={#AppGUID}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher={#AppPublisher}
AppSupportURL=https://github.com/VDC-Austin-KA/supervibes01
AppUpdatesURL=https://github.com/VDC-Austin-KA/supervibes01/releases

; Per-user install — no admin rights needed
PrivilegesRequired=lowest

; Install DLL into a SuperVibes4D subfolder so it doesn't clutter the addins dir
DefaultDirName={userappdata}\Autodesk\Revit\Addins\2025\SuperVibes4D
DisableDirPage=yes

; No start-menu folder except the uninstaller shortcut
DefaultGroupName={#AppName}
DisableProgramGroupPage=yes

; Output
OutputDir={#OutputDir}
OutputBaseFilename=SuperVibes4D_Setup_{#AppVersion}

; Icon — use default if the file is absent
#if FileExists("icons\setup_icon.ico")
SetupIconFile=icons\setup_icon.ico
#endif

; Compression (makes the .exe as small as possible)
Compression=lzma2/ultra64
SolidCompression=yes

; UI
WizardStyle=modern
WizardSizePercent=110

; Uninstall entry
UninstallDisplayName={#AppName}
UninstallDisplayIcon={userappdata}\Autodesk\Revit\Addins\2025\SuperVibes4D\SuperVibes4D.dll

; Version info embedded in the .exe
VersionInfoVersion={#AppVersion}.0
VersionInfoCompany={#AppPublisher}
VersionInfoDescription={#AppName} Revit 2025 Plugin Installer
VersionInfoProductName={#AppName}
VersionInfoProductVersion={#AppVersion}


; ── Revit 2025 prerequisite check + post-install .addin patch ─────
[Code]
function InitializeSetup(): Boolean;
var
  revitExe: String;
begin
  revitExe := ExpandConstant('{pf}\Autodesk\Revit 2025\Revit.exe');
  if not FileExists(revitExe) then
  begin
    MsgBox(
      'Revit 2025 does not appear to be installed on this machine.' + #13#10 +
      #13#10 +
      'SuperVibes 4D requires Revit 2025.' + #13#10 +
      'Please install it from your Autodesk account and re-run this installer.',
      mbError, MB_OK);
    Result := False;
  end
  else
    Result := True;
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  AddinFile, Content, OldPath, NewPath: String;
begin
  if CurStep = ssPostInstall then
  begin
    // Patch the Assembly element in the installed .addin to use the full
    // absolute path for this user so Revit always finds the DLL.
    AddinFile := ExpandConstant('{userappdata}\Autodesk\Revit\Addins\2025\SuperVibes4D.addin');
    OldPath   := '<Assembly>SuperVibes4D\SuperVibes4D.dll</Assembly>';
    NewPath   := '<Assembly>' +
                 ExpandConstant('{userappdata}\Autodesk\Revit\Addins\2025\SuperVibes4D\SuperVibes4D.dll') +
                 '</Assembly>';
    if LoadStringFromFile(AddinFile, Content) then
    begin
      StringChangeEx(Content, OldPath, NewPath, False);
      SaveStringToFile(AddinFile, Content, False);
    end;
  end;
end;


; ── Files ──────────────────────────────────────────────────────────
[Files]

; Main DLL  → %APPDATA%\...\SuperVibes4D\
Source: "{#BuildOut}\SuperVibes4D.dll"; \
    DestDir: "{app}"; \
    Flags: ignoreversion

; Shared parameter definition file
Source: "{#ResSrc}\SuperVibes4D.SharedParameters.txt"; \
    DestDir: "{app}\Resources"; \
    Flags: ignoreversion

; .addin manifest → %APPDATA%\...\2025\   (one level up — where Revit scans)
Source: "SuperVibes4D.addin"; \
    DestDir: "{userappdata}\Autodesk\Revit\Addins\2025"; \
    Flags: ignoreversion

; Toolbar icons (optional — won't fail if absent)
Source: "icons\*.png"; \
    DestDir: "{app}\Icons"; \
    Flags: ignoreversion skipifsourcedoesntexist


; ── Start-menu shortcut to uninstaller ────────────────────────────
[Icons]
Name: "{group}\Uninstall {#AppName}"; Filename: "{uninstallexe}"


; ── Registry — version record ─────────────────────────────────────
[Registry]
Root: HKCU; \
    Subkey: "Software\SuperVibes\SuperVibes4D"; \
    ValueType: string; ValueName: "InstallPath"; ValueData: "{app}"; \
    Flags: uninsdeletekey
Root: HKCU; \
    Subkey: "Software\SuperVibes\SuperVibes4D"; \
    ValueType: string; ValueName: "Version"; ValueData: "{#AppVersion}"


; ── Post-install message ───────────────────────────────────────────
[Messages]
FinishedLabel=SuperVibes 4D {#AppVersion} has been installed.%n%nLaunch Revit 2025 — you'll find the SuperVibes 4D tab in the ribbon.
