# Decisões de arquitetura

Estas decisões foram escolhidas para orientar o MVP. **Escolhida** não significa implementada; confira `docs/STATUS.md`.

- [ADR-001 — Filtragem DNS local no Windows](ADR-001-windows-dns-local.md)
- [ADR-002 — `VpnService` local no Android](ADR-002-android-vpnservice.md)
- [ADR-003 — Protection Lock para reduções de proteção](ADR-003-protection-lock.md)

Decisões ainda necessárias: gestão do DNS por interface e mudanças de rede, categorias e fonte das listas, falha aberta/fechada, prazo padrão do Lock, versões mínimas e distribuição. A prova de conceito usa o primeiro resolvedor configurado em uma interface ativa, sem registrar consultas.
