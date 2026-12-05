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
- Coordenador em memória para ativar o Protection Lock, solicitar uma pausa, cancelar e confirmar após o atraso configurado.
- A lógica ainda não é persistente, não autentica quem solicita a mudança e não está conectada à UI ou ao sistema operacional.

## Interface Windows (Electron)

- `windows/Lume.Desktop/` contém a primeira casca desktop em Electron, com navegação, regras locais, simulador e preferências do Protection Lock.
- A interface salva as configurações no perfil local do app, expõe somente operações IPC específicas e mantém o renderer sem acesso a Node.js.
- A interface ainda não está conectada ao núcleo C# ou a um serviço Windows; as regras não bloqueiam tráfego.
- O processo Electron foi iniciado e a janela do app foi identificada. O conteúdo renderizado ainda não foi confirmado visualmente.

## Ainda necessário para um MVP nativo

- Repetir o build do núcleo em um fluxo reprodutível e criar testes automatizados; o usuário relatou um build bem-sucedido do projeto `net10.0` usando o SDK .NET 11.0.100.
- Definir persistência local versionada e recuperação do titular.
- Projetar e validar a integração DNS do Windows, reversível, com comportamento claro em falhas.
- Conectar a interface Electron ao núcleo C# por um canal local restrito.
- Criar o serviço Windows e validar a integração de forma reversível.
- Avaliar integração equivalente em Kotlin/Android respeitando a permissão do usuário e conflitos com VPN.
- Testar falsos positivos, reinício, falhas de rede, recuperação, instalação, atualização e remoção.
- Validar acessibilidade e privacidade com a comunidade e a instituição parceira.
- Criar o app nativo Android; ainda não há implementação Android neste repositório.
- Preparar empacotamento, assinatura, atualização e instruções de instalação/remoção para as duas plataformas.

Nenhum teste automatizado foi executado nesta revisão. A execução da interface Electron não comprova bloqueio real nem prontidão para usuários.

## Decisões abertas

A lista de categorias e sua origem, atrasos do Protection Lock, assinatura de atualizações, distribuição, licença e versão mínima de Android/Windows seguem pendentes. O contato de segurança permanece opcional e ainda não está implementado.
