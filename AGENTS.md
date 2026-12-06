# Lume Digital — instruções para o Codex

## Estado do projeto

Lume Digital é um projeto comunitário de bem-estar digital em desenvolvimento. O nome é provisório. Distribuição e licença ainda não foram escolhidas. Documentos devem distinguir claramente o que está implementado, o que é demonstração e o que é proposta.

## Direção técnica

- Windows: interface Electron e serviço C#/.NET com proxy DNS local. A configuração DNS do sistema deve ser explícita e reversível.
- Android: aplicativo Kotlin com `VpnService` local, mediante consentimento do sistema.
- Protection Lock: atrasar mudanças que reduzam a proteção; permitir mudanças para maior proteção imediatamente. Duração do atraso ainda TBD.
- A pasta `web-prototype/` é uma demonstração educativa. Suas simulações não bloqueiam tráfego nem protegem configurações do sistema.
- `windows/Lume.Protection.Core/` avalia regras, contém codec DNS experimental e modela o Protection Lock em memória; ainda não recebe tráfego do sistema, não é Windows Service e não tem persistência/IPC.
- As escolhas de arquitetura acima foram aceitas para o MVP, mas ainda não estão implementadas. Consulte `docs/decisions/` e `docs/STATUS.md`.

## Privacidade e autonomia

- Priorizar processamento local. MVP sem contas, nuvem, telemetria ou histórico de URLs/consultas DNS.
- Consultas permitidas podem ser encaminhadas ao resolvedor configurado; documentar que esse resolvedor recebe os nomes consultados. Não afirmar que nenhuma consulta sai do aparelho.
- Não inspecionar conteúdo HTTPS nem instalar certificado raiz.
- Contato de segurança é opcional, informado e de poderes limitados; nunca recebe histórico de navegação.
- Protection Lock cria fricção para mudanças impulsivas, não deve impedir recuperação ou remoção pelo titular do dispositivo.
- Não implementar ocultação, persistência clandestina, sabotagem de segurança ou restrição contra o administrador do dispositivo.
- Não alterar configurações de rede ou segurança do computador durante desenvolvimento sem uma integração reversível e autorização explícita.

## Limites de bloqueio

Filtragem DNS atua em nomes de domínio, não em caminhos ou conteúdo de páginas. VPNs, proxies, DNS privado/cifrado, DNS próprio do navegador e IP direto podem reduzir a cobertura. Nunca prometer bloqueio impossível de contornar.

## Fluxo de trabalho

- Inspecionar o estado e o diff do repositório antes de editar; preservar mudanças existentes.
- Manter alterações pequenas, legíveis e documentadas. Validar entradas e evitar dependências desnecessárias.
- Não inventar decisões pendentes, estado de implementação ou resultados de testes.
- Sempre executar os testes e checks relevantes depois de alterações de código; se não houver suíte automatizada para um componente, executar verificações de runtime disponíveis e registrar claramente o que ficou sem cobertura.
- Runner persistente do núcleo/proxy: `dotnet run --project .\tests\Lume.Protection.SmokeTests\Lume.Protection.SmokeTests.csproj`.
- Não fazer commit, push, publicar ou distribuir sem pedido explícito do usuário.
