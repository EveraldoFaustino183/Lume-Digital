# Lume.Protection.Core

Núcleo local do futuro serviço de proteção Windows, sem integração com rede ou sistema operacional nesta etapa.

## Regras de domínio

- Normaliza nomes DNS para minúsculas e converte IDNs para ASCII.
- Rejeita URLs, IPs, curingas, rótulos vazios e caracteres inválidos.
- Uma regra vale para o domínio e seus subdomínios.
- A regra mais específica prevalece; em conflito na mesma especificidade, o bloqueio prevalece.
- Domínios sem regra correspondente são permitidos.

## Protection Lock

- Modela ativação, pedido de pausa, espera configurável, cancelamento e confirmação.
- O pedido só pode ser confirmado depois do horário indicado.
- O tempo é fornecido por `TimeProvider`, permitindo controlar o relógio na camada de teste futura.
- O estado é apenas em memória; reiniciar o processo perde o pedido e o estado.

## Limites atuais

Este núcleo ainda não recebe tráfego DNS, modifica configurações do Windows, persiste regras, restringe a interface ou implementa contato de segurança. Não é proteção contra administrador do dispositivo nem contra remoção do aplicativo. A integração de rede e o mecanismo de recuperação serão projetados separadamente, com restauração segura das configurações.

Requer o SDK .NET 10 para compilar.
