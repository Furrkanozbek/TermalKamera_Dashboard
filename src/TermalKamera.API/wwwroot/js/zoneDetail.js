// ── zoneDetail.js — Zone detail page ─────────────────────────────────────────
window.ZoneDetailPage = (() => {
  'use strict';

  const container = document.getElementById('page-zone-detail');

  // Exposed state for other modules
  let currentParams = null;
  let allRecords    = [];
  let chart         = null;
  let selectedDate  = null;
  let timeRange     = Number(localStorage.getItem('zd-range') || 30); // days

  // ── Public: Render ─────────────────────────────────────────────────────────
  async function render(params) {
    currentParams = params;
    selectedDate  = null;
    container.innerHTML = skeletonHTML();

    try {
      const res = await fetch(
        `/api/thermalrecords?machine=${enc(params.machine)}&equipment=${enc(params.equipment)}&zone=${enc(params.zone)}`
      );
      allRecords = await res.json();
    } catch {
      container.innerHTML = `<div class="empty-state"><div class="empty-state-icon">⚠️</div>Veriler yüklenemedi.</div>`;
      return;
    }

    buildPage(params);
  }

  // ── Build page DOM ─────────────────────────────────────────────────────────
  function buildPage(params) {
    container.innerHTML = `
      <div class="page-header zone-page-header">
        <div>
          <h1 class="page-title">${escHtml(params.zone)}</h1>
          <p class="page-subtitle">${escHtml(params.machine)} › ${escHtml(params.equipment)}</p>
        </div>
      </div>

      <!-- Chart card -->
      <div class="chart-card">
        <div class="chart-card-header">
          <span class="chart-card-title">Sıcaklık Geçmişi</span>
          <div class="chart-range-btns" id="range-btns">
            ${[30, 90, 180, 365].map(d => `
              <button class="range-btn${d === timeRange ? ' active' : ''}" data-days="${d}">
                ${d === 30 ? '30G' : d === 90 ? '3A' : d === 180 ? '6A' : '1Y'}
              </button>`).join('')}
          </div>
        </div>
        <div class="chart-wrap">
          <canvas id="zone-chart" aria-label="Sıcaklık grafiği"></canvas>
        </div>
      </div>

      <!-- Date picker -->
      <div class="date-picker-row">
        <label class="field-label" for="zone-date-picker">📅 Tarih Seçin:</label>
        <input type="date" id="zone-date-picker" class="field-date" />
        <button class="btn-ghost" id="date-clear-btn" style="display:none">× Temizle</button>
      </div>

      <!-- Record gallery -->
      <div class="record-gallery" id="record-gallery"></div>
    `;

    // Wire range buttons
    container.querySelectorAll('.range-btn').forEach(btn => {
      btn.addEventListener('click', () => {
        timeRange = Number(btn.dataset.days);
        localStorage.setItem('zd-range', timeRange);
        container.querySelectorAll('.range-btn').forEach(b => b.classList.toggle('active', b === btn));
        drawChart();
      });
    });

    // Wire date picker
    const datePicker = document.getElementById('zone-date-picker');
    const clearBtn   = document.getElementById('date-clear-btn');

    datePicker.addEventListener('change', () => {
      selectedDate = datePicker.value ? new Date(datePicker.value) : null;
      clearBtn.style.display = selectedDate ? '' : 'none';
      renderGallery();
    });
    clearBtn.addEventListener('click', () => {
      datePicker.value = '';
      selectedDate = null;
      clearBtn.style.display = 'none';
      renderGallery();
    });

    drawChart();
    renderGallery();
  }

  // ── Chart ──────────────────────────────────────────────────────────────────
  function drawChart() {
    if (chart) { chart.destroy(); chart = null; }
    const canvas = document.getElementById('zone-chart');
    if (!canvas) return;

    // Filter by time range
    const cutoff = new Date();
    cutoff.setDate(cutoff.getDate() - timeRange);
    const filtered = allRecords.filter(r => new Date(r.capturedAt) >= cutoff);

    // Group by day
    const dayMap = new Map();
    filtered.forEach(r => {
      const day = new Date(r.capturedAt).toLocaleDateString('tr-TR', { day: '2-digit', month: '2-digit', year: 'numeric' });
      if (!dayMap.has(day)) dayMap.set(day, { maxTemps: [], minTemps: [], records: [] });
      const entry = dayMap.get(day);
      entry.maxTemps.push(r.maxTemp);
      entry.minTemps.push(r.minTemp);
      entry.records.push(r);
    });

    const labels   = [...dayMap.keys()];
    const maxData  = labels.map(d => Math.max(...dayMap.get(d).maxTemps));
    const minData  = labels.map(d => Math.min(...dayMap.get(d).minTemps));

    const isDark = document.documentElement.getAttribute('data-theme') !== 'light';
    const gridColor  = isDark ? 'rgba(255,255,255,0.06)' : 'rgba(0,0,0,0.06)';
    const tickColor  = isDark ? '#8b949e' : '#6e7781';
    const tooltipBg  = isDark ? '#161b22' : '#ffffff';
    const tooltipFg  = isDark ? '#e6edf3' : '#1c2128';

    chart = new Chart(canvas, {
      type: 'line',
      data: {
        labels,
        datasets: [
          {
            label: 'Maks. °C',
            data: maxData,
            borderColor: '#f97316',
            backgroundColor: 'rgba(249,115,22,0.12)',
            fill: true,
            tension: 0.35,
            pointRadius: 4,
            pointHoverRadius: 7,
            pointBackgroundColor: '#f97316',
            borderWidth: 2,
          },
          {
            label: 'Min. °C',
            data: minData,
            borderColor: '#38bdf8',
            backgroundColor: 'rgba(56,189,248,0.07)',
            fill: true,
            tension: 0.35,
            pointRadius: 4,
            pointHoverRadius: 7,
            pointBackgroundColor: '#38bdf8',
            borderWidth: 2,
          }
        ]
      },
      options: {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: 'index', intersect: false },
        onClick: (evt, elements) => {
          if (!elements.length) return;
          const idx = elements[0].index;
          const dayLabel = labels[idx];
          // Convert dd.mm.yyyy to yyyy-mm-dd
          const [dd, mm, yyyy] = dayLabel.split('.');
          const isoDate = `${yyyy}-${mm}-${dd}`;
          const picker = document.getElementById('zone-date-picker');
          if (picker) picker.value = isoDate;
          selectedDate = new Date(isoDate);
          document.getElementById('date-clear-btn').style.display = '';
          renderGallery();
        },
        plugins: {
          legend: {
            labels: { color: tickColor, font: { family: 'DM Sans', size: 12 }, boxWidth: 14 }
          },
          tooltip: {
            backgroundColor: tooltipBg,
            titleColor: tooltipFg,
            bodyColor: tickColor,
            borderColor: gridColor,
            borderWidth: 1,
            padding: 12,
            callbacks: {
              afterBody: ctx => {
                const day = ctx[0].label;
                const entry = dayMap.get(day);
                return entry ? [`Ölçüm sayısı: ${entry.records.length}`] : [];
              }
            }
          }
        },
        scales: {
          x: {
            ticks: { color: tickColor, font: { size: 11 }, maxRotation: 45 },
            grid:  { color: gridColor }
          },
          y: {
            ticks: { color: tickColor, callback: v => v + '°C' },
            grid:  { color: gridColor }
          }
        }
      }
    });
  }

  // ── Gallery ────────────────────────────────────────────────────────────────
  function renderGallery() {
    const gallery = document.getElementById('record-gallery');
    if (!gallery) return;

    let records = [...allRecords];
    if (selectedDate) {
      records = records.filter(r => {
        const d = new Date(r.capturedAt);
        return d.getFullYear() === selectedDate.getFullYear() &&
               d.getMonth()   === selectedDate.getMonth() &&
               d.getDate()    === selectedDate.getDate();
      });
    }

    if (records.length === 0) {
      gallery.innerHTML = `<div class="empty-state"><div class="empty-state-icon">📭</div>${
        selectedDate
          ? `${selectedDate.toLocaleDateString('tr-TR')} tarihinde ölçüm bulunamadı.`
          : 'Bu bölge için henüz kayıt yok.'
      }</div>`;
      return;
    }

    gallery.innerHTML = records.map(r => {
      const sevClass = r.severity === 2 ? 'critical' : r.severity === 1 ? 'warning' : '';
      const dateStr  = new Date(r.capturedAt).toLocaleString('tr-TR', {
        day: '2-digit', month: '2-digit', year: 'numeric', hour: '2-digit', minute: '2-digit'
      });
      const imgSrc = r.imagePath
        ? `/api/thermalrecords/image?path=${encodeURIComponent(r.imagePath)}`
        : null;

      return `
        <div class="record-card${sevClass ? ' ' + sevClass : ''}" data-id="${r.id}" tabindex="0"
             role="button" aria-label="${escHtml(r.displayName)}, ${r.maxTemp.toFixed(0)}°C">
          <div class="record-thumb">
            ${imgSrc
              ? `<img src="${imgSrc}" alt="Termal" loading="lazy" />`
              : `<div class="record-thumb-placeholder">🌡</div>`}
            ${sevClass ? `<span class="record-sev-badge ${sevClass}">${r.severity === 2 ? 'KRİTİK' : 'UYARI'}</span>` : ''}
          </div>
          <div class="record-info">
            <div class="record-name">${escHtml(r.displayName)}</div>
            <div class="record-temp"><span class="temp-max">${r.maxTemp.toFixed(1)}°C</span> / <span class="temp-min">${r.minTemp.toFixed(1)}°C</span></div>
            <div class="record-date">${dateStr}</div>
          </div>
          <button class="record-delete-btn" data-id="${r.id}" aria-label="Kaydı sil" title="Sil">
            <svg viewBox="0 0 14 14" fill="none" aria-hidden="true">
              <path d="M2.5 4h9M5.5 4V2.5h3V4M6 6.5v4M8 6.5v4" stroke="currentColor" stroke-width="1.3" stroke-linecap="round"/>
            </svg>
          </button>
        </div>`;
    }).join('');

    // Card click → lightbox
    gallery.querySelectorAll('.record-card').forEach(card => {
      card.addEventListener('click', e => {
        if (e.target.closest('.record-delete-btn')) return;
        const id = Number(card.dataset.id);
        const r  = allRecords.find(x => x.id === id);
        if (r) openLightbox(r);
      });
      card.addEventListener('keydown', e => {
        if ((e.key === 'Enter' || e.key === ' ') && !e.target.closest('.record-delete-btn')) {
          const id = Number(card.dataset.id);
          const r  = allRecords.find(x => x.id === id);
          if (r) openLightbox(r);
        }
      });
    });

    // Delete buttons
    gallery.querySelectorAll('.record-delete-btn').forEach(btn => {
      btn.addEventListener('click', e => {
        e.stopPropagation();
        deleteRecord(Number(btn.dataset.id));
      });
    });
  }

  // ── Delete record ──────────────────────────────────────────────────────────
  async function deleteRecord(id) {
    const r = allRecords.find(x => x.id === id);
    if (!r) return;

    const confirmed = await window.ConfirmDialog?.show(
      'Kaydı Sil',
      `"${r.displayName}" kaydı ve fiziksel dosyaları kalıcı olarak silinecek. Emin misiniz?`
    );
    if (!confirmed) return;

    try {
      const res = await fetch(`/api/thermalrecords/${id}`, { method: 'DELETE' });
      if (!res.ok) throw new Error(await res.text());
      allRecords = allRecords.filter(x => x.id !== id);
      drawChart();
      renderGallery();
    } catch (e) {
      alert(`Hata: ${e.message}`);
    }
  }

  // ── Lightbox ───────────────────────────────────────────────────────────────
  function openLightbox(r) {
    const overlay     = document.getElementById('lightbox-overlay');
    const img         = document.getElementById('lightbox-img');
    const placeholder = document.getElementById('lightbox-placeholder');
    const nameEl      = document.getElementById('lightbox-name');
    const maxEl       = document.getElementById('lightbox-max');
    const minEl       = document.getElementById('lightbox-min');
    const dateEl      = document.getElementById('lightbox-date');
    const pathEl      = document.getElementById('lightbox-path');

    nameEl.textContent = r.displayName;
    maxEl.textContent  = r.maxTemp.toFixed(1) + '°C';
    minEl.textContent  = r.minTemp.toFixed(1) + '°C';
    dateEl.textContent = new Date(r.capturedAt).toLocaleString('tr-TR', {
      day: '2-digit', month: 'long', year: 'numeric', hour: '2-digit', minute: '2-digit'
    });
    pathEl.textContent = `${r.machine} › ${r.equipment} › ${r.zone}`;

    if (r.imagePath) {
      img.src = `/api/thermalrecords/image?path=${encodeURIComponent(r.imagePath)}`;
      img.classList.remove('hidden');
      placeholder.classList.add('hidden');
    } else {
      img.src = '';
      img.classList.add('hidden');
      placeholder.classList.remove('hidden');
    }

    overlay.classList.remove('hidden');
    document.getElementById('lightbox-close')?.focus();
  }

  function closeLightbox() {
    document.getElementById('lightbox-overlay')?.classList.add('hidden');
  }

  // Lightbox close events
  document.getElementById('lightbox-close')?.addEventListener('click', closeLightbox);
  document.getElementById('lightbox-overlay')?.addEventListener('click', e => {
    if (e.target === document.getElementById('lightbox-overlay')) closeLightbox();
  });
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape') closeLightbox();
  });

  // ── Real-time: new record pushed via SignalR ───────────────────────────────
  function onNewRecord(record) {
    if (!currentParams) return;
    if (record.machine   !== currentParams.machine   ||
        record.equipment !== currentParams.equipment ||
        record.zone      !== currentParams.zone) return;

    allRecords.push(record);
    drawChart();
    renderGallery();
  }

  // ── Helpers ────────────────────────────────────────────────────────────────
  function enc(s)     { return encodeURIComponent(s); }
  function escHtml(s) { return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;'); }

  function skeletonHTML() {
    return `
      <div class="page-header">
        <div class="skeleton-line w-60" style="height:24px;margin-bottom:8px"></div>
        <div class="skeleton-line w-40" style="height:14px"></div>
      </div>
      <div class="chart-card" style="height:260px">
        <div class="skeleton-line" style="height:100%;border-radius:8px"></div>
      </div>`;
  }

  return { render, onNewRecord, get currentParams() { return currentParams; } };
})();
