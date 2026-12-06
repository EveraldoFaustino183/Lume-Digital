# ADR-001 — Filtragem DNS local no Windows

- **Estado:** escolhida; proxy de loopback implementado como prova de conceito; integração de sistema pendente
- **Data:** 5 de dezembro de 2026
- **Decisão aceita por:** responsável pelo projeto

## Contexto

O MVP precisa aplicar regras de domínio no Windows, além do simulador atual. A inspeção de HTTPS e a instalação de certificado raiz estão fora do escopo. A configuração de DNS do sistema pode afetar conectividade e precisa ser reversível.

## Decisão

Implementar um proxy DNS local hospedado pelo serviço C#/.NET. A interface Electron enviará mudanças de política por IPC local restrito e consultará o estado do serviço. Com consentimento e privilégios adequados, a ativação encaminhará as consultas DNS do sistema para o proxy local. O serviço avaliará as regras e encaminhará consultas permitidas ao resolvedor configurado. A prova de conceito usa o primeiro DNS encontrado numa interface ativa, com override explícito para desenvolvimento; a futura ativação deverá preservar o upstream antes de alterar a interface para loopback.

## Consequências e salvaguardas

- A cobertura é por nome de domínio; não filtra caminhos nem conteúdo HTTPS.
- Consultas permitidas encaminhadas ao upstream revelam o nome consultado a esse resolvedor. O Lume não deve reter histórico nem afirmar que nenhuma consulta deixa o aparelho.
- A integração deve guardar apenas o necessário para restaurar as configurações de rede gerenciadas e oferecer recuperação/remoção documentadas.
- A UI não recebe privilégios elevados; o serviço valida operações enumeradas e entradas.
- Não fixar provedor de terceiros por padrão; manter o resolvedor já configurado na rede, salvo escolha explícita do titular.
- VPN, DNS cifrado, DNS próprio do navegador, proxy e IP direto podem reduzir a cobertura e precisam gerar orientação honesta.
- Não alterar as configurações de rede do computador de desenvolvimento como parte da implementação desta decisão.

## Ainda precisa ser definido e provado

- Como selecionar/atualizar upstreams por interface, incluindo DHCP, múltiplas interfaces e mudança de rede.
- Endereços locais/portas, suporte IPv4/IPv6 e estratégia para múltiplas interfaces e VPNs.
- Comportamento em falha do proxy/upstream (fail-open ou fail-closed) e restauração segura.
- Instalação/atualização do serviço e permissões mínimas.
- Testes em máquina descartável antes de qualquer aplicação fora do laboratório.
