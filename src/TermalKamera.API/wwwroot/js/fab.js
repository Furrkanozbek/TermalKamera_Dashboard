// ── fab.js — Speed Dial state machine ─────────────────────────────────────────
window.SpeedDial = (() => {
  'use strict';

  const dial     = document.getElementById('speed-dial');
  const fabBtn   = document.getElementById('btn-fab');
  const items    = document.getElementById('speed-dial-items');
  const sdPdf    = document.getElementById('sd-pdf');
  const sdHier   = document.getElementById('sd-hierarchy');

  let isOpen = false;

  function open() {
    isOpen = true;
    dial.classList.add('open');
    fabBtn.setAttribute('aria-expanded', 'true');
    fabBtn.classList.add('active');
    // Trap focus on items
    setTimeout(() => sdHier?.focus(), 80);
  }

  function close() {
    isOpen = false;
    dial.classList.remove('open');
    fabBtn.setAttribute('aria-expanded', 'false');
    fabBtn.classList.remove('active');
  }

  function toggle() {
    isOpen ? close() : open();
  }

  // FAB click
  fabBtn.addEventListener('click', e => {
    e.stopPropagation();
    toggle();
  });

  // Close on outside click
  document.addEventListener('click', e => {
    if (isOpen && !dial.contains(e.target)) close();
  });

  // Close on ESC
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && isOpen) close();
  });

  // ── Actions ────────────────────────────────────────────────────────────────
  function handleSelect(el, action) {
    el.addEventListener('click', () => { close(); action(); });
    el.addEventListener('keydown', e => { if (e.key === 'Enter' || e.key === ' ') { close(); action(); } });
  }

  handleSelect(sdPdf,  () => window.PdfModal?.open());
  handleSelect(sdHier, () => window.HierarchyModal?.open());

  return { open, close };
})();
