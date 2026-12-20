# KursProSetup.exe dosyasini uretir: once uygulamayi .NET dahil yayinlar, sonra Inno Setup ile paketler.
$ErrorActionPreference = 'Stop'
$yayin = Join-Path $PSScriptRoot 'yayin'

$iscc = @("$env:LOCALAPPDATA\Programs", $env:ProgramFiles, ${env:ProgramFiles(x86)}) |
    ForEach-Object { Get-ChildItem "$_\Inno Setup *\ISCC.exe" -ErrorAction SilentlyContinue } |
    Select-Object -First 1
if (-not $iscc) { throw 'Inno Setup bulunamadı. https://jrsoftware.org/isdl.php adresinden kurun.' }

if (Test-Path $yayin) { Remove-Item $yayin -Recurse -Force }
dotnet publish "$PSScriptRoot\..\NTP_FINAL_PROJE\NTP_FINAL_PROJE.csproj" -c Release -r win-x64 --self-contained true -o $yayin
if ($LASTEXITCODE -ne 0) { throw 'Yayınlama başarısız oldu.' }
if (Test-Path "$yayin\appsettings.json") { throw 'appsettings.json pakete girmemeli (parola içerir).' }

& $iscc.FullName /Qp "$PSScriptRoot\KursPro.iss"
if ($LASTEXITCODE -ne 0) { throw 'Kurulum dosyası derlenemedi.' }
Write-Host "Hazır: $PSScriptRoot\cikti\KursProSetup.exe"
