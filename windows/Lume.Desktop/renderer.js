const screens = [...document.querySelectorAll('.screen')];
const navButtons = [...document.querySelectorAll('[data-screen]')];
const levelLabels = {
  basic: 'Básico',
  pause: 'Com pausa',
  'pause-with-contact': 'Com pausa e contato'
};
let currentSettings = { rules: [], protectionLevel: 'basic' };

function showScreen(name) {
  for (const screen of screens) {
    const active = screen.id === `screen-${name}`;
    screen.hidden = !active;
    screen.classList.toggle('active', active);
  }
  for (const button of navButtons) {
    const active = button.dataset.screen === name;
    button.classList.toggle('active', active);
    if (active) button.setAttribute('aria-current', 'page');
    else button.removeAttribute('aria-current');
  }
  document.querySelector(`#screen-${name} h1`)?.focus({ preventScroll: true });
}

function normalizeDomain(value) {
  const domain = value.trim().toLowerCase().replace(/\.$/, '');
  const labels = domain.split('.');
  const valid = domain.length <= 253 && labels.length >= 2 && labels.every((label) =>
    label.length > 0 && label.length <= 63 && /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/.test(label)
  );
  return valid ? domain : null;
}

function matchingRule(hostname) {
  const matches = currentSettings.rules
    .filter((rule) => hostname === rule.domain || hostname.endsWith(`.${rule.domain}`))
    .sort((a, b) => b.domain.split('.').length - a.domain.split('.').length);
  if (!matches.length) return null;
  const mostSpecific = matches[0].domain.split('.').length;
  const tied = matches.filter((rule) => rule.domain.split('.').length === mostSpecific);
  return tied.find((rule) => rule.action === 'block') ?? tied[0];
}

function updateOverview() {
  document.querySelector('#home-rule-count').textContent = String(currentSettings.rules.length);
  document.querySelector('#home-lock-level').textContent = levelLabels[currentSettings.protectionLevel] ?? 'Básico';
  document.querySelector('#rule-count').textContent = String(currentSettings.rules.length);
}

function renderRules() {
  const list = document.querySelector('#rule-list');
  list.replaceChildren();
  if (!currentSettings.rules.length) {
    const empty = document.createElement('li');
    empty.className = 'empty-row';
    empty.textContent = 'Nenhum domínio configurado ainda.';
    list.append(empty);
  }

  currentSettings.rules.forEach((rule) => {
    const row = document.createElement('li');
    const name = document.createElement('span');
    const marker = document.createElement('b');
    marker.className = `rule-dot ${rule.action === 'allow' ? 'allow' : ''}`;
    name.append(marker, document.createTextNode(` ${rule.domain}`));

    const actions = document.createElement('span');
    actions.className = 'rule-actions';
    const badge = document.createElement('span');
    badge.className = `rule-badge ${rule.action}`;
    badge.textContent = rule.action === 'block' ? 'Bloquear' : 'Permitir';
    const remove = document.createElement('button');
    remove.type = 'button';
    remove.className = 'remove-button';
    remove.textContent = 'Remover';
    remove.setAttribute('aria-label', `Remover regra de ${rule.domain}`);
    remove.addEventListener('click', () => removeRule(rule.domain));
    actions.append(badge, remove);
    row.append(name, actions);
    list.append(row);
  });
  updateOverview();
}

function showMessage(selector, text, isError = false) {
  const element = document.querySelector(selector);
  element.textContent = text;
  element.classList.toggle('error', isError);
}

function applySnapshot(snapshot) {
  currentSettings = snapshot.settings;
  renderRules();
  const level = document.querySelector('#protection-level');
  level.value = currentSettings.protectionLevel;
  const warning = snapshot.settingsError || snapshot.protectionService.message;
  document.querySelector('#service-message').textContent = warning;
  document.querySelector('#home-lock-note').textContent = 'Preferência salva localmente';
}

async function refresh() {
  try {
    const snapshot = await window.lume.getSnapshot();
    applySnapshot(snapshot);
  } catch (error) {
    showMessage('#rule-message', error.message || 'Não foi possível ler as configurações.', true);
  }
}

async function removeRule(domain) {
  try {
    const snapshot = await window.lume.removeRule(domain);
    applySnapshot(snapshot);
    showMessage('#rule-message', 'Regra removida das configurações locais.');
  } catch (error) {
    showMessage('#rule-message', error.message || 'Não foi possível remover a regra.', true);
  }
}

navButtons.forEach((button) => button.addEventListener('click', () => showScreen(button.dataset.screen)));
document.querySelectorAll('[data-go]').forEach((button) => button.addEventListener('click', () => showScreen(button.dataset.go)));

document.querySelector('#add-rule-form').addEventListener('submit', async (event) => {
  event.preventDefault();
  const domain = document.querySelector('#domain-input').value;
  const action = document.querySelector('#rule-action').value;
  try {
    const snapshot = await window.lume.saveRule({ domain, action });
    applySnapshot(snapshot);
    document.querySelector('#domain-input').value = '';
    showMessage('#rule-message', 'Regra salva neste aparelho. Ela ainda não bloqueia a navegação.');
  } catch (error) {
    showMessage('#rule-message', error.message || 'Não foi possível salvar a regra.', true);
  }
});

document.querySelector('#clear-rules').addEventListener('click', async () => {
  if (!currentSettings.rules.length) {
    showMessage('#rule-message', 'Não há regras para apagar.');
    return;
  }
  try {
    const snapshot = await window.lume.clearRules();
    applySnapshot(snapshot);
    showMessage('#rule-message', 'Todas as regras locais foram apagadas.');
  } catch (error) {
    showMessage('#rule-message', error.message || 'Não foi possível apagar as regras.', true);
  }
});

document.querySelector('#domain-check-form').addEventListener('submit', (event) => {
  event.preventDefault();
  const hostname = normalizeDomain(document.querySelector('#domain-check-input').value);
  if (!hostname) {
    showMessage('#domain-check-result', 'Digite um domínio válido, sem link ou caminho.', true);
    return;
  }
  const rule = matchingRule(hostname);
  const result = rule
    ? `${rule.action === 'block' ? 'Seria bloqueado' : 'Seria permitido'} pela regra ${rule.domain}. Esta é apenas uma simulação.`
    : 'Nenhuma regra corresponde. A política de simulação permite domínios sem regra.';
  showMessage('#domain-check-result', result);
  document.querySelector('#domain-check-input').value = '';
});

document.querySelector('#protection-level').addEventListener('change', async (event) => {
  try {
    const snapshot = await window.lume.setProtectionLevel(event.target.value);
    applySnapshot(snapshot);
    showMessage('#level-message', 'Preferência salva. O Protection Lock ainda não aplica uma espera real.');
  } catch (error) {
    showMessage('#level-message', error.message || 'Não foi possível salvar esta preferência.', true);
  }
});

document.querySelector('#clear-local-data').addEventListener('click', async () => {
  if (!currentSettings.rules.length) {
    showMessage('#privacy-message', 'Não há regras locais para apagar.');
    return;
  }
  try {
    const snapshot = await window.lume.clearRules();
    applySnapshot(snapshot);
    showMessage('#privacy-message', 'Regras locais apagadas. O nível escolhido foi mantido.');
  } catch (error) {
    showMessage('#privacy-message', error.message || 'Não foi possível apagar as regras.', true);
  }
});

refresh();
