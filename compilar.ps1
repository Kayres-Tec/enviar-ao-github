# Gera o app, o instalador e a soma de verificacao, com o compilador que ja vem no Windows.
$ErrorActionPreference = "Stop"
$r = $PSScriptRoot
$csc = "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe"
if (-not (Test-Path "$r\logo.ico")) { & "$r\gerar-logo.ps1" }
$comum = "/nologo", "/codepage:65001", "/target:winexe", "/win32icon:$r\logo.ico", "/win32manifest:$r\app.manifest", "/r:System.Windows.Forms.dll"

& $csc @comum /out:"$r\EnviarGitHub.exe" /r:System.Drawing.dll /resource:"$r\logo.png,logo.png" `
    /resource:"$r\SOBRE.md,SOBRE.md" /resource:"$r\PRIVACIDADE.md,PRIVACIDADE.md" `
    /resource:"$r\SEGURANCA.md,SEGURANCA.md" /resource:"$r\LICENSE,LICENSE" `
    "$r\App.cs" "$r\Envio.cs" "$r\Tema.cs" "$r\Sobre.cs" "$r\Historico.cs" "$r\AssemblyInfo.cs"
if ($LASTEXITCODE) { throw "Falha ao compilar o app." }

# Instalador, com o app embutido.
& $csc @comum /out:"$r\Instalar-EnviarGitHub.exe" /resource:"$r\EnviarGitHub.exe,app.exe" "$r\Instalador.cs" "$r\AssemblyInfo.cs"
if ($LASTEXITCODE) { throw "Falha ao compilar o instalador." }

$soma = (Get-FileHash "$r\Instalar-EnviarGitHub.exe" -Algorithm SHA256).Hash.ToLower()
"$soma  Instalar-EnviarGitHub.exe" | Set-Content "$r\SHA256SUMS.txt" -Encoding ascii
"OK  SHA-256: $soma"
