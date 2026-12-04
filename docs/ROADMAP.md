# Roadmap proposto

Sem datas definidas. Cada fase deve terminar com evidência revisável e decisão explícita.

## 0. Descoberta e limites

Definir público piloto, acessibilidade, consentimento e riscos de coerção; priorizar requisitos; documentar modelo de ameaça, privacidade e recuperação. Resultado: escopo aprovado e TBDs visíveis.

## 1. Provas de conceito

- Windows: filtragem reversível, serviço .NET, IPC restrito, instalação/remoção, DNS e VPN.
- Android: Kotlin/`VpnService` ou alternativa, consentimento, VPN existente, reinício, bateria e revogação.
- Testar listas/falsos positivos sem histórico de navegação.

Resultado: decisões técnicas registradas com medições; descartar opções sem transparência e recuperação.

## 2. Núcleo e UX do MVP

Implementar política local versionada, onboarding, estado, bloqueio por domínio/categoria, revisão de bloqueio e Protection Lock com espera/recuperação. Construir integração específica para cada sistema. Sem sincronização entre dispositivos.

## 3. Piloto e polimento

Revisar segurança, privacidade, acessibilidade, falhas e remoção limpa. Fazer piloto voluntário com coleta mínima de feedback não identificável. Corrigir problemas críticos, publicar instruções e decidir distribuição/licença. Declarar MVP pronto somente após os critérios em `REQUIREMENTS.md`.

## Depois do MVP — reavaliar

Sincronização, contas, relatórios, administração comunitária, listas colaborativas e contato de confiança expandido precisam de avaliação de privacidade, consentimento, segurança e manutenção antes da priorização.
