; KursPro kurulum sihirbazi (Inno Setup 7). Derlemek icin: kurulum\derle.ps1

#define Ad "KursPro"
#define Surum "1.0.0"
#define Exe "NTP_FINAL_PROJE.exe"

[Setup]
AppId={{6E0B0C0D-7C1B-4B53-9D0E-3A5C8B1F4E27}
AppName={#Ad}
AppVersion={#Surum}
AppVerName={#Ad} {#Surum}
DefaultDirName={autopf}\{#Ad}
DefaultGroupName={#Ad}
DisableProgramGroupPage=yes
DisableWelcomePage=no
DisableDirPage=no
; Yonetici izni istemez, yalnizca gecerli kullaniciya kurulur.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir=cikti
OutputBaseFilename=KursProSetup
SetupIconFile=..\NTP_FINAL_PROJE\Resources\kurspro.ico
UninstallDisplayIcon={app}\{#Exe}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "tr"; MessagesFile: "compiler:Languages\Turkish.isl"

[Tasks]
Name: "masaustu"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "yayin\*"; DestDir: "{app}"; Excludes: "appsettings.json,*.pdb"; Flags: ignoreversion recursesubdirs

[Icons]
Name: "{group}\{#Ad}"; Filename: "{app}\{#Exe}"
Name: "{group}\{cm:UninstallProgram,{#Ad}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#Ad}"; Filename: "{app}\{#Exe}"; Tasks: masaustu

[Run]
Filename: "{app}\{#Exe}"; Description: "{cm:LaunchProgram,{#Ad}}"; Flags: nowait postinstall skipifsilent

[UninstallDelete]
Type: files; Name: "{app}\appsettings.json"

[Code]
var
  VtSayfa, AiSayfa: TInputQueryWizardPage;

function AyarDosyasi: String;
begin
  Result := ExpandConstant('{app}\appsettings.json');
end;

procedure InitializeWizard;
begin
  VtSayfa := CreateInputQueryPage(wpSelectTasks,
    'Veritabanı Bağlantısı', 'PostgreSQL bağlantı bilgilerini girin',
    'Bu bilgisayarda PostgreSQL kurulu olmalıdır. Veritabanı ve örnek kayıtlar ilk açılışta otomatik oluşturulur.');
  VtSayfa.Add('Sunucu:', False);
  VtSayfa.Add('Port:', False);
  VtSayfa.Add('Kullanıcı adı:', False);
  VtSayfa.Add('Parola (PostgreSQL kurulurken belirlenen):', True);
  { Sessiz kurulumda degerler komut satirindan verilebilir. }
  VtSayfa.Values[0] := ExpandConstant('{param:VTSUNUCU|localhost}');
  VtSayfa.Values[1] := ExpandConstant('{param:VTPORT|5432}');
  VtSayfa.Values[2] := ExpandConstant('{param:VTKULLANICI|postgres}');
  VtSayfa.Values[3] := ExpandConstant('{param:VTPAROLA|}');

  AiSayfa := CreateInputQueryPage(VtSayfa.ID,
    'Yapay Zeka Asistanı (isteğe bağlı)', 'OpenRouter API anahtarını girin',
    'AI Asistan sayfası için openrouter.ai/keys adresinden ücretsiz anahtar alabilirsiniz. ' +
    'Boş bırakırsanız uygulamanın diğer bölümleri sorunsuz çalışır.');
  AiSayfa.Add('API anahtarı:', True);
end;

function NextButtonClick(CurPageID: Integer): Boolean;
begin
  Result := True;
  if CurPageID <> VtSayfa.ID then Exit;

  if (Trim(VtSayfa.Values[0]) = '') or (Trim(VtSayfa.Values[2]) = '') then
  begin
    SuppressibleMsgBox('Sunucu ve kullanıcı adı boş bırakılamaz.', mbError, MB_OK, IDOK);
    Result := False;
  end
  else if (StrToIntDef(VtSayfa.Values[1], 0) < 1) or (StrToIntDef(VtSayfa.Values[1], 0) > 65535) then
  begin
    SuppressibleMsgBox('Port 1 ile 65535 arasında bir sayı olmalıdır (varsayılan: 5432).', mbError, MB_OK, IDOK);
    Result := False;
  end
  else if VtSayfa.Values[3] = '' then
  begin
    if FileExists(AyarDosyasi) then
      Result := SuppressibleMsgBox('Parola girilmedi. Önceki kurulumun bağlantı ayarları aynen korunsun mu?',
        mbConfirmation, MB_YESNO, IDYES) = IDYES
    else
    begin
      SuppressibleMsgBox('PostgreSQL parolasını girin.', mbError, MB_OK, IDOK);
      Result := False;
    end;
  end;
end;

{ Baglanti dizesi degeri: tek tirnak icine alinir, icteki tirnaklar ciftlenir. }
function VtDeger(S: String): String;
begin
  StringChangeEx(S, '''', '''''', True);
  Result := '''' + S + '''';
end;

function Json(S: String): String;
begin
  StringChangeEx(S, '\', '\\', True);
  StringChangeEx(S, '"', '\"', True);
  Result := '"' + S + '"';
end;

procedure CurStepChanged(CurStep: TSetupStep);
var
  Satirlar: TArrayOfString;
begin
  if CurStep <> ssPostInstall then Exit;
  { Parola bos ise onceki ayarlar korunur. }
  if (VtSayfa.Values[3] = '') and FileExists(AyarDosyasi) then Exit;

  SetArrayLength(Satirlar, 8);
  Satirlar[0] := '{';
  Satirlar[1] := '  "ConnectionStrings": {';
  Satirlar[2] := '    "PostgreSQL": ' + Json('Host=' + VtDeger(Trim(VtSayfa.Values[0])) +
    ';Port=' + Trim(VtSayfa.Values[1]) + ';Database=kurs_yonetim;Username=' +
    VtDeger(Trim(VtSayfa.Values[2])) + ';Password=' + VtDeger(VtSayfa.Values[3]));
  Satirlar[3] := '  },';
  Satirlar[4] := '  "OpenRouter": {';
  Satirlar[5] := '    "ApiKey": ' + Json(Trim(AiSayfa.Values[0]));
  Satirlar[6] := '  }';
  Satirlar[7] := '}';
  if not SaveStringsToUTF8FileWithoutBOM(AyarDosyasi, Satirlar, False) then
    SuppressibleMsgBox('Ayar dosyası yazılamadı: ' + AyarDosyasi, mbError, MB_OK, IDOK);
end;
