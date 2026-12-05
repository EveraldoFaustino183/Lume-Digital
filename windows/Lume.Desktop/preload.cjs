const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('lume', Object.freeze({
  getSnapshot: () => ipcRenderer.invoke('lume:get-snapshot'),
  saveRule: (rule) => ipcRenderer.invoke('lume:save-rule', rule),
  removeRule: (domain) => ipcRenderer.invoke('lume:remove-rule', domain),
  setProtectionLevel: (level) => ipcRenderer.invoke('lume:set-protection-level', level),
  clearRules: () => ipcRenderer.invoke('lume:clear-rules')
}));
