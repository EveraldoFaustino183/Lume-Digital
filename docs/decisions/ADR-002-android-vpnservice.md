# ADR-002 — `VpnService` local no Android

- **Estado:** escolhida para prova de conceito; implementação pendente
- **Data:** 5 de dezembro de 2026
- **Decisão aceita por:** responsável pelo projeto

## Contexto

O MVP pretende oferecer filtragem por domínio no Android. O aplicativo não deve configurar silenciosamente DNS do sistema nem inspecionar conteúdo HTTPS. Uma VPN local exige consentimento e pode conflitar com a VPN de outro aplicativo.

## Decisão

Criar o aplicativo em Kotlin e usar `VpnService` local como mecanismo a validar para processar consultas DNS e aplicar a política no próprio dispositivo. A implementação só pode ser considerada escolhida em produção depois da prova de conceito demonstrar rotas, tráfego permitido, recuperação e compatibilidade nas versões Android declaradas.

## Consequências e salvaguardas

- Solicitar consentimento do sistema e indicar claramente quando a VPN está ativa.
- Respeitar que outra VPN ativa pode ser interrompida; não substituir ou desativar outra VPN sem decisão explícita do usuário.
- Detectar revogação/encerramento e apresentar estado de proteção degradada.
- Não depender de Always-on/lockdown para afirmar que o titular não pode interromper ou remover o app.
- Consultas permitidas podem precisar ser encaminhadas a um resolvedor; o upstream, a exposição de nomes consultados e a política de retenção devem ser informados.
- Não inspecionar HTTPS, coletar histórico DNS ou criar transmissão de telemetria.

## Ainda precisa ser definido e provado

- Rotas cobertas e como evitar quebrar tráfego não DNS.
- Como o serviço usa o upstream sem capturar seus próprios sockets em loop.
- Compatibilidade com Private DNS, Secure DNS de navegadores, VPNs concorrentes, IPv4/IPv6 e troca Wi-Fi/dados móveis.
- Versões mínimas, consumo de bateria, persistência da política e comportamento em encerramento forçado.
- Experimentos em dispositivos físicos e caminho de recuperação/remoção.
