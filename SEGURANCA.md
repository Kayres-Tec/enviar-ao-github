# Notas de segurança

## Baixe apenas da página oficial
Use a pasta download deste projeto: https://github.com/Kayres-Tec/enviar-ao-github/tree/main/download

## Aviso do Windows
O instalador não tem assinatura digital (certificado pago). Por isso o Windows pode exibir "O Windows protegeu o computador". Antes de continuar, confira a soma SHA-256 do arquivo. No PowerShell, na pasta do download:

Get-FileHash .\Instalar-EnviarGitHub.exe -Algorithm SHA256

O resultado deve ser igual ao do arquivo SHA256SUMS.txt da mesma versão (maiúsculas e minúsculas não importam). Se for igual, clique em "Mais informações" e em "Executar assim mesmo". Se for diferente, apague o arquivo.

## Permissões
A instalação é feita apenas para o seu usuário e não pede senha de administrador.

## Cuidado com senhas
O app avisa quando o NOME de um arquivo sugere senhas ou chaves. Ele não examina o conteúdo, então revise o que vai enviar. Se publicar uma senha por engano, troque-a imediatamente.

## Código aberto
Todo o código está no repositório e pode ser compilado com o script compilar.ps1.

## Relatar um problema
Abra um item em "Issues" no repositório do projeto. Não inclua senhas nem dados pessoais.
