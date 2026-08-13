// ── app.js — Router + SignalR connection ──────────────────────────────────────
(async function () {
  'use strict';

  // ── Router ────────────────────────────────────────────────────────────────
  const pages = {
    highlights:  document.getElementById('page-highlights'),
    'zone-detail': document.getElementById('page-zone-detail'),
  };

  let currentPage = null;

  function navigate(page, params) {
    // Hide all pages
    Object.values(pages).forEach(el => el.classList.remove('active'));

    if (pages[page]) {
      pages[page].classList.add('active');
      currentPage = page;
    }

    if (page === 'highlights') {
      document.getElementById('nav-highlights')?.classList.add('active');
      HighlightsPage.render();
    }

    if (page === 'zone-detail' && params) {
      ZoneDetailPage.render(params);
    }
  }

  // Expose router globally so other modules can use it
  window.Router = { navigate };

  // Highlights nav click
  document.getElementById('nav-highlights')?.addEventListener('click', e => {
    e.preventDefault();
    document.querySelectorAll('.tree-zone').forEach(z => z.classList.remove('active'));
    document.getElementById('nav-highlights')?.classList.add('active');
    navigate('highlights');
  });

  // ── Initial load ──────────────────────────────────────────────────────────
  await Sidebar.load();
  navigate('highlights');

  // ── SignalR ───────────────────────────────────────────────────────────────
  const connection = new signalR.HubConnectionBuilder()
    .withUrl('/hubs/thermal')
    .withAutomaticReconnect([0, 2000, 5000, 15000, 30000])
    .configureLogging(signalR.LogLevel.Warning)
    .build();

  const liveIndicator = document.getElementById('live-indicator');
  const liveDot = liveIndicator?.querySelector('.live-dot');
  const liveLabel = liveIndicator?.querySelector('.live-label');

  connection.onreconnecting(() => {
    if (liveDot)  liveDot.style.background  = 'var(--warning)';
    if (liveLabel) liveLabel.style.color    = 'var(--warning)';
    if (liveLabel) liveLabel.textContent    = 'Yeniden bağlanıyor…';
  });
  connection.onreconnected(() => {
    if (liveDot)  liveDot.style.background  = '';
    if (liveLabel) liveLabel.style.color    = '';
    if (liveLabel) liveLabel.textContent    = 'Canlı';
  });
  connection.onclose(() => {
    if (liveDot)  liveDot.style.background  = 'var(--muted-fg)';
    if (liveLabel) liveLabel.style.color    = 'var(--muted-fg)';
    if (liveLabel) liveLabel.textContent    = 'Bağlı değil';
  });

  // ── Event handlers ────────────────────────────────────────────────────────
  connection.on('NewRecord', record => {
    console.log('[SignalR] NewRecord:', record.machine, record.zone, record.maxTemp + '°C');

    // Push to current page
    if (currentPage === 'highlights' && record.severity > 0) {
      HighlightsPage.prependCard(record);
    }
    if (currentPage === 'zone-detail') {
      ZoneDetailPage.onNewRecord(record);
    }
  });

  connection.on('HighlightsUpdated', records => {
    if (currentPage === 'highlights') {
      HighlightsPage.updateStats(records);
    }
  });

  connection.on('HierarchyChanged', () => {
    Sidebar.reload();
  });

  // ── Start connection ──────────────────────────────────────────────────────
  try {
    await connection.start();
    console.log('[SignalR] Connected to ThermalHub');
  } catch (e) {
    console.warn('[SignalR] Initial connection failed, retrying automatically…', e);
  }
})();
