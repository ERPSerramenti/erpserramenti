; ============================================================================
; ErpSerramenti - Script di installazione Inno Setup 6.4
; Gestionale per serramentisti - Open Source GPLv3
; ============================================================================

#ifndef AppVersion
  #define AppVersion "0.1.0"
#endif

#ifndef PublishDir
  #define PublishDir "..\..\publish\win-x64"
#endif

[Setup]
; Identificativo univoco del programma (non cambiare mai)
AppId={{A3C7E1B2-4F8D-5A6C-9B0E-2D1F3E5A7C9B}
AppName=ErpSerramenti
AppVersion={#AppVersion}
AppPublisher=ErpSerramenti
DefaultDirName={autopf}\ErpSerramenti
DefaultGroupName=ErpSerramenti
PrivilegesRequired=admin
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\..\dist
OutputBaseFilename=ErpSerramenti-Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
LicenseFile=..\..\LICENSE
UninstallDisplayIcon={app}\ErpSerramenti.Desktop.exe

[Languages]
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Types]
Name: "postazione"; Description: "Postazione: solo il programma"
Name: "server"; Description: "Server: programma e database PostgreSQL per tutte le postazioni"

[Components]
Name: "app"; Description: "ErpSerramenti"; Types: postazione server; Flags: fixed
Name: "server"; Description: "Database PostgreSQL (scaricato da internet, circa 370 MB)"; Types: server

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\ErpSerramenti"; Filename: "{app}\ErpSerramenti.Desktop.exe"
Name: "{autodesktop}\ErpSerramenti"; Filename: "{app}\ErpSerramenti.Desktop.exe"
Name: "{group}\Disinstalla ErpSerramenti"; Filename: "{uninstallexe}"

[Run]
Filename: "{app}\ErpSerramenti.Desktop.exe"; Description: "Apri ErpSerramenti"; Flags: postinstall nowait skipifsilent

[Code]
// ============================================================================
// Costanti per la configurazione del server PostgreSQL
// ============================================================================
const
  PgVersion   = '18';
  PgUrl       = 'https://get.enterprisedb.com/postgresql/postgresql-18.4-2-windows-x64.exe';
  PgPort      = '5432';
  DbName      = 'erpserramenti';
  DbUser      = 'erp';
  ServiceName = 'postgresql-erpserramenti';
  // Pascal Script non accetta costanti dentro le funzioni
  Charset     = 'ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789';

// ============================================================================
// Variabili globali
// ============================================================================
var
  DownloadPage: TDownloadWizardPage;
  SuperPassword: String;
  UserPassword: String;
  PgAlreadyInstalled: Boolean;

// ============================================================================
// Genera una password casuale di Len caratteri
// Usa lettere maiuscole, minuscole e cifre
// ============================================================================
function RandomPassword(Len: Integer): String;
var
  I: Integer;
begin
  Result := '';
  for I := 1 to Len do
    Result := Result + Charset[Random(Length(Charset)) + 1];
end;

// ============================================================================
// Percorso della cartella bin di PostgreSQL
// ============================================================================
function PgBinDir: String;
begin
  Result := ExpandConstant('{commonpf64}\PostgreSQL\') + PgVersion + '\bin';
end;

// ============================================================================
// Percorso della cartella dati di PostgreSQL
// ============================================================================
function PgDataDir: String;
begin
  Result := ExpandConstant('{commonpf64}\PostgreSQL\') + PgVersion + '\data';
end;

// ============================================================================
// Inizializzazione della procedura guidata
// Crea la pagina di download e genera le password casuali
// ============================================================================
procedure InitializeWizard;
begin
  DownloadPage := CreateDownloadPage(
    SetupMessage(msgWizardPreparing),
    'Scarico il database PostgreSQL...',
    nil
  );
  SuperPassword := RandomPassword(20);
  UserPassword  := RandomPassword(20);
  PgAlreadyInstalled := False;
end;

// ============================================================================
// Gestisce il clic sul pulsante "Avanti"
// Se il componente server è stato scelto, scarica PostgreSQL
// ============================================================================
function NextButtonClick(CurPageID: Integer): Boolean;
var
  ExMsg: String;
begin
  Result := True;

  if (CurPageID = wpReady) and WizardIsComponentSelected('server') then
  begin
    // Controlla se PostgreSQL è già installato
    if FileExists(PgBinDir + '\psql.exe') then
    begin
      PgAlreadyInstalled := True;
      MsgBox(
        'PostgreSQL è già installato su questo computer: il programma lo userà, ' +
        'ma il database va preparato a mano. ' +
        'Al primo avvio scegli "In rete" e scrivi i dati del tuo database.',
        mbInformation, MB_OK
      );
    end
    else
    begin
      // Scarica il file di installazione di PostgreSQL
      DownloadPage.Clear;
      DownloadPage.Add(PgUrl, 'postgresql-setup.exe', '');
      DownloadPage.Show;
      try
        DownloadPage.Download;
        Result := True;
      except
        if DownloadPage.AbortedByUser then
          Log('Download annullato dall''utente.')
        else
        begin
          ExMsg := GetExceptionMessage;
          SuppressibleMsgBox(
            AddPeriod(ExMsg),
            mbCriticalError,
            MB_OK,
            IDOK
          );
          Result := False;
        end;
      end;
      DownloadPage.Hide;
    end;
  end;
end;

// ============================================================================
// Gestisce i passaggi dell'installazione
// Esegue la configurazione del server PostgreSQL dopo l'installazione
// ============================================================================
procedure CurStepChanged(CurStep: TSetupStep);
var
  ResultCode: Integer;
  CmdFile: String;
  CmdContent: String;
  ConfigDir: String;
  ConfigFile: String;
  ConfigContent: String;
  DesktopFile: String;
  DesktopContent: String;
  ComputerName: String;
begin
  if (CurStep <> ssPostInstall) then Exit;
  if not WizardIsComponentSelected('server') then Exit;
  if PgAlreadyInstalled then Exit;

  // ------------------------------------------------------------------
  // 1. Installazione silenziosa di PostgreSQL
  // ------------------------------------------------------------------
  WizardForm.StatusLabel.Caption :=
    'Installo il database PostgreSQL (può richiedere qualche minuto)...';

  ResultCode := 0;
  if not Exec(
    ExpandConstant('{tmp}\postgresql-setup.exe'),
    '--mode unattended --unattendedmodeui minimal ' +
    '--superpassword "' + SuperPassword + '" ' +
    '--serverport ' + PgPort + ' ' +
    '--servicename ' + ServiceName + ' ' +
    '--prefix "' + ExpandConstant('{commonpf64}\PostgreSQL\') + PgVersion + '" ' +
    '--datadir "' + PgDataDir + '" ' +
    '--disable-components pgAdmin,stackbuilder',
    '',
    SW_SHOW,
    ewWaitUntilTerminated,
    ResultCode
  ) or (ResultCode <> 0) then
  begin
    MsgBox(
      'Errore durante l''installazione di PostgreSQL.' + #13#10 +
      'Il programma è stato installato ma il database non è pronto.' + #13#10 +
      'Puoi installare PostgreSQL a mano e poi configurare ErpSerramenti.',
      mbError, MB_OK
    );
    Exit;
  end;

  // ------------------------------------------------------------------
  // 2. Creazione del database e dell'utente tramite script batch
  // ------------------------------------------------------------------
  CmdFile := ExpandConstant('{tmp}\prepara-db.cmd');

  CmdContent :=
    '@echo off' + #13#10 +
    'set PGPASSWORD=' + SuperPassword + #13#10 +
    '"' + PgBinDir + '\psql.exe" -h localhost -p ' + PgPort + ' -U postgres -d postgres -c "CREATE ROLE ' + DbUser + ' LOGIN PASSWORD ''' + UserPassword + ''';"' + #13#10 +
    '"' + PgBinDir + '\psql.exe" -h localhost -p ' + PgPort + ' -U postgres -d postgres -c "CREATE DATABASE ' + DbName + ' OWNER ' + DbUser + ';"' + #13#10 +
    'echo host all all samenet scram-sha-256 >> "' + PgDataDir + '\pg_hba.conf"' + #13#10 +
    'net stop ' + ServiceName + #13#10 +
    'net start ' + ServiceName + #13#10 +
    'netsh advfirewall firewall add rule name="ErpSerramenti PostgreSQL" dir=in action=allow protocol=TCP localport=' + PgPort + ' profile=private,domain' + #13#10;

  if not SaveStringToFile(CmdFile, CmdContent, False) then
  begin
    MsgBox('Impossibile creare lo script di configurazione del database.', mbError, MB_OK);
    Exit;
  end;

  ResultCode := 0;
  Exec(
    ExpandConstant('{cmd}'),
    '/C "' + CmdFile + '"',
    '',
    SW_HIDE,
    ewWaitUntilTerminated,
    ResultCode
  );

  // Cancella lo script perché contiene la password
  DeleteFile(CmdFile);

  // ------------------------------------------------------------------
  // 3. Scrittura del file di configurazione del programma
  // ------------------------------------------------------------------
  ConfigDir  := ExpandConstant('{userappdata}\ErpSerramenti');
  ConfigFile := ConfigDir + '\database.json';

  ForceDirectories(ConfigDir);

  ConfigContent :=
    '{' + #13#10 +
    '  "Provider": "PostgreSql",' + #13#10 +
    '  "ConnectionString": "Host=localhost;Port=' + PgPort + ';Database=' + DbName + ';Username=' + DbUser + ';Password=' + UserPassword + ';Timeout=5"' + #13#10 +
    '}';

  SaveStringToFile(ConfigFile, ConfigContent, False);

  // ------------------------------------------------------------------
  // 4. File di riepilogo sul desktop dell'utente
  // ------------------------------------------------------------------
  ComputerName := GetComputerNameString;

  DesktopFile := ExpandConstant('{userdesktop}\ErpSerramenti - dati del server.txt');

  DesktopContent :=
    'DATI DEL SERVER ErpSerramenti' + #13#10 +
    '================================' + #13#10 +
    '' + #13#10 +
    'Sulle altre postazioni installa ErpSerramenti come "Postazione" ' +
    'e al primo avvio scegli "In rete", poi scrivi questi dati:' + #13#10 +
    '' + #13#10 +
    'Indirizzo del server: ' + ComputerName + #13#10 +
    'Porta: ' + PgPort + #13#10 +
    'Nome del database: ' + DbName + #13#10 +
    'Utente: ' + DbUser + #13#10 +
    'Password: ' + UserPassword + #13#10 +
    '' + #13#10 +
    '--------------------------------' + #13#10 +
    'Password dell''amministratore del database (conservala):' + #13#10 +
    SuperPassword + #13#10;

  SaveStringToFile(DesktopFile, DesktopContent, False);

  MsgBox(
    'Ho messo un file "ErpSerramenti - dati del server.txt" sul tuo desktop.' + #13#10 +
    'Contiene tutti i dati per collegare le altre postazioni al server.',
    mbInformation, MB_OK
  );
end;
