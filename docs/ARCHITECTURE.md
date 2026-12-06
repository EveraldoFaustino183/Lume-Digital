# Arquitetura proposta

**Status:** decisões escolhidas; proxy DNS Windows existe como prova de conceito de loopback. Integração no sistema e `VpnService` Android ainda não estão implementados. Consulte `decisions/`.

```text
Interface de plataforma → camada de aplicação/política local
                         ├─ Windows: Electron → IPC local → serviço DNS C#/.NET
                         └─ Android: app Kotlin → `VpnService` local (consentido)
                                      ↓
                           política local de domínios
```

Manter regras/política separadas da apresentação e do mecanismo de rede. Um formato versionado comum pode reduzir divergências; compartilhar código de filtragem entre sistemas não é requisito.

## Windows — Electron, serviço .NET e DNS local

- Electron cuida de onboarding, estado e configurações. Renderer sem privilégios elevados; IPC validado e integração Node reduzida.
- Serviço C#/.NET hospeda o proxy DNS local, aplica a política de domínios e reporta estado sem depender da janela aberta.
- Canal local restrito a operações enumeradas, com esquema validado e autorização local. Não aceitar comandos shell, caminhos ou regras arbitrárias vindas da UI.
- O Windows DNS Client deverá apontar para o proxy local enquanto a proteção estiver ativa; instalação/ativação exige consentimento e privilégios adequados. Guardar apenas o mínimo necessário para restaurar a configuração anterior gerenciada.
- Consultas bloqueadas são respondidas conforme política local. Consultas permitidas usam por padrão o resolvedor já configurado na rede, sem fixar provedor externo; a gestão por interface/DHCP e a divulgação de privacidade ainda precisam ser completadas.
- Validar IPv4/IPv6, múltiplas interfaces, DHCP, VPN, reinício, falha do serviço e reversão. Não alterar configurações de rede durante desenvolvimento nem sem fluxo explícito e autorização.
- Serviço ausente ou sem cobertura deve aparecer como falha; remover/recuperar não pode depender da rede.

## Android — Kotlin

- App nativo para interface, política e estado.
- A decisão é usar `VpnService` local para a prova de conceito de filtragem DNS sem descriptografar HTTPS. Exige consentimento do sistema, notificação foreground e validação de ciclo de vida, bateria e conflito com VPN existente. O Android permite uma VPN ativa por vez.
- Definir e provar as rotas/pacotes tratados e como consultas permitidas chegam ao resolvedor já configurado sem criar histórico. O aplicativo deve informar que esse resolvedor verá os nomes consultados.
- Always-on/lockdown é controlado pelo usuário/sistema, não garantia do app. Não prometer impedir revogação, desinstalação ou ação do titular/admin.
- Revogação/perda do serviço deve sinalizar cobertura degradada; respeitar VPNs e políticas do Android.

## Limites, privacidade e segurança

DNS filtra nomes, não caminho de URL nem conteúdo. HTTPS impede inspeção sem interceptação; não instalar certificado raiz. DoH/DoT, VPN, proxy, DNS próprio de navegador, IP direto e rotas alternativas podem contornar. Categorias erram. Não prometer cobertura total.

Sem conta/nuvem/telemetria nem histórico de consultas/URLs no MVP. O filtro avalia domínios localmente; consultas permitidas podem sair do aparelho para o resolvedor configurado, que poderá observar os nomes consultados. Não afirmar que a filtragem DNS evita esse fluxo. Atualizações precisam de origem autenticada, integridade, versão, limites e rollback.

Protection Lock atrasa todas as mudanças que reduzam a proteção; mudanças para maior proteção são imediatas. Duração, persistência e semântica detalhada estão pendentes. O Lock cria fricção para decisão impulsiva, não derrota administrador, root, modo seguro, restauração ou acesso físico. Não usar furtividade, persistência clandestina, bloqueio de remoção privilegiada ou sabotagem de segurança. Titular sempre tem recuperação e remoção documentadas. Contato externo é opcional, revogável e não recebe histórico.

## Decisões e ADRs

As escolhas aceitas para Windows, Android e Protection Lock estão em `decisions/`. Registrar ADRs adicionais para gestão DNS por interface, listas/categorias, IPC, atualização, comportamento em falhas e canais de distribuição.
