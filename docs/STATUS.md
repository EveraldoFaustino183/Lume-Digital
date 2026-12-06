# Estado de implementação

Atualizado em 5 de dezembro de 2026. Este arquivo diferencia o que existe no código das integrações ainda necessárias.

## Demonstração web

- Interface responsiva com visão geral, regras, Protection Lock e privacidade.
- Regras de demonstração para permitir ou bloquear domínios, salvas no armazenamento local do navegador.
- Simulador de decisão por domínio e subdomínio; o domínio consultado não é armazenado.
- Níveis de Protection Lock, pedido de pausa, contagem acelerada, cancelamento e confirmação simulados.
- Opção para apagar as preferências locais.
- A demonstração não recebe tráfego DNS nem bloqueia sites ou configurações do dispositivo.

## Núcleo C#

- Avaliação de regras por domínio com normalização IDN, validação de hostname, precedência da regra mais específica e bloqueio em conflito na mesma especificidade.
- Codec DNS experimental para ler consultas de uma pergunta e montar respostas NXDOMAIN/SERVFAIL/FORMERR; exercitado por smoke tests em casos selecionados, sem fuzzing ou cobertura completa do protocolo.
- Coordenador em memória para ativar o Protection Lock, solicitar uma pausa, cancelar e confirmar após o atraso configurado.
- A lógica ainda não é persistente, não autentica quem solicita a mudança e não está conectada à UI ou ao sistema operacional.

## Interface Windows (Electron)

- `windows/Lume.Desktop/` contém a primeira casca desktop em Electron, com navegação, regras locais, simulador e preferências do Protection Lock.
- A interface salva as configurações no perfil local do app, expõe somente operações IPC específicas e mantém o renderer sem acesso a Node.js.
- A interface ainda não está conectada ao núcleo C# ou a um serviço Windows; as regras não bloqueiam tráfego.
- `npm start` permaneceu ativo por oito segundos após uma permissão temporária e localizada para o AppContainer, removida após o teste. O conteúdo da janela ainda não foi confirmado visualmente.

## Proxy DNS local (prova de conceito)

- `windows/Lume.Protection.Dns/` contém um processo de console que escuta somente em loopback, aplica regras do JSON de exemplo e encaminha consultas permitidas ao DNS configurado na rede (ou ao upstream passado por argumento).
- O projeto foi compilado com SDK .NET 10.0.404, alvo `net10.0`, sem avisos/erros.
- Testes de runtime direcionados a loopback confirmaram NXDOMAIN para regra bloqueada em UDP e TCP e FORMERR para consulta malformada. Não houve consulta enviada ao upstream nesse teste.
- Não é Windows Service e não muda as interfaces DNS do computador. Portanto ainda não bloqueia automaticamente a navegação do sistema.
- O ambiente de desenvolvimento tem SDK .NET 10.0.404/runtime 10.0.15 e SDK .NET 11.0.100.
- Android Studio, SDK Platform 37.2, Build Tools 37.0.0 e ADB 37.0.3 estão instalados; como não há app Kotlin, ainda não existe build Android verificável.

## Ainda necessário para um MVP nativo

- Expandir a suíte persistente para mais casos de DNS, falhas e persistência quando esses componentes forem implementados.
- Definir persistência local versionada e recuperação do titular.
- Integrar o proxy ao serviço e ao DNS do Windows de forma reversível; os testes atuais usam somente loopback e upstream falso local.
- Transformar o proxy em serviço Windows e integrar Electron por IPC local restrito.
- Implementar ativação/configuração DNS por interface com snapshot, restauração reversível e tratamento de mudanças de rede; ainda não redirecionar o DNS do sistema.
- Conectar a interface Electron ao núcleo C# por um canal local restrito.
- Criar o serviço Windows e validar a integração de forma reversível.
- Implementar o app Kotlin com `VpnService`, respeitando consentimento, ciclo de vida e conflitos com VPN.
- Testar falsos positivos, reinício, falhas de rede, recuperação, instalação, atualização e remoção.
- Validar acessibilidade e privacidade com a comunidade e a instituição parceira.
- Criar o app nativo Android; ainda não há implementação Android neste repositório.
- Preparar empacotamento, assinatura, atualização e instruções de instalação/remoção para as duas plataformas.

Há um runner de smoke tests persistente em `tests/Lume.Protection.SmokeTests/`, sem dependências externas. Os quatro grupos passaram nesta revisão: regras, Protection Lock, codec DNS e integração UDP/TCP com upstream falso local. Validações sintáticas dos arquivos JavaScript e dependências Electron também passaram. `npm start` permaneceu ativo por oito segundos após uma permissão temporária e localizada para o AppContainer, removida em seguida; o conteúdo da janela não foi inspecionado visualmente. Não há testes do serviço/DNS do Windows ou de Android; as verificações atuais não comprovam bloqueio integrado do sistema nem prontidão para usuários.

## Decisões abertas

As escolhas de arquitetura (DNS local no Windows, `VpnService` no Android e espera para reduções de proteção) foram registradas; o proxy de loopback está parcialmente implementado, mas ainda não há integração de sistema. Gestão do DNS por interface/rede, lista de categorias e origem, comportamento em falhas, duração/persistência do Protection Lock, assinatura de atualizações, distribuição, licença e versão mínima de Android/Windows seguem pendentes. O contato de segurança permanece opcional e ainda não está implementado.
