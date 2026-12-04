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
const DEMO_STORAGE_KEY = 'lume-demo-settings-v1';
const DEFAULT_RULES = [
  { domain: 'exemplo-um.test', action: 'block' },
  { domain: 'exemplo-dois.test', action: 'block' }
];

function normalizeDemoDomain(value) {
  const domain = value.trim().toLowerCase().replace(/\.$/, '');
  const labels = domain.split('.');
  const valid = domain.length <= 253 && labels.length >= 2 && labels.every((label) =>
    label.length > 0 && label.length <= 63 && /^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/.test(label)
  );
  return valid ? domain : null;
}

function loadDemoSettings() {
  try {
    const saved = JSON.parse(localStorage.getItem(DEMO_STORAGE_KEY));
    if (!saved || !Array.isArray(saved.rules)) return { rules: [...DEFAULT_RULES], protectionLevel: 'simple' };
    const rules = saved.rules.flatMap((rule) => {
      const domain = normalizeDemoDomain(String(rule.domain ?? ''));
      return domain && ['allow', 'block'].includes(rule.action) ? [{ domain, action: rule.action }] : [];
    });
    const protectionLevel = ['simple', 'balanced', 'maximum'].includes(saved.protectionLevel) ? saved.protectionLevel : 'simple';
    return { rules, protectionLevel };
  } catch {
    return { rules: [...DEFAULT_RULES], protectionLevel: 'simple' };
  }
}

const demoSettings = loadDemoSettings();
function saveDemoSettings() {
  try {
    localStorage.setItem(DEMO_STORAGE_KEY, JSON.stringify(demoSettings));
    return true;
  } catch {
    return false;
  }
}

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
const requestPauseButton = document.querySelector('#request-pause');
const levelSelect = document.querySelector('#protection-level');
const levelDescription = document.querySelector('#level-description');
const contactOption = document.querySelector('#contact-option');
const contactExplanation = document.querySelector('#contact-explanation');
const contactToggle = document.querySelector('#trusted-contact-toggle');
const requestPanel = document.querySelector('#change-request');
const requestStatus = document.querySelector('#change-request-status');
const confirmChange = document.querySelector('#confirm-change');
const cancelChange = document.querySelector('#cancel-change');
const lockState = document.querySelector('#lock-state');
const lockDetail = document.querySelector('#lock-detail');
let lockActive = false;
let requestTimer = null;
let requestInterval = null;
let requestReady = false;

const levelDescriptions = {
  simple: 'Proteção básica, sem espera simulada para solicitar uma mudança.',
  balanced: 'Uma pausa curta aparece antes de confirmar uma mudança.',
  maximum: 'Uma pausa mais longa pode incluir um contato de segurança opcional.'
};

function updateLevel() {
  if (!levelSelect) return;
  const level = levelSelect.value;
  demoSettings.protectionLevel = level;
  saveDemoSettings();
  levelDescription.textContent = levelDescriptions[level];
  const showContact = level === 'maximum';
  contactOption.hidden = !showContact;
  contactExplanation.hidden = !showContact || !contactToggle.checked;
}

function clearChangeRequest() {
  if (requestTimer) window.clearTimeout(requestTimer);
  if (requestInterval) window.clearInterval(requestInterval);
  requestTimer = null;
  requestInterval = null;
  requestReady = false;
  requestPanel.hidden = true;
  confirmChange.hidden = true;
}

function requestPause() {
  if (requestTimer || requestReady) return;
  requestPanel.hidden = false;
  confirmChange.hidden = true;
  const level = levelSelect.value;
  const waitSeconds = level === 'simple' ? 0 : level === 'balanced' ? 10 : 20;
  if (waitSeconds === 0) {
    requestReady = true;
    requestStatus.textContent = 'Você pode confirmar a mudança simulada agora.';
    confirmChange.hidden = false;
    return;
  }
  let remaining = waitSeconds;
  requestStatus.textContent = `Pausa demonstrativa: ${remaining} segundos restantes.`;
  requestInterval = window.setInterval(() => {
    remaining -= 1;
    if (remaining > 0) requestStatus.textContent = `Pausa demonstrativa: ${remaining} segundos restantes.`;
  }, 1000);
  requestTimer = window.setTimeout(() => {
    window.clearInterval(requestInterval);
    requestInterval = null;
    requestTimer = null;
    requestReady = true;
    requestStatus.textContent = 'A pausa demonstrativa terminou. Você decide se confirma a mudança.';
    confirmChange.hidden = false;
  }, waitSeconds * 1000);
}

if (levelSelect) levelSelect.value = demoSettings.protectionLevel;
levelSelect?.addEventListener('change', updateLevel);
contactToggle?.addEventListener('change', () => {
  contactExplanation.hidden = !contactToggle.checked;
});
lockButton?.addEventListener('click', () => {
  if (lockActive) return;
  lockActive = true;
  lockButton.hidden = true;
  requestPauseButton.hidden = false;
  lockState.textContent = 'Protection Lock demonstrativo ligado';
  lockDetail.textContent = `Nível selecionado: ${levelSelect.options[levelSelect.selectedIndex].text}.`;
});
requestPauseButton?.addEventListener('click', requestPause);
confirmChange?.addEventListener('click', () => {
  if (!requestReady) return;
  clearChangeRequest();
  lockActive = false;
  lockButton.hidden = false;
  requestPauseButton.hidden = true;
  lockButton.textContent = 'Ativar simulação';
  lockState.textContent = 'Mudança confirmada na demonstração';
  lockDetail.textContent = 'Nenhuma configuração do dispositivo foi alterada.';
});
cancelChange?.addEventListener('click', () => {
  clearChangeRequest();
  requestStatus.textContent = 'Pedido cancelado. A proteção simulada continua ativa.';
  requestPanel.hidden = false;
  lockDetail.textContent = 'Pedido cancelado; nenhuma alteração simulada foi aplicada.';
});
updateLevel();

const ruleForm = document.querySelector('#add-rule-form');
const ruleList = document.querySelector('#rule-list');
const ruleMessage = document.querySelector('#rule-message');
const ruleAction = document.querySelector('#rule-action');
const ruleCount = document.querySelector('#rule-count');

function renderRules() {
  if (!ruleList) return;
  ruleList.replaceChildren();
  demoSettings.rules.forEach((rule, index) => {
    const row = document.createElement('li');
    const label = document.createElement('span');
    const dot = document.createElement('b');
    dot.className = `rule-dot ${rule.action === 'allow' ? 'rule-dot-allow' : ''}`;
    label.append(dot, document.createTextNode(` ${rule.domain}`));
    const actions = document.createElement('span');
    actions.className = 'rule-actions';
    const tag = document.createElement('span');
    tag.className = 'tag';
    tag.textContent = rule.action === 'block' ? 'Bloquear' : 'Permitir';
    const remove = document.createElement('button');
    remove.className = 'rule-remove';
    remove.type = 'button';
    remove.textContent = 'Remover';
    remove.setAttribute('aria-label', `Remover regra de ${rule.domain}`);
    remove.addEventListener('click', () => {
      demoSettings.rules.splice(index, 1);
      saveDemoSettings();
      renderRules();
      if (ruleMessage) ruleMessage.textContent = 'Regra removida da demonstração.';
    });
    actions.append(tag, remove);
    row.append(label, actions);
    ruleList.append(row);
  });
  if (ruleCount) ruleCount.textContent = String(demoSettings.rules.length);
}

ruleForm?.addEventListener('submit', (event) => {
  event.preventDefault();
  const input = document.querySelector('#domain-input');
  const domain = normalizeDemoDomain(input.value);
  if (!domain) {
    ruleMessage.textContent = 'Digite um domínio válido, como exemplo.test. Não use links completos.';
    input.focus();
    return;
  }
  const action = ruleAction.value;
  if (demoSettings.rules.some((rule) => rule.domain === domain)) {
    ruleMessage.textContent = 'Já existe uma regra para esse domínio. Remova-a antes de trocar a ação.';
    input.focus();
    return;
  }
  demoSettings.rules.push({ domain, action });
  const saved = saveDemoSettings();
  renderRules();
  ruleMessage.textContent = saved
    ? 'Regra salva apenas neste navegador. Nenhum site foi bloqueado.'
    : 'Regra adicionada nesta sessão, mas o navegador não permitiu salvá-la.';
  input.value = '';
  input.focus();
});

function evaluateDemoDomain(hostname) {
  const domain = normalizeDemoDomain(hostname);
  if (!domain) return null;
  const matching = demoSettings.rules
    .filter((rule) => domain === rule.domain || domain.endsWith(`.${rule.domain}`))
    .sort((a, b) => b.domain.split('.').length - a.domain.split('.').length || (a.action === b.action ? 0 : a.action === 'block' ? -1 : 1));
  return { domain, rule: matching[0] ?? null };
}

document.querySelector('#domain-check-form')?.addEventListener('submit', (event) => {
  event.preventDefault();
  const input = document.querySelector('#domain-check-input');
  const result = document.querySelector('#domain-check-result');
  const evaluation = evaluateDemoDomain(input.value);
  if (!evaluation) {
    result.textContent = 'Digite apenas um domínio válido, como exemplo.test.';
    input.focus();
    return;
  }
  if (!evaluation.rule) result.textContent = `A simulação permitiria ${evaluation.domain}: nenhuma regra corresponde.`;
  else result.textContent = evaluation.rule.action === 'block'
    ? `A simulação bloquearia ${evaluation.domain}, pela regra ${evaluation.rule.domain}. O site continua acessível nesta demonstração.`
    : `A simulação permitiria ${evaluation.domain}, pela exceção ${evaluation.rule.domain}. O site continua acessível nesta demonstração.`;
});

document.querySelector('#clear-demo-data')?.addEventListener('click', () => {
  const message = document.querySelector('#privacy-message');
  if (!window.confirm('Apagar as regras e preferências salvas desta demonstração neste navegador?')) return;
  demoSettings.rules = [];
  demoSettings.protectionLevel = 'simple';
  if (levelSelect) { levelSelect.value = 'simple'; updateLevel(); }
  if (contactToggle) contactToggle.checked = false;
  try { localStorage.removeItem(DEMO_STORAGE_KEY); } catch { /* Storage may be unavailable in this browser. */ }
  clearChangeRequest();
  lockActive = false;
  if (lockState) lockState.textContent = 'Protection Lock desligado';
  if (lockDetail) lockDetail.textContent = 'Ative a simulação para experimentar o fluxo.';
  if (lockButton) { lockButton.hidden = false; lockButton.textContent = 'Ativar simulação'; }
  if (requestPauseButton) requestPauseButton.hidden = true;
  renderRules();
  message.textContent = 'Dados locais apagados. As regras de exemplo foram removidas.';
});

renderRules();
