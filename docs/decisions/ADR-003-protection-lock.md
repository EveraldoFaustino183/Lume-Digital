# ADR-003 — Protection Lock para reduções de proteção

- **Estado:** comportamento geral escolhido; implementação pendente
- **Data:** 5 de dezembro de 2026
- **Decisão aceita por:** responsável pelo projeto

## Contexto

O fluxo atual do núcleo C# é em memória e só simula uma pausa ao desativar a proteção. O MVP precisa aplicar o Lock às alterações da política que reduzam a proteção, sem criar uma barreira coerciva ou impedir a recuperação pelo titular.

## Decisão

- Aumentar a proteção (por exemplo, ativar proteção ou acrescentar uma regra de bloqueio) tem efeito imediato.
- Reduzir a proteção (por exemplo, desativar o filtro, diminuir o nível ou acrescentar uma exceção de permissão) cria um pedido pendente e só é aplicado depois do prazo configurado e da confirmação prevista.
- Cancelar um pedido pendente mantém a política existente.
- Manter um caminho documentado de recuperação e remoção pelo titular, sem exigir contato de segurança.
- Contato de segurança não é requisito do MVP; qualquer uso futuro deve ser opcional, consentido, revogável e sem histórico de navegação.

## Limites e pendências

- O prazo padrão, intervalos disponíveis, persistência entre reinícios e autenticação de confirmação ainda são TBD.
- Definir formalmente quais operações são “redução” e quais são recuperação técnica/remoção.
- O Lock é fricção voluntária, não impede administrador local, titular do Android, root, modo seguro, restauração do dispositivo ou remoção do produto.
- O serviço deve aplicar a regra; uma preferência visual na UI não conta como Protection Lock implementado.
