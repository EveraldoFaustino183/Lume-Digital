# Roadmap da primeira release

**Meta:** MVP utilizável por pessoas em Windows e Android, com bloqueio efetivo e Protection Lock implementados nas duas plataformas. **Prazo informado pelo responsável do projeto:** 11 de dezembro de 2026; é uma meta, não altera os critérios de go/no-go. O MVP não está pronto; todas as etapas abaixo são trabalho futuro até haver evidência revisável.

## 0. Fechar detalhes que afetam segurança e distribuição

- Arquiteturas selecionadas: proxy DNS local em C#/.NET no Windows; `VpnService` local em Kotlin no Android; espera para mudanças que enfraqueçam a proteção. Os ADRs registram limites e itens ainda não definidos.
- Definir resolvedor DNS, tratamento de consultas permitidas e comportamento em falha/degradação.
- Definir política e fonte inicial das categorias/domínios, atualização, tratamento de falsos positivos e reversão.
- Definir duração do Protection Lock, persistência, como cancelar, confirmar, recuperar e remover.
- Definir versões mínimas de Windows e Android, dispositivos para validação, distribuição e licença.
- Registrar modelo de ameaça e limites de proteção contra coerção e uso em dispositivos de terceiros.

**Saída:** detalhes pendentes registrados em requisitos/ADRs; mecanismos escolhidos são tratados como decisões de arquitetura, não como código já existente.

## 1. Prova técnica Windows

- Provar o proxy DNS local escolhido e medir filtragem de domínio; não inspecionar HTTPS nem instalar certificado raiz.
- Implementar o serviço C#/.NET, política local persistente e IPC restrito da UI Electron.
- Aplicar configurações de rede apenas por um fluxo explícito, reversível e documentado; apresentar falha/degradação quando a cobertura não existir.
- Validar VPNs, DNS cifrado, DNS do navegador, IP direto, reinício, falhas e desinstalação limpa.
- Implementar Protection Lock efetivo na alteração da política gerenciada, mantendo recuperação/remoção pelo titular e limites diante de administrador local.

**Saída:** instalação de teste e evidências de bloqueio, permissão, recuperação e restauração em uma máquina de teste.

## 2. Prova técnica Android

- Criar app nativo Kotlin e provar a integração `VpnService` escolhida.
- Solicitar consentimento do sistema de forma clara; respeitar VPN existente, revogação, encerramento pelo sistema e restrições de bateria.
- Implementar política e Protection Lock no escopo que o app pode realmente controlar, sem prometer impedir desinstalação ou ação do titular/admin.
- Testar perda de permissão, troca de rede, reinício, VPN concorrente, falha e recuperação.

**Saída:** build instalável de teste e evidências de bloqueio, consentimento, estado de cobertura e recuperação em dispositivos suportados.

## 3. Unificar experiência, privacidade e confiabilidade

- Garantir políticas consistentes e versionadas nas duas plataformas, sem sincronização em nuvem no MVP.
- Conferir que não há telemetria nem histórico de URLs/consultas DNS; exibir origem e data das listas.
- Cobrir falsos positivos, domínios permitidos, falha de lista, rollback, atualização, persistência e remoção.
- Revisar acessibilidade, linguagem acolhedora, onboarding, indicação do estado real e suporte de recuperação.

**Saída:** critérios de `REQUIREMENTS.md` verificados e resultados registrados por plataforma.

## 4. Empacotar, pilotar e decidir go/no-go

- Preparar instalador Windows e pacote Android compatível com a distribuição escolhida, assinatura quando necessária e instruções claras de atualização/remoção.
- Revisar dependências/licenças, privacidade, segurança e documentação de suporte.
- Fazer piloto voluntário com consentimento e feedback mínimo, sem coletar atividade de navegação.
- Corrigir bloqueadores e aprovar explicitamente a versão antes de publicar.

**Go/no-go:** não distribuir se uma das plataformas anunciadas não tiver bloqueio real, Protection Lock dentro dos limites descritos, recuperação testada, instalação/remoção limpa, estado de cobertura confiável e documentação de privacidade/limitações.

## Depois do MVP — reavaliar

Sincronização, contas, relatórios, administração comunitária, listas colaborativas, controle parental e contato de confiança expandido ficam fora da primeira release. Qualquer inclusão exige nova avaliação de privacidade, consentimento, segurança e manutenção.
