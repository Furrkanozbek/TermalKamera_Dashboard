// ── pdfModal.js — PDF upload modal ────────────────────────────────────────────
window.PdfModal = (() => {
  'use strict';

  const overlay       = document.getElementById('pdf-modal-overlay');
  const btnClose      = document.getElementById('pdf-modal-close');
  const btnCancel     = document.getElementById('pdf-modal-cancel');
  const btnSubmit     = document.getElementById('pdf-modal-submit');
  const errorEl       = document.getElementById('pdf-modal-error');
  const machineSelect = document.getElementById('pdf-machine-select');
  const equipSelect   = document.getElementById('pdf-equipment-select');
  const zoneSelect    = document.getElementById('pdf-zone-select');
  const fileInput     = document.getElementById('pdf-file-input');
  const dropArea      = document.getElementById('pdf-drop-area');
  const fileList      = document.getElementById('pdf-file-list');

  let selectedFiles = [];
  let hierarchy = [];

  // ── Open / Close ───────────────────────────────────────────────────────────
  async function open() {
    resetForm();
    overlay.classList.remove('hidden');
    try {
      const res = await fetch('/api/hierarchy');
      hierarchy = await res.json();
      populateMachines();
    } catch {
      showError('Hiyerarşi yüklenemedi.');
    }
  }

  function close() {
    overlay.classList.add('hidden');
    resetForm();
  }

  function resetForm() {
    selectedFiles = [];
    fileInput.value = '';
    fileList.innerHTML = '';
    showError('');
    machineSelect.innerHTML  = '<option value="">— Seçin —</option>';
    equipSelect.innerHTML    = '<option value="">— Önce makine seçin —</option>';
    zoneSelect.innerHTML     = '<option value="">— Önce ekipman seçin —</option>';
  }

  btnClose.addEventListener('click',  close);
  btnCancel.addEventListener('click', close);
  overlay.addEventListener('click', e => { if (e.target === overlay) close(); });
  document.addEventListener('keydown', e => {
    if (e.key === 'Escape' && !overlay.classList.contains('hidden')) close();
  });

  // ── Cascading selects ──────────────────────────────────────────────────────
  function populateMachines() {
    machineSelect.innerHTML = '<option value="">— Makine seçin —</option>'
      + hierarchy.map(m => `<option value="${esc(m.name)}">${esc(m.name)}</option>`).join('');
  }

  machineSelect.addEventListener('change', () => {
    const node = hierarchy.find(m => m.name === machineSelect.value);
    const equips = node ? node.children : [];
    equipSelect.innerHTML = '<option value="">— Ekipman seçin —</option>'
      + equips.map(e => `<option value="${esc(e.name)}">${esc(e.name)}</option>`).join('');
    zoneSelect.innerHTML = '<option value="">— Önce ekipman seçin —</option>';
  });

  equipSelect.addEventListener('change', () => {
    const machineNode = hierarchy.find(m => m.name === machineSelect.value);
    const equipNode   = machineNode?.children.find(e => e.name === equipSelect.value);
    const zones = equipNode ? equipNode.children : [];
    zoneSelect.innerHTML = '<option value="">— Bölge seçin —</option>'
      + zones.map(z => `<option value="${esc(z.name)}">${esc(z.name)}</option>`).join('');
  });

  // ── File drag & drop ───────────────────────────────────────────────────────
  dropArea.addEventListener('click', () => fileInput.click());

  dropArea.addEventListener('dragover', e => {
    e.preventDefault();
    dropArea.classList.add('drag-over');
  });
  dropArea.addEventListener('dragleave', () => dropArea.classList.remove('drag-over'));
  dropArea.addEventListener('drop', e => {
    e.preventDefault();
    dropArea.classList.remove('drag-over');
    handleFiles([...e.dataTransfer.files]);
  });

  fileInput.addEventListener('change', () => handleFiles([...fileInput.files]));

  function handleFiles(files) {
    const pdfs = files.filter(f => f.name.toLowerCase().endsWith('.pdf'));
    selectedFiles = [...selectedFiles, ...pdfs];
    renderFileList();
  }

  function renderFileList() {
    fileList.innerHTML = selectedFiles.map((f, i) => `
      <div class="pdf-file-item">
        <svg viewBox="0 0 16 16" fill="none" aria-hidden="true" class="pdf-icon">
          <rect x="2" y="1" width="10" height="13" rx="1.5" stroke="currentColor" stroke-width="1.3"/>
          <path d="M5 5h6M5 8h4" stroke="currentColor" stroke-width="1.2" stroke-linecap="round" opacity=".6"/>
          <path d="M9 1v3.5a.5.5 0 0 0 .5.5H12" stroke="currentColor" stroke-width="1.2" stroke-linejoin="round" opacity=".5"/>
        </svg>
        <span class="pdf-file-name">${esc(f.name)}</span>
        <button class="pdf-file-remove" data-idx="${i}" aria-label="${esc(f.name)} kaldır">&times;</button>
      </div>`).join('');

    fileList.querySelectorAll('.pdf-file-remove').forEach(btn => {
      btn.addEventListener('click', () => {
        selectedFiles.splice(Number(btn.dataset.idx), 1);
        renderFileList();
      });
    });
  }

  // ── Submit ─────────────────────────────────────────────────────────────────
  btnSubmit.addEventListener('click', async () => {
    clearError();
    const machine   = machineSelect.value;
    const equipment = equipSelect.value;
    const zone      = zoneSelect.value;

    if (!machine)             return showError('Lütfen bir makine seçin.');
    if (!equipment)           return showError('Lütfen bir ekipman seçin.');
    if (!zone)                return showError('Lütfen bir bölge seçin.');
    if (selectedFiles.length === 0) return showError('Lütfen en az bir PDF seçin.');

    btnSubmit.disabled = true;
    btnSubmit.textContent = 'Yükleniyor…';

    const formData = new FormData();
    formData.append('machine',   machine);
    formData.append('equipment', equipment);
    formData.append('zone',      zone);
    selectedFiles.forEach(f => formData.append('files', f));

    try {
      const res = await fetch('/api/thermalrecords/upload', { method: 'POST', body: formData });
      if (!res.ok) throw new Error(await res.text() || `HTTP ${res.status}`);
      close();
      // If zone detail is active, refresh
      if (window.ZoneDetailPage?.currentParams?.zone === zone) {
        window.ZoneDetailPage.render(window.ZoneDetailPage.currentParams);
      }
    } catch (e) {
      showError(`Hata: ${e.message}`);
    } finally {
      btnSubmit.disabled = false;
      btnSubmit.textContent = 'Yükle & İşle';
    }
  });

  // ── Helpers ────────────────────────────────────────────────────────────────
  function showError(msg) { errorEl.textContent = msg; errorEl.classList.toggle('hidden', !msg); return false; }
  function clearError()  { showError(''); }
  function esc(s) { return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;'); }

  return { open };
})();
