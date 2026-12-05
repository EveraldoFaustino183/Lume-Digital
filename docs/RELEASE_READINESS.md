# Relatório de prontidão para a primeira release

**Revisão:** 5 de dezembro de 2026  
**Alvo escolhido:** MVP para usuários em Windows e Android  
**Estado:** **NO-GO — não distribuir ainda**  
**Nome público, licença e distribuição:** TBD

## 1. Resumo executivo

A primeira release pretendida deve oferecer bloqueio efetivo e Protection Lock em Windows e Android. O repositório ainda não chega a esse ponto: tem demonstração web, um núcleo C# isolado e uma interface Electron inicial; não há filtragem de tráfego integrada, serviço Windows, app Android, recuperação validada ou pacotes de distribuição.

O próximo passo recomendado é fechar as decisões de filtragem e privacidade e então construir uma prova vertical no Windows — interface, serviço, bloqueio real, estado e recuperação — aproveitando o código já existente. Depois, aplicar os critérios equivalentes ao app Android. Essa ordem é uma proposta de execução; **ambas as plataformas continuam obrigatórias para a release escolhida**.

Este relatório separa trabalho de engenharia, decisões pendentes e evidências exigidas. “Pronto” significa que os critérios de saída foram demonstrados em cada sistema suportado, não apenas que o projeto compila ou abre.

## 2. O que existe hoje

| Componente | Estado observado | O que isso ainda não faz |
|---|---|---|
| `web-prototype/` | Demonstração responsiva, regras locais e simulador | Não recebe tráfego DNS nem bloqueia sites ou configurações do dispositivo |
| `windows/Lume.Protection.Core/` | Avaliador de regras e fluxo do Protection Lock em memória; alvo `net10.0` | Não é serviço Windows, não persiste política, não altera/filtra rede e não está conectado à UI |
| `windows/Lume.Desktop/` | Casca Electron com regras/preferências locais e simulador | Não aplica bloqueios; Protection Lock é só uma preferência na interface |
| Android | Não há projeto/app Kotlin no repositório | Nenhum fluxo de consentimento, filtragem, estado ou recuperação |
| Testes e distribuição | Não há suíte de testes nem pacote de release | Não há evidência de funcionamento de usuário, instalador, assinatura ou atualização |

O usuário relatou que compilou o núcleo C# com SDK .NET 11.0.100. Isso comprova um build local do núcleo, não a integração nem o funcionamento da proteção. A interface Electron foi iniciada, mas seu conteúdo renderizado não foi confirmado visualmente. Não há release marcada ou publicada.

## 3. Bloqueadores prioritários

### P0 — decisões necessárias para desenhar a proteção

1. **Modelo de filtragem:** escolher como cada plataforma recebe e filtra consultas por domínio, qual tráfego cobre e como detecta que a cobertura se perdeu.
2. **Privacidade do DNS:** definir se consultas permitidas são respondidas localmente ou encaminhadas a outro resolvedor. Um filtro local pode ainda encaminhar consultas DNS para fora do aparelho; portanto “processamento local” não significa automaticamente “nenhuma consulta transmitida”. Definir o destino, retenção conhecida, informação ao usuário e redação exata da promessa de privacidade. O MVP não deve guardar histórico de consultas nem telemetria.
3. **Política de bloqueio:** escolher categorias/domínios iniciais, fonte, licença/condições de uso, frequência de atualização, revisão de falsos positivos, modo offline e rollback.
4. **Semântica do Protection Lock:** especificar que mudanças ficam em espera, duração, cancelamento, confirmação, recuperação e remoção. Deve criar fricção voluntária; não derrotar administrador/root nem impedir o titular de recuperar o dispositivo.
5. **Escopo de uso:** deixar claro se o MVP é para a própria pessoa e participação voluntária. Monitoramento de terceiros e controle parental completo estão fora do escopo atual. Decidir se contato de segurança fica fora do MVP ou entra com consentimento e poderes limitados.
6. **Suporte de release:** definir versões mínimas de Windows/Android, dispositivos de teste, canal de distribuição, licença, nome público, atualização e canal de suporte.

As escolhas técnicas e de experiência acima devem ser registradas como ADRs/requisitos. Itens ainda TBD não devem aparecer como promessa na interface ou na apresentação do produto.

### P1 — implementar um caminho completo por plataforma

#### Windows

- Criar o serviço C#/.NET separado que continua ativo sem a janela Electron.
- Persistir política de forma versionada, validar entradas e proteger permissões dos arquivos.
- Implementar o filtro de domínio decidido e conectá-lo à política; não inspecionar HTTPS nem instalar certificado raiz.
- Conectar Electron ao serviço por IPC local enumerado, validado e autenticado/autorizado; nunca aceitar comandos arbitrários da UI.
- Projetar instalação e configuração de rede com privilégios explícitos, reversão documentada e restauração das configurações anteriores gerenciadas.
- Informar estado real: protegido, pausado, degradado ou erro. Fechar a UI não deve aparentar desligar o serviço.
- Aplicar o Protection Lock ao fluxo real de alteração da política; garantir recuperação e remoção pelo titular e documentar limite diante de administrador local.
- Fazer instalação, atualização, reinício, falha do serviço, recuperação e desinstalação limpa em máquina de teste.

#### Android

- Criar app nativo Kotlin e decidir entre `VpnService` local ou alternativa suportada.
- Se usar `VpnService`, implementar consentimento do sistema, serviço/notificação exigidos, ciclo de vida, troca de rede e comunicação clara sobre conflito com VPN existente, revogação e encerramento pelo sistema.
- Implementar filtragem real, persistência local e estado que corresponda à permissão/cobertura do sistema.
- Aplicar Protection Lock apenas às mudanças sob controle do app. Não prometer impedir desinstalação, revogação do usuário ou ação de administrador/root.
- Testar em dispositivos/versões escolhidos: reinício, bateria, VPN concorrente, perda de permissão, falha de rede e recuperação.

### P1 — tornar o comportamento seguro e verificável

- Tratar explicitamente VPNs, proxies, DNS privado/cifrado, DNS próprio do navegador, IP direto e limites do bloqueio por domínio. Cobertura degradada deve ser visível; não prometer bloqueio impossível de contornar.
- Dar prioridade e precedência previsíveis a regras de permitir/bloquear; validar IDN, subdomínio, duplicatas e entradas malformadas.
- Definir resposta para domínio bloqueado, falso positivo, lista ausente/desatualizada e falta de internet, sem criar histórico de atividade.
- Atualizar listas com origem/integridade, versão, limites, falhas visíveis e retorno à última versão válida.
- Manter recuperação offline e restauração de configurações gerenciadas; documentar o que fazer se o serviço ou VPN falhar.
- Evitar logging de URLs, consultas DNS, categorias consultadas e conteúdo visitado. Separar diagnósticos técnicos de dados de uso e revisar todos os logs/crash reports.

### P2 — experiência, privacidade e uso comunitário

- Revisar onboarding, permissões, estado, mensagens de bloqueio e recuperação em linguagem simples, acolhedora e não estigmatizante.
- Tornar contato de confiança claramente opcional, caso entre no escopo; nunca compartilhar histórico e permitir revogação. Nenhum contato está implementado.
- Verificar teclado/leitor de tela no Windows, TalkBack/fontes ampliadas no Android, contraste e mensagens compreensíveis.
- Preparar política de privacidade, aviso de limitações, suporte e instruções de instalação/atualização/remoção coerentes com a arquitetura real.
- Planejar piloto presencial/voluntário com a instituição e consentimento adequado; recolher somente feedback necessário, sem registrar navegação ou identificar participantes sem autorização.
- Revisar dependências, licenças de código/listas, segurança e tratamento de dados antes do pacote público.

### P2 — engenharia de release

- Criar suíte de testes unitários para política, normalização, precedência, conflitos, persistência e transições do Protection Lock.
- Criar testes de integração para serviço/IPC/filtro no Windows e testes de unidade/instrumentação para VPN/ciclo de vida no Android.
- Automatizar builds reproduzíveis e checks no CI; manter logs de CI sem dados pessoais.
- Criar empacotamento: instalador Windows e pacote Android compatíveis com a distribuição escolhida; decidir assinatura conforme o canal.
- Definir versionamento, notas de versão, política de atualização e rollback. `0.1.0` na configuração do protótipo não é uma release publicada.
- Fazer revisão de segurança e dependências e guardar evidência dos testes por plataforma.

## 4. Matriz mínima de validação

| Área | Evidência exigida em Windows | Evidência exigida em Android |
|---|---|---|
| Bloqueio e permissão | Domínios de teste bloqueados deixam de resolver; domínios permitidos funcionam; regra específica e exceção são previsíveis | Mesmos resultados na configuração suportada e com consentimento ativo |
| Estado e falhas | Serviço parado, DNS indisponível ou config alterada gera estado degradado; recuperação restaura rede | VPN revogada/encerrada ou outra VPN ativa gera estado degradado; recuperação funciona |
| Protection Lock | Alteração protegida aguarda conforme regra definida; cancelar, concluir e recuperar são testados | Mudança de política obedece à espera definida; revogação e remoção pelo titular permanecem possíveis |
| Ciclo de vida | Instalar, reiniciar, atualizar, desinstalar e restaurar configurações | Instalar, consentir, reiniciar, atualizar, revogar, desinstalar |
| Privacidade | Inspecionar arquivos/logs e tráfego; confirmar ausência de histórico e telemetria | Inspecionar armazenamento/logs e tráfego; confirmar ausência de histórico e telemetria |
| Acessibilidade | Teclado, leitor de tela, contraste e escala | TalkBack, contraste, fontes ampliadas e controles claros |

A lista exata de domínios de teste, versões/dispositivos, resultados esperados e resultados observados deve ser registrada. Critérios e resultados precisam ser separados; “não testado” não equivale a aprovado.

## 5. Ordem de execução proposta

1. **Fechar decisões P0** e escrever ADRs para DNS/filtragem, fonte das listas, Protection Lock, resolver/privacidade e canais de release.
2. **Windows vertical slice**: política persistente → serviço .NET → bloqueio verificável → Electron consultando estado → Protection Lock real → recuperação/rollback.
3. **Android vertical slice**: app Kotlin → consentimento e integração escolhida → bloqueio verificável → estado → Protection Lock limitado → revogação/recuperação.
4. **Confiabilidade e privacidade**: testes automatizados, falsos positivos, falhas, ciclo de vida, acessibilidade e inspeção de dados nas duas plataformas.
5. **Piloto e release candidate**: pacotes, documentação, revisão de dependências/segurança, piloto voluntário e correção de bloqueadores.
6. **Go/no-go**: só decidir publicação depois que cada critério de saída abaixo estiver marcado com evidência para ambas as plataformas.

## 6. Critérios de saída — go/no-go

- [ ] Windows e Android têm bloqueio efetivo integrado; não apenas simulador ou regra em memória.
- [ ] Protection Lock controla as mudanças prometidas e sua espera/recuperação foi testada em ambos.
- [ ] Instalação, atualização, reinício, falha, recuperação e remoção funcionam nos sistemas suportados.
- [ ] Estado mostrado corresponde ao estado real do filtro/serviço/VPN; perda de cobertura nunca aparece como “protegido”.
- [ ] Lista, fonte, licenças, falsos positivos, atualização e rollback estão definidos e documentados.
- [ ] Sem contas, telemetria ou histórico de navegação no MVP; encaminhamento DNS e qualquer terceiro estão explicados sem promessa contraditória.
- [ ] Limites de DNS, HTTPS, VPN/proxy/DoH/DoT e privilégios do titular/admin estão claros.
- [ ] Testes unitários, integração e fluxos manuais críticos passaram; evidência registrada por plataforma.
- [ ] Acessibilidade, privacidade, segurança e piloto comunitário foram revisados.
- [ ] Nome, licença, distribuição, versão mínima, assinatura, atualização e suporte estão decididos.
- [ ] Pacotes e instruções foram conferidos em instalação limpa.

**Regra:** qualquer caixa P0/P1 sem evidência mantém a release em **NO-GO**. Não publicar só porque a interface parece pronta ou o build compilou.

## 7. Decisões ainda abertas

- Nome final (Lume Digital permanece nome de trabalho).
- Mecanismo de filtragem em cada sistema e versões mínimas suportadas.
- Resolver DNS e tratamento das consultas permitidas; promessa de privacidade compatível com esse fluxo.
- Categorias, fonte/licença das listas, atualização e política contra falso positivo.
- Escopo/duração do Protection Lock e caminho de recuperação.
- Contato de segurança no MVP ou posterior; a opção permanece sem implementação.
- Distribuição, assinatura, licença, suporte e canal de atualização.
- Dispositivos de validação e desenho/consentimento do piloto comunitário.

## 8. Evidência e limitações deste relatório

- Estado conferido nos documentos e arquivos do repositório em 5 de dezembro de 2026.
- Build do núcleo C# com SDK .NET 11.0.100 foi relatado pelo usuário; não foi repetido nesta revisão.
- A inicialização Electron foi observada anteriormente, mas o conteúdo renderizado não foi verificado visualmente nesta revisão.
- Não há suíte automatizada nem resultados completos de teste registrados.
- Não há instalador, pacote Android, assinatura, versão marcada ou release publicada.
