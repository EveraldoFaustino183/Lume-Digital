# Lume Digital

Lume é um projeto de extensão comunitária que busca ajudar pessoas a reduzir a exposição a conteúdos adultos e desenvolver hábitos digitais mais saudáveis. A proposta é oferecer ferramentas voluntárias de bloqueio e proteção, respeitando a privacidade, a autonomia e o direito de recuperar o acesso às próprias configurações.

> “Lume Digital” é o nome de trabalho; o nome definitivo ainda precisa ser confirmado.

## Objetivos

- Apoiar o bem-estar digital no uso individual e em ações comunitárias.
- Oferecer bloqueio configurável de conteúdo e barreiras contra desativação impulsiva.
- Manter o contato de confiança ou a autorização externa como opção, não como requisito.
- Tratar privacidade, consentimento, acessibilidade e recuperação segura como prioridades.

## Plataformas planejadas

- **Windows:** interface em Electron e serviço de proteção separado em C#/.NET.
- **Android:** aplicativo nativo em Kotlin.

A arquitetura de filtragem ainda precisa ser validada em protótipos.

## Primeiro lançamento: MVP

O objetivo da primeira release é um MVP para usuários, nas plataformas Windows e Android, com configuração explicada, bloqueio efetivo por domínio ou categoria, indicação clara do estado da proteção e **Protection Lock** com período de espera e caminho de recuperação. Esses recursos ainda não estão implementados como proteção do tráfego ou do sistema.

Sincronização, contas, painel administrativo, relatórios a terceiros, análise de conteúdo HTTPS e classificação por IA ficam fora do escopo inicial.

## Privacidade e limites

O MVP deve processar dados localmente e não incluir telemetria ou histórico de URLs. O bloqueio por DNS cobre nomes de domínio, não caminhos ou conteúdo de páginas HTTPS. VPNs, proxies, DNS privado ou próprio do navegador e outras rotas podem reduzir a cobertura. Nenhum filtro é impossível de contornar.

Protection Lock deve criar uma pausa antes de mudanças impulsivas, sem impedir a recuperação ou remoção pelo titular do dispositivo.

## Decisões ainda em aberto

O nome definitivo, a distribuição e a licença ainda não foram escolhidos. Consulte os documentos em `docs/` para requisitos, arquitetura proposta e etapas de desenvolvimento.

## Preparação da release

O repositório ainda não está pronto para distribuição a usuários. Consulte [`docs/STATUS.md`](docs/STATUS.md), [`docs/ROADMAP.md`](docs/ROADMAP.md) e [`docs/RELEASE_READINESS.md`](docs/RELEASE_READINESS.md) para ver o estado atual, os impedimentos e os critérios de liberação. Nenhuma versão foi publicada ou marcada como release.
## Estado atual do desenvolvimento

- `web-prototype/` contém um protótipo local com regras fictícias persistidas no navegador, avaliação demonstrativa de domínios e fluxo visual do Protection Lock. Ele não bloqueia tráfego.
- `windows/Lume.Protection.Core/` contém avaliação local de regras DNS e um fluxo de Protection Lock em memória. Ainda não integra ao serviço do Windows nem modifica a rede.
- `windows/Lume.Desktop/` contém a primeira interface Electron para Windows, com configurações locais e simulador. Ainda não aplica bloqueios nem está conectada ao serviço C#.
- Consulte `docs/REQUIREMENTS.md`, `docs/ARCHITECTURE.md`, `docs/ROADMAP.md` e `AGENTS.md` antes de ampliar o escopo.
