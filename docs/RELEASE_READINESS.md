# Relatório de prontidão para a primeira release

**Revisão:** 5 de dezembro de 2026  
**Alvo escolhido:** MVP para usuários em Windows e Android  
**Estado:** **NO-GO — não distribuir ainda**  
**Nome público, licença e distribuição:** TBD

## 1. Resumo executivo

A primeira release pretendida deve oferecer bloqueio efetivo e Protection Lock em Windows e Android. O repositório ainda não chega a esse ponto: há um proxy DNS de loopback em prova de conceito, mas ele não está conectado ao tráfego do sistema; faltam serviço Windows, app Android, Protection Lock aplicado à política, recuperação validada e pacotes de distribuição.

As escolhas de arquitetura agora são: proxy DNS local no serviço .NET para Windows, `VpnService` local para Android e espera para todas as mudanças que enfraqueçam a proteção. O próximo passo é fechar detalhes ainda abertos e construir uma prova vertical no Windows — interface, serviço, bloqueio real, estado e recuperação. Depois, aplicar os critérios equivalentes ao app Android. Essa ordem é uma proposta; **ambas as plataformas continuam obrigatórias para a release escolhida**.

Este relatório separa trabalho de engenharia, decisões pendentes e evidências exigidas. “Pronto” significa que os critérios de saída foram demonstrados em cada sistema suportado, não apenas que o projeto compila ou abre.

## 2. O que existe hoje

| Componente | Estado observado | O que isso ainda não faz |
|---|---|---|
| `web-prototype/` | Demonstração responsiva, regras locais e simulador | Não recebe tráfego DNS nem bloqueia sites ou configurações do dispositivo |
| `windows/Lume.Protection.Core/` | Avaliador de regras, codec DNS experimental e fluxo do Protection Lock em memória; alvo `net10.0` | Codec exercitado apenas nos smoke tests descritos; sem serviço, persistência ou integração com UI/sistema |
| `windows/Lume.Protection.Dns/` | Proxy DNS de console para loopback; encaminha consultas permitidas e responde NXDOMAIN para regras bloqueadas | Smoke tests locais cobrem bloqueio e encaminhamento UDP/TCP com upstream falso e FORMERR; não configura DNS do Windows nem fica ativo como serviço |
| `windows/Lume.Desktop/` | Casca Electron com regras/preferências locais e simulador | Não aplica bloqueios; Protection Lock é só uma preferência na interface |
| Android | Não há projeto/app Kotlin no repositório | Nenhum fluxo de consentimento, filtragem, estado ou recuperação |
| Testes e distribuição | Runner de smoke tests para núcleo/proxy; sem pacote de release | Faltam testes de serviço/DNS do Windows, testes Android, instalador, assinatura e atualização |

O núcleo e o proxy DNS foram compilados no ambiente local com SDK .NET 10.0.404. Isso comprova que o código compila, não que a proteção esteja integrada ao sistema. O Electron permaneceu ativo no teste de inicialização, mas o conteúdo renderizado não foi confirmado visualmente. Não há release marcada ou publicada.

## 3. Bloqueadores prioritários

### P0 — detalhes que ainda bloqueiam uma implementação segura

1. **Resolvedor e privacidade do DNS:** a prova de conceito usa o resolvedor já configurado na rede, com opção explícita de upstream. Formalizar seleção por interface e mudanças de rede. Um filtro local pode enviar nomes consultados para fora do aparelho; informar esse fluxo. O Lume não deve reter histórico nem telemetria.
2. **Política de bloqueio:** escolher categorias/domínios iniciais, fonte, licença/condições de uso, frequência de atualização, revisão de falsos positivos, modo offline e rollback.
3. **Falha do filtro:** decidir fail-open ou fail-closed, estado apresentado e como recuperar conectividade sem perder as regras.
4. **Protection Lock:** o princípio está escolhido — esperar para mudanças que reduzam proteção e permitir endurecimento imediato. Faltam duração, persistência, cancelamento, confirmação e forma de recuperação/remoção.
5. **Escopo de uso:** deixar claro que o uso é voluntário. Monitoramento de terceiros e controle parental completo estão fora do escopo atual. Contato de segurança não é necessário para o MVP e permanece opcional/TBD.
6. **Suporte de release:** definir versões mínimas de Windows/Android, dispositivos de teste, canal de distribuição, licença, nome público, atualização e canal de suporte.

As escolhas técnicas e de experiência acima devem ser registradas como ADRs/requisitos. Itens ainda TBD não devem aparecer como promessa na interface ou na apresentação do produto.

### P1 — implementar um caminho completo por plataforma

#### Windows

- Criar o serviço C#/.NET separado que continua ativo sem a janela Electron.
- Persistir política de forma versionada, validar entradas e proteger permissões dos arquivos.
- Validar o proxy DNS local de loopback em execução e conectá-lo à política; depois integrá-lo ao serviço e configuração reversível. Não inspecionar HTTPS nem instalar certificado raiz.
- Conectar Electron ao serviço por IPC local enumerado, validado e autenticado/autorizado; nunca aceitar comandos arbitrários da UI.
- Projetar instalação e configuração de rede com privilégios explícitos, reversão documentada e restauração das configurações anteriores gerenciadas.
- Informar estado real: protegido, pausado, degradado ou erro. Fechar a UI não deve aparentar desligar o serviço.
- Aplicar o Protection Lock ao fluxo real de alteração da política; garantir recuperação e remoção pelo titular e documentar limite diante de administrador local.
- Fazer instalação, atualização, reinício, falha do serviço, recuperação e desinstalação limpa em máquina de teste.

#### Android

- Criar app nativo Kotlin e provar `VpnService` local, incluindo consentimento do sistema, serviço/notificação exigidos, ciclo de vida, troca de rede e comunicação clara sobre conflito com VPN existente, revogação e encerramento pelo sistema.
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

- Expandir o runner de smoke tests para persistência, falhas e integração quando essas partes forem implementadas; manter cobertura de política e Protection Lock.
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

1. **Fechar detalhes P0**: fontes das listas, comportamento em falha, duração/recuperação do Lock e canais de release. O upstream inicial é o DNS já configurado na rede, mas sua gestão por interface precisa ser especificada.
2. **Windows vertical slice**: validar proxy local → serviço .NET → configuração DNS reversível → Electron consultando estado → Protection Lock real → recuperação/rollback.
3. **Android vertical slice**: app Kotlin → consentimento e integração escolhida → bloqueio verificável → estado → Protection Lock limitado → revogação/recuperação.
4. **Confiabilidade e privacidade**: testes automatizados, falsos positivos, falhas, ciclo de vida, acessibilidade e inspeção de dados nas duas plataformas.
5. **Piloto e release candidate**: pacotes, documentação, revisão de dependências/segurança, piloto voluntário e correção de bloqueadores.
6. **Go/no-go**: só decidir publicação depois que cada critério de saída abaixo estiver marcado com evidência para ambas as plataformas.

## 6. Critérios de saída — go/no-go

- [ ] Windows e Android têm bloqueio efetivo integrado; o proxy Windows local ainda não conta como bloqueio do sistema até haver serviço e configuração DNS reversível.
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
- Gestão do upstream DNS por interface e mudanças de rede; o padrão é preservar o resolvedor já configurado, sem fixar provedor externo.
- Comportamento em falha do filtro (fail-open/fail-closed).
- Rotas/escopo do `VpnService` e versões mínimas suportadas.
- Categorias, fonte/licença das listas, atualização e política contra falso positivo.
- Duração, persistência e fluxo de recuperação do Protection Lock.
- Contato de segurança no MVP ou posterior; a opção permanece sem implementação.
- Distribuição, assinatura, licença, suporte e canal de atualização.
- Dispositivos de validação e desenho/consentimento do piloto comunitário.

## 8. Evidência e limitações deste relatório

- Estado conferido nos documentos e arquivos do repositório em 5 de dezembro de 2026.
- Build de `windows/Lume.Protection.Dns/Lume.Protection.Dns.csproj` com SDK .NET 10.0.404: êxito, 0 avisos e 0 erros; o build também compilou o núcleo referenciado.
- Teste manual inicial do proxy em loopback: NXDOMAIN para regra bloqueada em UDP e TCP e FORMERR para consulta malformada. A suíte automatizada agora também cobre encaminhamento permitido com upstream falso local; DNS do sistema, serviço Windows e restauração de interfaces continuam sem teste.
- `dotnet run --project .\tests\Lume.Protection.SmokeTests\Lume.Protection.SmokeTests.csproj`: quatro grupos passaram (política, Protection Lock, codec e integração UDP/TCP). O upstream falso usa loopback e não encaminha consultas a terceiros.
- Checks `node --check` de `main.cjs`, `preload.cjs`, `renderer.js` e `web-prototype/app.js`, além de `npm list --depth=0`: êxito.
- `npm start` permaneceu ativo por oito segundos após permissão temporária e localizada de leitura/execução para o AppContainer em `node_modules/electron/dist`; essa permissão foi removida. A janela não foi validada visualmente.
- Ambiente tem SDK/runtime .NET 10 e Android Studio/SDK/ADB instalados. O runner não cobre serviço/DNS do sistema nem Android, pois essas integrações ainda não existem.
- Não há instalador, pacote Android, assinatura, versão marcada ou release publicada.
