; Inno-Setup-Skript für HS-BitLockerContainer (Inno Setup 6).
; Wird von build.ps1 aufgerufen, das Version und Quellordner übergibt:
;   ISCC.exe /DAppVersion=1.0.0 /DSourceDir=<Paketordner> /DOutputDir=<dist> HS-BitLockerContainer.iss

#ifndef AppVersion
  #error AppVersion fehlt – bitte über build.ps1 bauen.
#endif
#ifndef SourceDir
  #error SourceDir fehlt – bitte über build.ps1 bauen.
#endif
#ifndef OutputDir
  #define OutputDir "..\dist"
#endif

#define AppName "HS-BitLockerContainer"
#define AppExe  "HS-BitLockerContainer.exe"

[Setup]
; Die AppId darf sich nach der ersten Veröffentlichung nie mehr ändern – sie verbindet Updates und
; Deinstallation mit früheren Versionen. Neues-Programm.ps1 setzt für jedes Programm eine eigene.
AppId={{87A6E95D-F782-4D0E-831E-68B3AAF169B9}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=HubeSoft
AppPublisherURL=https://hubesoft.de
AppSupportURL=https://hubesoft.de
AppCopyright=Copyright © 2026 HubeSoft – MIT License
AppComments={cm:AppComment}
VersionInfoVersion={#AppVersion}
VersionInfoCompany=HubeSoft
VersionInfoDescription={#AppName} Setup
VersionInfoProductName={#AppName}

; Abweichend von der Vorlage: Das Programm läuft immer mit Administratorrechten (VHDX anhängen,
; BitLocker). Es darf daher nicht in einem vom Benutzer beschreibbaren Ordner liegen, sonst könnte
; Schadsoftware die exe austauschen → Installation für alle Benutzer nach „Programme“.
PrivilegesRequired=admin
DefaultDirName={autopf}\HubeSoft\{#AppName}
DisableProgramGroupPage=yes
UninstallDisplayIcon={app}\{#AppExe}
UninstallDisplayName={#AppName}

; 64-Bit-Programm
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0

LicenseFile=..\LICENSE.txt
SetupIconFile=..\src\HSBitLockerContainer\app.ico
WizardStyle=modern
OutputDir={#OutputDir}
OutputBaseFilename={#AppName}_Setup
Compression=lzma2/max
SolidCompression=yes
; Läuft die App beim Update noch, wird sie zum Schließen aufgefordert
CloseApplications=yes

; Sprachauswahl beim Start, vorausgewählt ist die Windows-Sprache; die erste (Englisch) gilt als Rückfall
ShowLanguageDialog=yes

[Languages]
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "de"; MessagesFile: "compiler:Languages\German.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "fr"; MessagesFile: "compiler:Languages\French.isl"

[CustomMessages]
en.AppComment=Create, open and close encrypted BitLocker containers on any drive
de.AppComment=Verschlüsselte BitLocker-Container auf beliebigen Laufwerken erstellen, öffnen und schließen
es.AppComment=Crear, abrir y cerrar contenedores cifrados con BitLocker en cualquier unidad
fr.AppComment=Créer, ouvrir et fermer des conteneurs chiffrés BitLocker sur n’importe quel lecteur
en.InfoTitle=Before you start
de.InfoTitle=Vor dem Start
es.InfoTitle=Antes de empezar
fr.InfoTitle=Avant de commencer
en.InfoSub=Administrator rights and Windows edition
de.InfoSub=Administratorrechte und Windows-Edition
es.InfoSub=Derechos de administrador y edición de Windows
fr.InfoSub=Droits d’administrateur et édition de Windows
en.InfoText=• {#AppName} always runs with administrator rights, because attaching containers and BitLocker require them. Windows asks for confirmation at every start.%n%n• Creating encrypted containers requires Windows 10/11 Pro, Enterprise or Education. Windows Home cannot create BitLocker containers.%n%n• This is a pre-release that has not yet been tested on every Windows edition.
de.InfoText=• {#AppName} läuft immer mit Administratorrechten, weil das Anhängen von Containern und BitLocker sie benötigen. Windows fragt bei jedem Start nach.%n%n• Zum Erstellen verschlüsselter Container ist Windows 10/11 Pro, Enterprise oder Education nötig. Windows Home kann keine BitLocker-Container erstellen.%n%n• Dies ist eine Vorabversion, die noch nicht unter allen Windows-Editionen getestet wurde.
es.InfoText=• {#AppName} se ejecuta siempre con derechos de administrador, porque conectar contenedores y BitLocker los requieren. Windows pide confirmación en cada inicio.%n%n• Para crear contenedores cifrados se necesita Windows 10/11 Pro, Enterprise o Education. Windows Home no puede crear contenedores BitLocker.%n%n• Esta es una versión preliminar que aún no se ha probado en todas las ediciones de Windows.
fr.InfoText=• {#AppName} s’exécute toujours avec les droits d’administrateur, car l’attachement des conteneurs et BitLocker les exigent. Windows demande une confirmation à chaque démarrage.%n%n• La création de conteneurs chiffrés nécessite Windows 10/11 Professionnel, Entreprise ou Éducation. Windows Famille ne peut pas créer de conteneurs BitLocker.%n%n• Ceci est une préversion qui n’a pas encore été testée sur toutes les éditions de Windows.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; Comment: "{cm:AppComment}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#AppExe}"; Description: "{cm:LaunchProgram,{#AppName}}"; Flags: nowait postinstall skipifsilent

[Code]
// Hinweisseite nach der Begrüßung: Adminrechte, Windows-Edition, Vorabversion
procedure InitializeWizard;
var
  Seite: TOutputMsgWizardPage;
begin
  Seite := CreateOutputMsgPage(wpWelcome, CustomMessage('InfoTitle'), CustomMessage('InfoSub'), CustomMessage('InfoText'));
end;