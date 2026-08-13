// ── confirmDialog.js — Reusable confirm dialog ────────────────────────────────
window.ConfirmDialog = (() => {
  'use strict';

  const overlay = document.getElementById('confirm-overlay');
  const titleEl = document.getElementById('confirm-title');
  const msgEl   = document.getElementById('confirm-message');
  const okBtn   = document.getElementById('confirm-ok');
  const cancelBtn = document.getElementById('confirm-cancel');

  let _resolve = null;

  function show(title, message, okLabel = 'Sil') {
    titleEl.textContent = title;
    msgEl.textContent   = message;
    okBtn.textContent   = okLabel;
    overlay.classList.remove('hidden');

    return new Promise(resolve => {
      _resolve = resolve;
    });
  }

  function close(result) {
    overlay.classList.add('hidden');
    if (_resolve) { _resolve(result); _resolve = null; }
  }

  okBtn.addEventListener('click',     () => close(true));
  cancelBtn.addEventListener('click', () => close(false));
  overlay.addEventListener('click', e => { if (e.target === overlay) close(false); });
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && !overlay.classList.contains('hidden')) close(false);
  });

  return { show };
})();
