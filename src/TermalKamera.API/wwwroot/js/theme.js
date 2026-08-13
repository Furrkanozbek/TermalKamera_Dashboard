// ── theme.js — Dark/Light toggle persisted in localStorage ──────────────────
(function () {
  const html   = document.documentElement;
  const toggle = document.getElementById('theme-toggle');
  const KEY    = 'tk-theme';

  function applyTheme(theme) {
    html.setAttribute('data-theme', theme);
    localStorage.setItem(KEY, theme);
  }

  // Restore on load
  applyTheme(localStorage.getItem(KEY) || 'dark');

  toggle?.addEventListener('click', () => {
    const next = html.getAttribute('data-theme') === 'dark' ? 'light' : 'dark';
    applyTheme(next);
  });
  toggle?.addEventListener('keydown', e => {
    if (e.key === 'Enter' || e.key === ' ') {
      e.preventDefault();
      toggle.click();
    }
  });
})();
