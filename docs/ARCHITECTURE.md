# Arquitetura proposta

**Status:** proposta para orientar protótipos, não descrição de código existente. Mecanismos de rede exigem prova de conceito.

```text
Interface de plataforma → camada de aplicação/política local
                         ├─ Windows: adaptador → serviço C#/.NET
                         └─ Android: controlador Kotlin → serviço consentido
                                      ↓
                           filtragem específica do sistema
```

Manter regras/política separadas da apresentação e do mecanismo de rede. Um formato versionado comum pode reduzir divergências; compartilhar código de filtragem entre sistemas não é requisito.

## Windows — Electron e serviço .NET

- Electron cuida de onboarding, estado e configurações. Renderer sem privilégios elevados; IPC validado e integração Node reduzida.
- Serviço C#/.NET aplica política e reporta estado sem depender da janela aberta.
- Canal local restrito a operações enumeradas, com esquema validado e autorização local. Não aceitar comandos shell, caminhos ou regras arbitrárias vindas da UI.
- Filtragem ainda TBD. Avaliar protótipo DNS local/configuração suportada e efeitos sobre privilégios, VPN e DNS cifrado. Reversão precisa restaurar configurações gerenciadas.
- Serviço ausente ou sem cobertura deve aparecer como falha; remover/recuperar não pode depender da rede.

## Android — Kotlin

- App nativo para interface, política e estado.
- `VpnService` local é opção para filtragem DNS sem descriptografar HTTPS. Exige consentimento do sistema, notificação foreground e validação de ciclo de vida, bateria e VPN única. Always-on/lockdown é controlado pelo usuário/sistema, não garantia do app.
- DNS privado/provedor externo é alternativa a avaliar e pode introduzir terceiros e dados de consulta; o app não deve presumir que pode configurá-lo silenciosamente.
- Revogação/perda do serviço deve sinalizar cobertura degradada; respeitar VPNs e políticas do Android.

## Limites, privacidade e segurança

DNS filtra nomes, não caminho de URL nem conteúdo. HTTPS impede inspeção sem interceptação; não instalar certificado raiz. DoH/DoT, VPN, proxy, DNS próprio de navegador, IP direto e rotas alternativas podem contornar. Categorias erram. Não prometer cobertura total.

Processar localmente; sem conta/nuvem/telemetria no MVP e sem histórico de consultas/URLs. Atualizações precisam de origem autenticada, integridade, versão, limites e rollback.

Protection Lock cria fricção para decisão impulsiva, não derrota administrador, root, modo seguro, restauração ou acesso físico. Não usar furtividade, persistência clandestina, bloqueio de remoção privilegiada ou sabotagem de segurança. Titular sempre tem recuperação e remoção documentadas. Contato externo é opcional, revogável e não recebe histórico.

## ADRs pendentes

Registrar contexto, opções, decisão/TBD, consequências e validação para: filtragem Windows, Android, formato e fonte das listas, IPC, atualização e Protection Lock.
