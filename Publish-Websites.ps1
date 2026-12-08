param([Parameter(Mandatory=$true)][string]$PackageUrl,[Parameter(Mandatory=$true)][int]$Version,[string]$BrowserVersion='7.0',[string]$BrowserUrl='')
$ErrorActionPreference='Stop'
Set-Location $PSScriptRoot
# Requires PowerShell 7 and .NET cryptography APIs.
$rsa=[System.Security.Cryptography.RSA]::Create(3072)
$key=Join-Path $env:USERPROFILE 'baseline-update-private.pem'
if(Test-Path $key){$rsa.ImportFromPem([IO.File]::ReadAllText($key))}else{[IO.File]::WriteAllText($key,$rsa.ExportPkcs8PrivateKeyPem())}
[IO.File]::WriteAllText((Join-Path $PWD 'public-key.pem'),$rsa.ExportSubjectPublicKeyInfoPem())
New-Item -ItemType Directory -Force Release | Out-Null
Compress-Archive -Path Websites\* -DestinationPath Release\websites.zip -Force
$manifest=@{Version=$Version;Url=$PackageUrl;Sha256=(Get-FileHash Release\websites.zip -Algorithm SHA256).Hash;BrowserVersion=$BrowserVersion;BrowserUrl=$BrowserUrl}|ConvertTo-Json
$path=Join-Path $PWD 'Release\updates.json'
[IO.File]::WriteAllText($path,$manifest)
$sig=$rsa.SignData([IO.File]::ReadAllBytes($path),[Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pkcs1)
[IO.File]::WriteAllText("$path.sig",[Convert]::ToBase64String($sig))
