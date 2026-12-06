# Relatório da situação do aplicativo Lume Digital

- **Data da revisão:** 5 de dezembro de 2026
- **Estado geral:** em desenvolvimento — **NO-GO para distribuição da primeira release**
- **Alvo acordado para a primeira release:** MVP para Windows e Android
- **Nome do produto:** Lume Digital é provisório

## Resumo executivo

O projeto já tem uma demonstração web, uma interface desktop inicial, um núcleo C# com regras de domínio e Protection Lock em memória, e uma prova de conceito de proxy DNS local para Windows. Esses componentes ainda não formam um aplicativo que bloqueie o tráfego do dispositivo. O Protection Lock também não está aplicado às mudanças reais de configuração.

Não há projeto Android Kotlin no repositório. Portanto, a primeira release para usuários depende de implementação e validação substanciais nas duas plataformas. A preparação das ferramentas de desenvolvimento foi concluída, mas a existência do SDK não comprova que o aplicativo esteja funcional.

Este relatório descreve o estado do código e as decisões registradas. O build do proxy e uma suíte persistente de smoke tests foram executados nesta revisão; não foi ensaiado bloqueio integrado ao DNS do sistema.

## Estado por componente

| Componente | O que existe | Limite atual |
|---|---|---|
| `web-prototype/` | Demonstração responsiva com regras locais e simulações | Não recebe consultas DNS nem bloqueia sites ou configurações do aparelho |
| `windows/Lume.Desktop/` | Interface Electron, preferências e regras locais, simulador e IPC interno restrito | Não se comunica com o núcleo C# ou um serviço Windows; as regras não filtram o tráfego |
| `windows/Lume.Protection.Core/` | Avaliação de regras de domínio, codec DNS experimental e fluxo do Protection Lock em memória | Sem persistência, serviço, IPC ou integração com o sistema; o codec só foi exercitado nos casos limitados descritos neste relatório |
| `windows/Lume.Protection.Dns/` | Proxy DNS de console que escuta em loopback, aplica regras de exemplo e encaminha consultas permitidas | Smoke tests cobrem bloqueio e encaminhamento UDP/TCP com upstream falso local e consultas malformadas; não configura o DNS do Windows nem funciona como serviço |
| Android | Nenhum app ou projeto Kotlin encontrado | Sem filtragem, interface, consentimento de VPN, persistência ou recuperação |
| Testes e distribuição | Runner de smoke tests para núcleo/proxy; sem pacote final | Sem evidência de instalação, atualização, recuperação, assinatura ou remoção nas plataformas-alvo |

### Ferramentas de desenvolvimento

Na estação de desenvolvimento foram instalados/verificados:

- .NET SDK 10.0.404 e runtime 10.0.15, além do SDK 11 já existente.
- Android Studio 2026.2.2.11, Android SDK Platform 37.2, Build Tools 37.0.0 e Platform Tools/ADB 37.0.3.
- `ANDROID_HOME` configurado no perfil do usuário e `platform-tools` incluído no `PATH` para novos terminais.
- Node.js 26.13.1, npm 11.20.0 e Electron 45.6.1 já disponíveis no projeto.

Essas ferramentas permitem iniciar a implementação. Ainda não há app Android para compilar e a instalação do SDK não demonstra a integração de bloqueio.

### Verificações executadas nesta revisão

- `dotnet build` do projeto DNS e do núcleo referenciado: êxito, 0 avisos e 0 erros.
- `dotnet run --project .\tests\Lume.Protection.SmokeTests\Lume.Protection.SmokeTests.csproj`: quatro grupos passaram, cobrindo regras, Protection Lock, codec e integração UDP/TCP. O upstream de teste é falso e local.
- Proxy DNS em runtime, apenas em loopback: bloqueio respondeu NXDOMAIN por UDP e TCP, consulta malformada respondeu FORMERR e consultas permitidas foram encaminhadas a um upstream falso local. Nenhuma consulta foi enviada a um resolvedor externo e o DNS do Windows não foi alterado.
- `node --check` nos scripts JavaScript do desktop e protótipo e `npm list --depth=0`: passaram.
- `npm start` permaneceu ativo por oito segundos com o Electron iniciado. Foi necessária uma concessão temporária de leitura/execução somente em `node_modules/electron/dist` para o AppContainer; a permissão foi removida após o teste. A interface não foi inspecionada visualmente.

Não há teste de Android, integração com serviço/DNS do Windows ou pacote instalável porque essas partes ainda não estão implementadas. O encaminhamento em si foi exercitado apenas contra o upstream falso local.

## Principais pendências para a primeira release

### 1. Windows: completar o caminho de bloqueio

- Executar e validar o proxy DNS com consultas direcionadas explicitamente a `127.0.0.1:53`.
- Criar o serviço C#/.NET para manter o filtro ativo sem depender da janela Electron.
- Conectar Electron e serviço por IPC local restrito, com operações específicas e estado real do filtro.
- Implementar configuração DNS reversível, incluindo cópia da configuração anterior, mudanças por interface e restauração após falha ou remoção.
- Persistir regras com validação e recuperação segura.
- Fazer o Protection Lock aplicar a espera às mudanças que reduzam a proteção e permitir cancelamento, recuperação e remoção pelo titular do dispositivo.

### 2. Android: criar e validar o app nativo

- Criar o projeto Kotlin e um serviço local com `VpnService`, usando o consentimento fornecido pelo Android.
- Implementar filtragem e persistência locais, além de mostrar quando a proteção está ativa, degradada ou foi revogada.
- Tratar ciclo de vida do serviço, reinício, troca de rede, encerramento pelo sistema e conflito com outra VPN.
- Implementar o Protection Lock dentro dos limites do Android; não prometer impedir revogação, desinstalação ou ação do administrador/root.

### 3. Fechar decisões de política e privacidade

- Definir domínios/categorias iniciais, fonte e licença das listas, frequência de atualização e revisão de falsos positivos.
- Definir o resolvedor DNS e o que acontece se o upstream ou o filtro falhar; explicar que consultas permitidas podem ser encaminhadas ao resolvedor escolhido.
- Definir duração, persistência, cancelamento e recuperação do Protection Lock.
- Especificar versões mínimas de Windows/Android, dispositivos de validação, canal de distribuição, assinatura, atualização e suporte.

O MVP deve continuar sem contas, nuvem, telemetria ou histórico de URLs/consultas DNS. O contato de segurança permanece opcional, sem acesso ao histórico. Não inspecionar HTTPS nem instalar certificado raiz.

### 4. Testar, documentar e empacotar

- Criar testes para normalização e precedência de regras, entradas inválidas, persistência e transições do Protection Lock.
- Testar bloqueio e liberação, falha do DNS, perda de permissão, reinício, falsos positivos e recuperação em cada plataforma.
- Verificar que logs e armazenamento não guardam histórico de navegação e que o estado mostrado corresponde à cobertura real.
- Revisar acessibilidade e compreensão das telas com usuários e com a instituição parceira.
- Preparar instalador Windows e pacote Android conforme a distribuição escolhida, incluindo instalação, atualização, reversão e desinstalação limpa.
- Revisar dependências, licenças, mensagens de limitação e instruções de suporte antes da publicação.

## Ordem recomendada de trabalho

1. Registrar as decisões de política, falhas e recuperação que ainda estão em aberto.
2. Concluir uma prova vertical Windows: proxy validado → serviço → configuração DNS reversível → Electron mostrando estado → Protection Lock e recuperação.
3. Implementar a prova vertical Android com consentimento de `VpnService`, filtragem, estado e recuperação.
4. Executar a matriz de testes nas duas plataformas, corrigir falhas e registrar evidências.
5. Empacotar e revisar instalação, atualização, privacidade, acessibilidade e remoção antes de decidir o go/no-go.

## Limites e recursos fora do MVP

Filtragem DNS cobre nomes de domínio, não caminhos nem conteúdo de páginas HTTPS. VPNs, proxies, DNS privado/cifrado, DNS próprio do navegador e acesso direto por IP podem reduzir a cobertura. Nenhum filtro deve ser apresentado como impossível de contornar.

Controle parental completo, monitoramento de terceiros, contas, sincronização, rede social e mensagens motivacionais ficam para fases futuras. Não implementar ocultação, persistência clandestina ou bloqueio da recuperação pelo titular/admin do dispositivo.

## Critério de release

A release permanece **NO-GO** até que Windows e Android tenham bloqueio real integrado, Protection Lock e recuperação demonstrados, instalação e remoção verificadas, privacidade e limitações explicadas, e as decisões de distribuição e suporte fechadas. Um build bem-sucedido ou uma interface funcional, por si só, não satisfaz esses critérios.

## Observação documental

Os registros de status e prontidão foram atualizados com as ferramentas instaladas e verificações executadas. Os bloqueios de integração e validação descritos neste relatório continuam válidos.
