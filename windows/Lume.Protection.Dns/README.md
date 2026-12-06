# Prova de conceito do proxy DNS local

Este executável aplica as regras de domínio do núcleo C# ao receber consultas DNS em loopback. Ele encaminha consultas permitidas ao resolvedor configurado na interface de rede ativa (ou ao IP informado em `--upstream`). Consultas bloqueadas recebem `NXDOMAIN`. Os nomes consultados não são registrados.

## Executar sem alterar DNS do Windows

Requer SDK .NET 10 ou superior (o projeto tem alvo `net10.0`). No PowerShell, a partir da raiz do repositório:

```powershell
dotnet run --project .\windows\Lume.Protection.Dns -- --rules .\windows\Lume.Protection.Dns\rules.example.json
```

O exemplo bloqueia `example.com` e seus subdomínios, exceto `allowed.example.com` e seus subdomínios. O listener aceita apenas loopback em `127.0.0.1:53`; isso não redireciona automaticamente o tráfego DNS do computador.

Para indicar um upstream explicitamente:

```powershell
dotnet run --project .\windows\Lume.Protection.Dns -- --upstream 192.0.2.53:53 --rules .\windows\Lume.Protection.Dns\rules.example.json
```

`192.0.2.53` é um endereço reservado para documentação; substitua pelo IP do seu resolvedor. As consultas permitidas são visíveis a esse resolvedor. Não use este exemplo de regras como lista de conteúdo adulto.

## Limites desta etapa

- É um processo de console, não um Windows Service. Fechar o processo encerra o proxy.
- Não altera a configuração DNS de nenhuma interface. Para que os aplicativos do sistema usem o filtro, ainda faltam serviço persistente, integração Electron, controle de ativação e restauração reversível do DNS anterior.
- O listener é somente loopback. Não o exponha à rede local.
- Usa `NXDOMAIN` para respostas bloqueadas; não exibe uma página de bloqueio.
- Fonte/lista de categorias adulta, upstream padrão, política de falha, interface de edição e persistência ainda precisam ser definidos.
- VPN, proxy, DNS cifrado/próprio de navegador e IP direto podem reduzir cobertura.
