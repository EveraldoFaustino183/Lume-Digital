const screens = [...document.querySelectorAll('.screen')];
const navItems = [...document.querySelectorAll('[data-screen]')];

function showScreen(name) {
  screens.forEach((screen) => {
    const active = screen.id === `screen-${name}`;
    screen.hidden = !active;
    screen.classList.toggle('active', active);
  });
  navItems.forEach((item) => {
    const active = item.dataset.screen === name;
    item.classList.toggle('active', active);
    if (active) item.setAttribute('aria-current', 'page');
    else item.removeAttribute('aria-current');
  });
  const target = document.querySelector(`#screen-${name} h1`);
  target?.focus({ preventScroll: true });
}

navItems.forEach((item) => item.addEventListener('click', () => showScreen(item.dataset.screen)));
document.querySelectorAll('[data-go]').forEach((item) => item.addEventListener('click', () => showScreen(item.dataset.go)));

const protectionButton = document.querySelector('#toggle-protection');
protectionButton?.addEventListener('click', () => {
  const isOn = protectionButton.getAttribute('aria-pressed') === 'true';
  protectionButton.setAttribute('aria-pressed', String(!isOn));
  protectionButton.textContent = isOn ? 'Simular ativação' : 'Simular desligamento';
  document.querySelector('#protection-state').textContent = isOn ? 'Proteção demonstrativa pausada' : 'Proteção demonstrativa ligada';
  document.querySelector('#protection-detail').textContent = isOn ? 'A demonstração não altera a proteção real do dispositivo.' : 'Este estado existe apenas nesta demonstração.';
});

const lockButton = document.querySelector('#toggle-lock');
lockButton?.addEventListener('click', () => {
  const isOn = lockButton.getAttribute('aria-pressed') === 'true';
  lockButton.setAttribute('aria-pressed', String(!isOn));
  lockButton.textContent = isOn ? 'Simular ativação' : 'Simular desativação';
  document.querySelector('#lock-state').textContent = isOn ? 'Pausa ainda não simulada' : 'Pausa simulada';
  document.querySelector('#lock-detail').textContent = isOn
    ? 'O período de espera e os detalhes de recuperação ainda precisam ser definidos com usuários.'
    : 'Estado visual de demonstração; nenhuma alteração está bloqueada de verdade.';
});

const ruleForm = document.querySelector('#add-rule-form');
ruleForm?.addEventListener('submit', (event) => {
  event.preventDefault();
  const input = document.querySelector('#domain-input');
  const message = document.querySelector('#rule-message');
  const domain = input.value.trim().toLowerCase();
  const validDomain = /^(?=.{1,100}$)[a-z0-9](?:[a-z0-9.-]*[a-z0-9])?\.[a-z]{2,}$/i.test(domain);
  const current = [...document.querySelectorAll('#rule-list li span:first-child')].map((item) => item.textContent.trim().toLowerCase());
  if (!validDomain) {
    message.textContent = 'Digite um domínio de exemplo válido, como exemplo.test.';
    input.focus();
    return;
  }
  if (current.includes(domain)) {
    message.textContent = 'Esse exemplo já está na lista.';
    input.focus();
    return;
  }
  const row = document.createElement('li');
  const label = document.createElement('span');
  const dot = document.createElement('b');
  dot.className = 'rule-dot';
  label.append(dot, document.createTextNode(` ${domain}`));
  const tag = document.createElement('span');
  tag.className = 'tag';
  tag.textContent = 'Exemplo';
  row.append(label, tag);
  document.querySelector('#rule-list').append(row);
  document.querySelector('#rule-count').textContent = document.querySelectorAll('#rule-list li').length;
  message.textContent = 'Adicionado à lista demonstrativa. Nenhum site foi bloqueado.';
  input.value = '';
  input.focus();
});
