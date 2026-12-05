# Lume Desktop para Windows

Primeira interface desktop em Electron. O app guarda regras de domínio e a preferência do Protection Lock localmente no perfil do usuário.

## Executar em desenvolvimento

Requer Node.js e npm. Na pasta `windows/Lume.Desktop`:

```powershell
npm install
npm start
```

## O que funciona nesta etapa

- Interface Electron com navegação por visão geral, regras, Protection Lock e privacidade.
- Regras de permitir/bloquear domínios salvas localmente em `settings.json` na pasta de dados do Electron.
- Simulador local com precedência da regra mais específica; bloqueio prevalece em conflito.
- Preferência de nível do Protection Lock salva localmente.
- IPC restrito, `contextIsolation`, renderer sem Node.js e política de conteúdo local.

## Limites atuais

O serviço C# ainda não está conectado. As regras não bloqueiam solicitações de rede nem alteram o DNS do Windows. O Protection Lock é apenas uma preferência, sem espera ou proteção contra mudanças no sistema. Não há contato de segurança configurado. O app não armazena histórico de navegação nem envia dados a servidores.

Não instale o app como serviço e não altere configurações de rede nesta etapa.
