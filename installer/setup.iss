#define MyAppName "Financial Chat Room"
#define MyAppVersion "1.0.0"
#define MyAppPublisher "Financial Chat Room"
#define WebServiceName "FinancialChatRoomWeb"
#define BotServiceName "FinancialChatRoomBot"
#define WebExeName "FinancialChatRoom.Web.exe"
#define BotExeName "FinancialChatRoom.Bot.exe"

[Setup]
AppId={{3F8A2B1C-D4E5-4F60-9A7B-8C9D0E1F2345}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppVerName={#MyAppName} {#MyAppVersion}
DefaultDirName={commonpf64}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
OutputDir=dist
OutputBaseFilename=FinancialChatRoom-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
PrivilegesRequired=admin
WizardStyle=modern
MinVersion=10.0
ArchitecturesInstallIn64BitMode=x64compatible
ArchitecturesAllowed=x64compatible
UninstallDisplayName={#MyAppName}
UninstallDisplayIcon={app}\web\{#WebExeName}
CloseApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "publish\web\*"; DestDir: "{app}\web"; Flags: recursesubdirs createallsubdirs ignoreversion
Source: "publish\bot\*"; DestDir: "{app}\bot"; Flags: recursesubdirs createallsubdirs ignoreversion

[Icons]
Name: "{group}\Uninstall {#MyAppName}"; Filename: "{uninstallexe}"

[Code]

// ── Wizard page variables ─────────────────────────────────────────────────────
var
  DbPage: TInputQueryWizardPage;
  RabbitPage: TInputQueryWizardPage;
  WebPortPage: TInputQueryWizardPage;

// ── Helpers ───────────────────────────────────────────────────────────────────

function EscapeJson(const S: String): String;
var
  Escaped: String;
begin
  Escaped := S;
  StringChangeEx(Escaped, '\', '\\', True);
  StringChangeEx(Escaped, '"', '\"', True);
  Result := Escaped;
end;

procedure ExecSilent(const Exe, Params: String);
var
  Code: Integer;
begin
  Exec(Exe, Params, '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

procedure StopAndDeleteService(const Name: String);
begin
  ExecSilent('sc.exe', 'stop "' + Name + '"');
  Sleep(3000);
  ExecSilent('sc.exe', 'delete "' + Name + '"');
  Sleep(1000);
end;

// ── Wizard page creation ──────────────────────────────────────────────────────

procedure InitializeWizard;
begin
  DbPage := CreateInputQueryPage(wpSelectDir,
    'Database Configuration',
    'Configure the PostgreSQL connection',
    'Enter the connection string for your PostgreSQL database.' + #13#10 +
    'Example: Host=localhost;Database=financialchatroom;Username=postgres;Password=yourpassword');
  DbPage.Add('Connection String:', False);
  DbPage.Values[0] := 'Host=localhost;Database=financialchatroom;Username=postgres;Password=postgres';

  RabbitPage := CreateInputQueryPage(DbPage.ID,
    'RabbitMQ Configuration',
    'Configure the RabbitMQ message broker',
    'Enter the RabbitMQ connection details. RabbitMQ must already be installed and running.');
  RabbitPage.Add('Host:', False);
  RabbitPage.Add('Port:', False);
  RabbitPage.Add('Username:', False);
  RabbitPage.Add('Password:', True);
  RabbitPage.Values[0] := 'localhost';
  RabbitPage.Values[1] := '5672';
  RabbitPage.Values[2] := 'guest';
  RabbitPage.Values[3] := 'guest';

  WebPortPage := CreateInputQueryPage(RabbitPage.ID,
    'Web Application Port',
    'Configure the web application port',
    'Enter the port the web application will listen on. Make sure it is not in use by another process.');
  WebPortPage.Add('Port:', False);
  WebPortPage.Values[0] := '8080';
end;

// ── Input validation ──────────────────────────────────────────────────────────

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;

  if CurPageID = DbPage.ID then
  begin
    if Trim(DbPage.Values[0]) = '' then
    begin
      MsgBox('Please enter a PostgreSQL connection string.', mbError, MB_OK);
      Result := False;
    end;
  end
  else if CurPageID = RabbitPage.ID then
  begin
    if Trim(RabbitPage.Values[0]) = '' then
    begin
      MsgBox('Please enter the RabbitMQ host.', mbError, MB_OK);
      Result := False;
    end;
    if Trim(RabbitPage.Values[1]) = '' then
    begin
      MsgBox('Please enter the RabbitMQ port.', mbError, MB_OK);
      Result := False;
    end;
  end
  else if CurPageID = WebPortPage.ID then
  begin
    if Trim(WebPortPage.Values[0]) = '' then
    begin
      MsgBox('Please enter a port number.', mbError, MB_OK);
      Result := False;
    end;
  end;
end;

// ── Configuration file writers ────────────────────────────────────────────────

procedure WriteWebAppSettings;
var
  Json, Path: String;
begin
  Path := ExpandConstant('{app}\web\appsettings.Production.json');
  Json :=
    '{' + #13#10 +
    '  "Logging": {' + #13#10 +
    '    "LogLevel": {' + #13#10 +
    '      "Default": "Warning",' + #13#10 +
    '      "Microsoft.AspNetCore": "Warning"' + #13#10 +
    '    }' + #13#10 +
    '  },' + #13#10 +
    '  "UseLocalMode": false,' + #13#10 +
    '  "ConnectionStrings": {' + #13#10 +
    '    "DefaultConnection": "' + EscapeJson(DbPage.Values[0]) + '"' + #13#10 +
    '  },' + #13#10 +
    '  "RabbitMQ": {' + #13#10 +
    '    "Host": "' + EscapeJson(RabbitPage.Values[0]) + '",' + #13#10 +
    '    "Port": ' + RabbitPage.Values[1] + ',' + #13#10 +
    '    "Username": "' + EscapeJson(RabbitPage.Values[2]) + '",' + #13#10 +
    '    "Password": "' + EscapeJson(RabbitPage.Values[3]) + '"' + #13#10 +
    '  },' + #13#10 +
    '  "Urls": "http://+:' + WebPortPage.Values[0] + '"' + #13#10 +
    '}' + #13#10;
  SaveStringToFile(Path, Json, False);
end;

procedure WriteBotAppSettings;
var
  Json, Path: String;
begin
  Path := ExpandConstant('{app}\bot\appsettings.Production.json');
  Json :=
    '{' + #13#10 +
    '  "Logging": {' + #13#10 +
    '    "LogLevel": {' + #13#10 +
    '      "Default": "Warning",' + #13#10 +
    '      "Microsoft.Hosting.Lifetime": "Information"' + #13#10 +
    '    }' + #13#10 +
    '  },' + #13#10 +
    '  "RabbitMQ": {' + #13#10 +
    '    "Host": "' + EscapeJson(RabbitPage.Values[0]) + '",' + #13#10 +
    '    "Port": ' + RabbitPage.Values[1] + ',' + #13#10 +
    '    "Username": "' + EscapeJson(RabbitPage.Values[2]) + '",' + #13#10 +
    '    "Password": "' + EscapeJson(RabbitPage.Values[3]) + '"' + #13#10 +
    '  }' + #13#10 +
    '}' + #13#10;
  SaveStringToFile(Path, Json, False);
end;

// ── Service env var (DOTNET_ENVIRONMENT=Production via registry) ───────────────

procedure SetServiceEnvironment(const ServiceName: String);
begin
  ExecSilent('powershell.exe',
    '-NoProfile -Command "' +
    'Set-ItemProperty ' +
    '-Path ''HKLM:\SYSTEM\CurrentControlSet\Services\' + ServiceName + ''' ' +
    '-Name Environment ' +
    '-Value ([string[]]@(''DOTNET_ENVIRONMENT=Production''))"');
end;

// ── Service install/start ─────────────────────────────────────────────────────

procedure InstallWindowsService(const ServiceName, DisplayName, Description, ExePath: String);
begin
  ExecSilent('sc.exe',
    'create "' + ServiceName + '" ' +
    'binPath= "\"' + ExePath + '\"" ' +
    'DisplayName= "' + DisplayName + '" ' +
    'start= auto');
  ExecSilent('sc.exe',
    'description "' + ServiceName + '" "' + Description + '"');
  ExecSilent('sc.exe',
    'failure "' + ServiceName + '" ' +
    'reset= 86400 actions= restart/5000/restart/10000/restart/30000');
end;

// ── Setup steps ───────────────────────────────────────────────────────────────

procedure CurStepChanged(CurStep: TSetupStep);
var
  WebExe, BotExe: String;
begin
  if CurStep = ssInstall then
  begin
    // Stop and remove any previously installed services (upgrade scenario)
    StopAndDeleteService('{#WebServiceName}');
    StopAndDeleteService('{#BotServiceName}');
  end
  else if CurStep = ssPostInstall then
  begin
    WebExe := ExpandConstant('{app}\web\{#WebExeName}');
    BotExe := ExpandConstant('{app}\bot\{#BotExeName}');

    WriteWebAppSettings;
    WriteBotAppSettings;

    InstallWindowsService(
      '{#WebServiceName}',
      'Financial Chat Room Web',
      'Blazor Server web application and SignalR hub for the Financial Chat Room.',
      WebExe);

    InstallWindowsService(
      '{#BotServiceName}',
      'Financial Chat Room Bot',
      'Stock quote bot that processes /stock commands via RabbitMQ.',
      BotExe);

    SetServiceEnvironment('{#WebServiceName}');
    SetServiceEnvironment('{#BotServiceName}');

    ExecSilent('sc.exe', 'start "{#WebServiceName}"');
    ExecSilent('sc.exe', 'start "{#BotServiceName}"');
  end;
end;

// ── Uninstall steps ───────────────────────────────────────────────────────────

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    StopAndDeleteService('{#WebServiceName}');
    StopAndDeleteService('{#BotServiceName}');
  end;
end;
