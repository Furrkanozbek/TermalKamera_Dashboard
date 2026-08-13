// ── highlights.js — Öne Çıkanlar page ────────────────────────────────────────
window.HighlightsPage = (() => {
  const container = document.getElementById('page-highlights');

  async function render() {
    container.innerHTML = loadingHTML();
    try {
      const res  = await fetch('/api/thermalrecords/highlights?topN=30');
      const data = await res.json();
      renderData(data);
    } catch {
      container.innerHTML = `<div class="empty-state"><div class="empty-state-icon">⚠️</div>Veriler yüklenemedi. API çalışıyor mu?</div>`;
    }
  }

  function renderData(records) {
    const critical = records.filter(r => r.severity === 2).length;
    const warning  = records.filter(r => r.severity === 1).length;
    const total    = records.length;

    container.innerHTML = `
      <div class="page-header">
        <h1 class="page-title">Öne Çıkanlar</h1>
        <p class="page-subtitle">Fabrika genelinde yüksek sıcaklık uyarıları</p>
      </div>
      <div class="stat-cards" id="stat-cards">
        ${statCard(critical, 'Kritik',  'critical')}
        ${statCard(warning,  'Uyarı',   'warning')}
        ${statCard(total,    'İzlenen', 'info')}
      </div>
      <div class="alert-list" id="alert-list">
        ${records.length === 0
          ? `<div class="empty-state"><div class="empty-state-icon">🌡️</div>Henüz ölçüm verisi yok. PDF dosyalarını bölge klasörlerine ekleyin.</div>`
          : records.map(alertCard).join('')
        }
      </div>
    `;

    // Attach click handlers
    container.querySelectorAll('.alert-card').forEach(card => {
      card.addEventListener('click', () => {
        const { machine, equipment, zone } = card.dataset;
        document.querySelectorAll('.tree-zone').forEach(z => z.classList.remove('active'));
        document.getElementById('nav-highlights')?.classList.remove('active');
        window.Router?.navigate('zone-detail', { machine, equipment, zone });
      });
    });
  }

  function prependCard(record) {
    const list = document.getElementById('alert-list');
    if (!list) return;

    // Remove empty state if present
    const empty = list.querySelector('.empty-state');
    if (empty) empty.remove();

    // Prepend new card
    const div = document.createElement('div');
    div.innerHTML = alertCard(record);
    const card = div.firstElementChild;
    card.classList.add('new-record-flash');
    list.insertBefore(card, list.firstChild);

    card.addEventListener('click', () => {
      window.Router?.navigate('zone-detail', {
        machine: record.machine, equipment: record.equipment, zone: record.zone
      });
    });
  }

  function updateStats(records) {
    const critical = records.filter(r => r.severity === 2).length;
    const warning  = records.filter(r => r.severity === 1).length;
    const total    = records.length;
    const sc = document.getElementById('stat-cards');
    if (sc) sc.innerHTML =
      statCard(critical, 'Kritik',  'critical') +
      statCard(warning,  'Uyarı',   'warning')  +
      statCard(total,    'İzlenen', 'info');
  }

  function statCard(num, label, type) {
    return `
      <div class="stat-card stat-card-${type}" role="region" aria-label="${label}: ${num}">
        <div class="stat-number stat-number-${type}">${num}</div>
        <div class="stat-label">${label}</div>
      </div>`;
  }

  function alertCard(r) {
    const sevClass  = r.severity === 2 ? 'critical' : 'warning';
    const sevLabel  = r.severity === 2 ? 'KRİTİK'  : 'UYARI';
    const tempClass = r.severity === 2 ? 'critical' : 'warning';
    const imgHtml   = r.imagePath
      ? `<img src="/api/thermalrecords/image?path=${encodeURIComponent(r.imagePath)}" alt="Termal görüntü" loading="lazy" />`
      : `<div class="alert-thumb-placeholder" aria-hidden="true">🌡</div>`;

    const date = r.capturedAt
      ? new Date(r.capturedAt).toLocaleDateString('tr-TR', { day:'2-digit', month:'2-digit', year:'numeric', hour:'2-digit', minute:'2-digit' })
      : '';

    return `
      <div class="alert-card ${sevClass}" role="article"
           data-machine="${escHtml(r.machine)}"
           data-equipment="${escHtml(r.equipment)}"
           data-zone="${escHtml(r.zone)}"
           tabindex="0"
           aria-label="${escHtml(r.machine)} — ${r.maxTemp}°C">
        <div class="alert-thumb" aria-hidden="true">${imgHtml}</div>
        <div class="alert-info">
          <div class="alert-severity-row">
            <svg class="severity-icon" viewBox="0 0 9 9" aria-hidden="true">
              <circle cx="4.5" cy="4.5" r="4.5" fill="${sevClass === 'critical' ? 'var(--critical)' : 'var(--warning)'}"/>
            </svg>
            <span class="severity-label ${sevClass}">${sevLabel}</span>
          </div>
          <div class="alert-machine">${escHtml(r.machine)}</div>
          <div class="alert-path">${escHtml(r.equipment)} › ${escHtml(r.zone)}</div>
          <div class="alert-temps">
            <div class="alert-temp-block">
              <span class="alert-temp-value temp-max ${tempClass}">${r.maxTemp.toFixed(0)}°C</span>
              <span class="alert-temp-unit">Max</span>
            </div>
            <div class="alert-temp-block">
              <span class="alert-temp-value temp-min">${r.minTemp.toFixed(0)}°C</span>
              <span class="alert-temp-unit">Min</span>
            </div>
            <div style="flex:1;display:flex;align-items:flex-end;justify-content:flex-end">
              <div class="alert-timestamp">
                <svg class="alert-arrow" viewBox="0 0 12 12" fill="none" aria-hidden="true">
                  <circle cx="6" cy="6" r="5" stroke="currentColor" stroke-width="1.2"/>
                  <path d="M4 6h4M6 4l2 2-2 2" stroke="currentColor" stroke-width="1" stroke-linecap="round"/>
                </svg>
                ${date}
              </div>
            </div>
          </div>
        </div>
      </div>`;
  }

  function escHtml(s) {
    return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
  }

  function loadingHTML() {
    return `
      <div class="page-header">
        <div class="skeleton-line w-80" style="height:24px;margin-bottom:8px"></div>
        <div class="skeleton-line w-60" style="height:14px"></div>
      </div>
      <div class="stat-cards">
        ${[1,2,3].map(() => `<div class="stat-card stat-card-critical"><div class="skeleton-line w-60" style="height:28px;margin-bottom:8px"></div><div class="skeleton-line w-80" style="height:12px"></div></div>`).join('')}
      </div>`;
  }

  return { render, prependCard, updateStats };
})();
