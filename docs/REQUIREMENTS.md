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
- **Protection Lock:** atrasar toda mudança que reduza a proteção; permitir endurecer regras imediatamente. Exibir espera e confirmação claramente. Duração ainda TBD. Cria fricção; não promete resistir a administrador com controle do dispositivo.
- **Recuperação:** titular recupera configurações e remove o produto por fluxo documentado, sem depender de terceiro.
- **Contato de confiança:** opcional e não deve receber histórico. Se implementado, requer consentimento específico, poder limitado e revogação.
- **Privacidade:** sem conta, nuvem, telemetria ou histórico de URLs/consultas DNS no MVP. A avaliação é local; consultas permitidas podem ser encaminhadas ao resolvedor configurado, que verá os nomes consultados. A interface deve informar esse fluxo.
- **Listas:** mostrar origem/data de atualização, tratar falhas e oferecer reversão.

### Plataforma

- **Windows:** UI Electron e serviço C#/.NET com proxy DNS local. Fechar UI não deve encerrar proteção. Alterar DNS do sistema exige ação explícita, privilégios adequados e reversão.
- **Android:** app Kotlin com `VpnService` local, mediante consentimento do usuário; pode conflitar com outra VPN e ser revogado/encerrado pelo sistema. Exibir cobertura degradada quando necessário.

## Fora do MVP

Sincronização, contas, painel web/administrativo, monitoramento remoto, relatórios de atividade a terceiros, análise de HTTPS, classificação por IA, controle parental completo e garantia de bloqueio inviolável.

## Requisitos não funcionais

- Não reter nem enviar histórico de URLs/consultas DNS ou conteúdo visitado. Consultas permitidas podem ser encaminhadas ao resolvedor escolhido; divulgar esse fluxo sem prometer que o resolvedor não as observa.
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
- Gestão do resolvedor já configurado por interface/mudança de rede e comportamento em falhas.
- Detalhes de rotas/tráfego do `VpnService`, compatibilidade com VPNs e versões Android suportadas.
- Duração e persistência do Protection Lock, recuperação e salvaguardas contra coerção/perda de acesso.
- Se contato de confiança entra no MVP; poderes e revogação sem revelar atividade.
- Versões mínimas, dispositivos de teste, distribuição, suporte e licença.
- Consentimento, proteção de dados, acessibilidade e avaliação ética do piloto comunitário.
