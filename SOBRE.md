# Enviar ao GitHub — Kayres-Tec & D 2026

**Versão 1.0.0** para Windows 10 e 11. Gratuito e de código aberto (licença MIT).

## Origem e autoria
Desenvolvido por Kayres Tecnologia & Desenvolvimento (Kayres-Tec & D) em 2026, com auxílio de inteligência artificial (Claude Code) na programação.

## Propósito
Permitir que qualquer pessoa envie arquivos a um repositório do GitHub sem digitar comandos.

## O que o app faz
1. Você informa o endereço de um repositório que já existe.
2. Arrasta arquivos ou pastas para a janela.
3. Clica em "Enviar para o GitHub", confere o resumo (novos e substituídos) e confirma.

Por trás, o app usa o Git instalado no computador para baixar uma cópia do repositório, copiar os seus arquivos, criar um registro (commit) e enviá-lo (push) ao ramo principal.

- Arquivo com o mesmo nome é substituído; a versão anterior continua no histórico.
- O app não apaga arquivos do repositório.
- Uma barra mostra o andamento, e o botão "Histórico" lista o que você já enviou.
- Pastas .git e node_modules são ignoradas.
- Limite de 100 MB por arquivo.

## Requisitos
- Windows 10 ou 11
- Git para Windows: https://git-scm.com/download/win
- Conta no GitHub com permissão de escrita no repositório

Este é um projeto independente. Não é um produto do GitHub, Inc., nem é afiliado ou endossado por ela.
