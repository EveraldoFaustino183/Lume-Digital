# Requisitos do produto

**Status:** rascunho de planejamento. Estes requisitos descrevem intenção, não funcionalidades implementadas. Nome, distribuição e licença seguem TBD.

## Problema e público

Projeto de extensão para apoiar voluntariamente pessoas e comunidades na redução da exposição a conteúdo adulto e na construção de hábitos digitais mais saudáveis. A motivação pessoal não deve ser exposta como dado do produto. O uso é individual ou comunitário; contato de confiança/autorização externa é opcional.

## Princípios

- Consentimento informado, autonomia e linguagem não estigmatizante.
- Privacidade por padrão e coleta mínima.
- Barreiras contra desativação impulsiva com recuperação sempre acessível.
- Limitações comunicadas sem prometer bloqueio absoluto.

## Escopo proposto do MVP

- **Configuração:** explicar permissões, cobertura e limites; permitir ativar ou recusar proteção.
- **Estado:** mostrar ativo, pausado, requer atenção ou erro e orientar correção.
- **Bloqueio:** aplicar política local de domínios/categoria adulta. Política padrão, lista e origem ainda são TBD.
- **Transparência:** explicar discretamente o bloqueio e permitir relatar/revisar falso positivo.
- **Protection Lock:** recurso voluntário com período de espera e confirmação clara. Cria fricção; não promete resistir a administrador com controle do dispositivo.
- **Recuperação:** titular recupera configurações e remove o produto por fluxo documentado, sem depender de terceiro.
- **Contato de confiança:** opcional e não deve receber histórico. Se implementado, requer consentimento específico, poder limitado e revogação.
- **Privacidade:** processamento local; sem conta, nuvem, telemetria ou histórico de URLs no MVP.
- **Listas:** mostrar origem/data de atualização, tratar falhas e oferecer reversão.

### Plataforma

- **Windows:** UI Electron e serviço C#/.NET separado. Fechar UI não deve encerrar proteção. Instalação/remoção exige ação explícita e privilégios mínimos possíveis.
- **Android:** app Kotlin e APIs oficiais. `VpnService` é opção a validar: requer consentimento do sistema, pode conflitar com outra VPN e pode ser revogado/encerrado pelo sistema. Exibir cobertura degradada quando necessário.

## Fora do MVP

Sincronização, contas, painel web/administrativo, monitoramento remoto, relatórios de atividade a terceiros, análise de HTTPS, classificação por IA, controle parental completo e garantia de bloqueio inviolável.

## Requisitos não funcionais

- Não registrar/transmitir URLs, consultas DNS associadas a pessoas ou conteúdo visitado.
- Validar entradas e listas; proteger comunicação local; não aceitar configuração privilegiada sem autorização.
- Detectar perda de permissão, encerramento do serviço e falha de atualização; mostrar cobertura reduzida.
- Filtragem sem atrasos perceptíveis; definir metas após protótipos e medições.
- Acessibilidade: teclado no Windows, rótulos e contraste; validar leitor de tela.
- Versionar política e separar UI, regras e mecanismos específicos de cada sistema.
- Canal de distribuição, assinatura, atualizações e licença: TBD.

## Critérios de aceitação propostos

1. Em cada plataforma alvo, uma pessoa instala, entende permissões/limites e configura sem instruções de desenvolvedor.
2. Uma lista de domínios de teste documentada é bloqueada e domínios permitidos continuam acessíveis.
3. Estado apresentado corresponde ao do componente; perda de serviço/permissão gera aviso de cobertura reduzida.
4. Protection Lock aplica a espera configurada no modelo documentado, e há recuperação e remoção publicadas para o titular.
5. Listas mostram origem, são atualizáveis e podem ser revertidas após falha/falso positivo.
6. Inspeção de armazenamento e tráfego confirma ausência de histórico enviado ou conteúdo de páginas; sem telemetria no MVP.
7. Fluxos principais são utilizáveis por teclado/leitor de tela e falhas têm mensagens acionáveis.
8. Testes documentados cobrem ativar/desativar, reinício, falta de rede, perda de permissão, falso positivo e recuperação.

## Decisões em aberto

- Nome/identidade; lista e taxonomia de categorias, licença, revisão e atualização.
- Mecanismo Windows (DNS local, proxy ou outra opção), privilégios e reversão.
- Android: `VpnService`, DNS privado ou outra opção permitida; compatibilidade com VPNs e versões.
- Modelo de Protection Lock, atraso e salvaguardas contra coerção/perda de segredo.
- Se contato de confiança entra no MVP; poderes e revogação sem revelar atividade.
- Versões mínimas, dispositivos de teste, distribuição, suporte e licença.
- Consentimento, proteção de dados, acessibilidade e avaliação ética do piloto comunitário.
