const { app, BrowserWindow, ipcMain } = require('electron');
const fs = require('node:fs/promises');
const path = require('node:path');
const net = require('node:net');
const { domainToASCII, pathToFileURL } = require('node:url');

const SETTINGS_VERSION = 1;
const MAX_RULES = 500;
const LEVELS = new Set(['basic', 'pause', 'pause-with-contact']);

let settings;
let settingsLoadError = null;
let mutationQueue = Promise.resolve();
let mainWindow;

function defaultSettings() {
  return { version: SETTINGS_VERSION, rules: [], protectionLevel: 'basic' };
}

function normalizeDomain(value) {
  if (typeof value !== 'string') throw new Error('Digite um domínio.');
  const candidate = value.trim().replace(/\.$/, '');
  if (!candidate || /[\s/:?#@*]/.test(candidate)) {
    throw new Error('Digite apenas o domínio, sem link, caminho ou curinga.');
  }

  const ascii = domainToASCII(candidate).toLowerCase();
  if (!ascii || ascii.length > 253 || net.isIP(ascii)) {
    throw new Error('Digite um nome de domínio válido.');
  }

  const labels = ascii.split('.');
  if (labels.length < 2 || labels.some((label) =>
    label.length < 1 || label.length > 63 ||
    !/^[a-z0-9](?:[a-z0-9-]*[a-z0-9])?$/.test(label)
  )) {
    throw new Error('Digite um domínio válido, como exemplo.com.');
  }

  return ascii;
}

function sanitizeSettings(value) {
  if (!value || value.version !== SETTINGS_VERSION || !Array.isArray(value.rules)) {
    return defaultSettings();
  }

  const rules = [];
  const seen = new Set();
  for (const item of value.rules.slice(0, MAX_RULES)) {
    try {
      const domain = normalizeDomain(item?.domain);
      if (!['allow', 'block'].includes(item?.action) || seen.has(domain)) continue;
      seen.add(domain);
      rules.push({ domain, action: item.action });
    } catch {
      // Ignore malformed local entries; validate again when the person edits a rule.
    }
  }

  const protectionLevel = LEVELS.has(value.protectionLevel) ? value.protectionLevel : 'basic';
  return { version: SETTINGS_VERSION, rules, protectionLevel };
}

function settingsPath() {
  return path.join(app.getPath('userData'), 'settings.json');
}

async function loadSettings() {
  try {
    const raw = await fs.readFile(settingsPath(), 'utf8');
    return sanitizeSettings(JSON.parse(raw));
  } catch (error) {
    if (error.code === 'ENOENT') return defaultSettings();
    throw new Error('Não foi possível ler as configurações locais. O arquivo original foi preservado.');
  }
}

async function writeSettings(nextSettings) {
  const destination = settingsPath();
  const directory = path.dirname(destination);
  await fs.mkdir(directory, { recursive: true });
  const temporary = `${destination}.${process.pid}.tmp`;
  await fs.writeFile(temporary, `${JSON.stringify(nextSettings, null, 2)}\n`, 'utf8');
  await fs.rename(temporary, destination);
}

function snapshot() {
  return {
    settings: structuredClone(settings),
    protectionService: {
      state: 'not-connected',
      message: 'O serviço do Windows ainda não está conectado. As regras salvas não bloqueiam o tráfego.'
    },
    settingsError: settingsLoadError?.message ?? null
  };
}

function enqueueMutation(mutator) {
  const operation = mutationQueue.then(async () => {
    await app.whenReady();
    if (settingsLoadError) throw new Error(settingsLoadError.message);
    const nextSettings = structuredClone(settings);
    const result = mutator(nextSettings);
    await writeSettings(nextSettings);
    settings = nextSettings;
    return { result, snapshot: snapshot() };
  });
  mutationQueue = operation.catch(() => undefined);
  return operation;
}

function createWindow() {
  mainWindow = new BrowserWindow({
    width: 1180,
    height: 780,
    minWidth: 760,
    minHeight: 620,
    show: false,
    backgroundColor: '#f4f6f1',
    webPreferences: {
      preload: path.join(__dirname, 'preload.cjs'),
      contextIsolation: true,
      nodeIntegration: false,
      sandbox: true,
      webSecurity: true
    }
  });

  mainWindow.webContents.setWindowOpenHandler(() => ({ action: 'deny' }));
  const mainPageUrl = pathToFileURL(path.join(__dirname, 'index.html')).href;
  mainWindow.webContents.on('will-navigate', (event, targetUrl) => {
    if (targetUrl !== mainPageUrl && !targetUrl.startsWith(`${mainPageUrl}#`)) {
      event.preventDefault();
    }
  });
  mainWindow.once('ready-to-show', () => mainWindow.show());
  mainWindow.loadFile(path.join(__dirname, 'index.html'));
}

ipcMain.handle('lume:get-snapshot', async () => {
  await app.whenReady();
  return snapshot();
});

ipcMain.handle('lume:save-rule', async (_event, payload) => {
  if (!payload || typeof payload !== 'object') throw new Error('Regra inválida.');
  const domain = normalizeDomain(payload.domain);
  const action = payload.action;
  if (!['allow', 'block'].includes(action)) throw new Error('Escolha permitir ou bloquear.');

  const { snapshot: updated } = await enqueueMutation((nextSettings) => {
    const existingIndex = nextSettings.rules.findIndex((rule) => rule.domain === domain);
    if (existingIndex >= 0) {
      nextSettings.rules[existingIndex] = { domain, action };
    } else {
      if (nextSettings.rules.length >= MAX_RULES) throw new Error(`O limite local é de ${MAX_RULES} domínios.`);
      nextSettings.rules.push({ domain, action });
    }
  });
  return updated;
});

ipcMain.handle('lume:remove-rule', async (_event, rawDomain) => {
  const domain = normalizeDomain(rawDomain);
  const { snapshot: updated } = await enqueueMutation((nextSettings) => {
    nextSettings.rules = nextSettings.rules.filter((rule) => rule.domain !== domain);
  });
  return updated;
});

ipcMain.handle('lume:set-protection-level', async (_event, level) => {
  if (!LEVELS.has(level)) throw new Error('Nível de proteção inválido.');
  const { snapshot: updated } = await enqueueMutation((nextSettings) => {
    nextSettings.protectionLevel = level;
  });
  return updated;
});

ipcMain.handle('lume:clear-rules', async () => {
  const { snapshot: updated } = await enqueueMutation((nextSettings) => {
    nextSettings.rules = [];
  });
  return updated;
});

const ready = app.whenReady().then(async () => {
  try {
    settings = await loadSettings();
  } catch (error) {
    settings = defaultSettings();
    settingsLoadError = error;
  }
  createWindow();
});

app.on('activate', () => {
  if (BrowserWindow.getAllWindows().length === 0) createWindow();
});

app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});

ready.catch((error) => {
  console.error('Falha ao iniciar o Lume Desktop:', error);
  app.quit();
});
