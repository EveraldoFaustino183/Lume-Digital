# Estado de implementação

Atualizado em 3 de dezembro de 2026. Este arquivo diferencia o que existe no código das integrações ainda necessárias.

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

## Ainda necessário para um MVP nativo

- Compilar e verificar o núcleo com o SDK .NET 10.
- Definir persistência local versionada e recuperação do titular.
- Projetar e validar a integração DNS do Windows, reversível, com comportamento claro em falhas.
- Criar o serviço Windows e canal local restrito com a interface Electron.
- Avaliar integração equivalente em Kotlin/Android respeitando a permissão do usuário e conflitos com VPN.
- Testar falsos positivos, reinício, falhas de rede, recuperação, instalação, atualização e remoção.
- Validar acessibilidade e privacidade com a comunidade e a instituição parceira.

## Decisões abertas

A lista de categorias e sua origem, atrasos do Protection Lock, assinatura de atualizações, distribuição, licença e versão mínima de Android/Windows seguem pendentes. O contato de segurança permanece opcional e ainda não está implementado.
