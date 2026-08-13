// ── modal.js — Hierarchy creation modal (multi-chip input) ───────────────────
window.HierarchyModal = (() => {
  'use strict';

  const overlay      = document.getElementById('modal-overlay');
  const btnClose     = document.getElementById('modal-close');
  const btnBack      = document.getElementById('modal-back');
  const btnNext      = document.getElementById('modal-next');
  const errorEl      = document.getElementById('modal-error');

  // Steps
  const stepLevel        = document.getElementById('modal-step-level');
  const stepMachine      = document.getElementById('modal-step-machine');
  const stepEquipSel     = document.getElementById('modal-step-equipment-select');
  const stepItems        = document.getElementById('modal-step-items');
  const itemsLabel       = document.getElementById('items-label');
  const itemInput        = document.getElementById('item-input');
  const btnAddItem       = document.getElementById('btn-add-item');
  const itemChips        = document.getElementById('item-chips');
  const machineSelect    = document.getElementById('machine-select');
  const equipmentSelect  = document.getElementById('equipment-select');

  let step = 0;
  let selectedLevel = 'machine';
  let items = [];
  let hierarchy = [];

  // ── Open / Close ───────────────────────────────────────────────────────────
  async function open() {
    reset();
    overlay.classList.remove('hidden');
    try {
      const res = await fetch('/api/hierarchy');
      hierarchy = await res.json();
    } catch { hierarchy = []; }
    goToStep(0);
  }

  function close() {
    overlay.classList.add('hidden');
    reset();
  }

  function reset() {
    step = 0; items = [];
    itemChips.innerHTML = '';
    itemInput.value = '';
    showError('');
    [stepLevel, stepMachine, stepEquipSel, stepItems].forEach(s => s.classList.add('hidden'));
  }

  btnClose.addEventListener('click', close);
  overlay.addEventListener('click', e => { if (e.target === overlay) close(); });
  document.addEventListener('keydown', e => { if (e.key === 'Escape' && !overlay.classList.contains('hidden')) close(); });

  // ── Navigation ─────────────────────────────────────────────────────────────
  btnNext.addEventListener('click', () => {
    clearError();
    if (!validateStep()) return;

    if (step === 0) {
      selectedLevel = document.querySelector('input[name="creation-level"]:checked')?.value || 'machine';
      if (selectedLevel === 'machine') {
        prepareItemsStep('Makine İsimleri', 'Makine adı (örn: TRAFILA 10)');
        goToStep(3);
      } else {
        populateMachineSelect();
        goToStep(1);
      }
    } else if (step === 1) {
      if (selectedLevel === 'equipment') {
        prepareItemsStep('Ekipman İsimleri', 'Ekipman adı (örn: TERMOREGULASYON)');
        goToStep(3);
      } else {
        populateEquipmentSelect();
        goToStep(2);
      }
    } else if (step === 2) {
      prepareItemsStep('Isı Bölgesi İsimleri', 'Bölge adı (örn: BÖLGE A)');
      goToStep(3);
    } else if (step === 3) {
      submit();
    }
  });

  btnBack.addEventListener('click', () => {
    clearError();
    if (step === 3) {
      if (selectedLevel === 'machine')    goToStep(0);
      else if (selectedLevel === 'equipment') goToStep(1);
      else goToStep(2);
    } else if (step === 2) goToStep(1);
    else if (step === 1) goToStep(0);
  });

  function goToStep(s) {
    step = s;
    [stepLevel, stepMachine, stepEquipSel, stepItems].forEach(el => el.classList.add('hidden'));
    btnBack.disabled = step === 0;
    btnNext.textContent = step === 3 ? 'Oluştur ✓' : 'İleri →';

    if (s === 0) {
      stepLevel.classList.remove('hidden');
      if (!document.querySelector('input[name="creation-level"]:checked'))
        document.getElementById('level-machine').checked = true;
    }
    if (s === 1) stepMachine.classList.remove('hidden');
    if (s === 2) stepEquipSel.classList.remove('hidden');
    if (s === 3) { stepItems.classList.remove('hidden'); setTimeout(() => itemInput.focus(), 50); }
  }

  // ── Selects ────────────────────────────────────────────────────────────────
  function populateMachineSelect() {
    machineSelect.innerHTML = hierarchy.length === 0
      ? '<option value="">— Makine yok —</option>'
      : hierarchy.map(m => `<option value="${esc(m.name)}">${esc(m.name)}</option>`).join('');
  }

  function populateEquipmentSelect() {
    const machine = machineSelect.value;
    const node = hierarchy.find(m => m.name === machine);
    const equips = node ? node.children : [];
    equipmentSelect.innerHTML = equips.length === 0
      ? '<option value="">— Bu makinede ekipman yok —</option>'
      : equips.map(e => `<option value="${esc(e.name)}">${esc(e.name)}</option>`).join('');
  }

  // ── Chip input ─────────────────────────────────────────────────────────────
  function prepareItemsStep(label, placeholder) {
    itemsLabel.innerHTML = `${label} <small>(birden fazla ekleyebilirsiniz)</small>`;
    itemInput.placeholder = placeholder;
    items = [];
    itemChips.innerHTML = '';
  }

  btnAddItem.addEventListener('click', addChip);
  itemInput.addEventListener('keydown', e => { if (e.key === 'Enter') { e.preventDefault(); addChip(); } });

  function addChip() {
    const val = itemInput.value.trim();
    if (!val || items.includes(val)) { itemInput.value = ''; return; }
    items.push(val);
    renderChips();
    itemInput.value = '';
    itemInput.focus();
  }

  function removeItem(name) { items = items.filter(i => i !== name); renderChips(); }

  function renderChips() {
    itemChips.innerHTML = items.map(v => `
      <div class="zone-chip">
        <span>${esc(v)}</span>
        <span class="chip-remove" data-val="${esc(v)}" role="button" tabindex="0" aria-label="${esc(v)} kaldır">&times;</span>
      </div>`).join('');
    itemChips.querySelectorAll('.chip-remove').forEach(btn => {
      btn.addEventListener('click',   () => removeItem(btn.dataset.val));
      btn.addEventListener('keydown', e => { if (e.key === 'Enter') removeItem(btn.dataset.val); });
    });
  }

  // ── Validation ─────────────────────────────────────────────────────────────
  function validateStep() {
    if (step === 0 && !document.querySelector('input[name="creation-level"]:checked'))
      return showError('Lütfen bir seviye seçin.');
    if (step === 1 && !machineSelect.value)
      return showError('Lütfen bir makine seçin.');
    if (step === 2 && !equipmentSelect.value)
      return showError('Lütfen bir ekipman seçin.');
    if (step === 3 && items.length === 0)
      return showError('En az bir isim ekleyin.');
    return true;
  }

  // ── Submit ─────────────────────────────────────────────────────────────────
  async function submit() {
    clearError();
    btnNext.disabled = true;
    btnNext.textContent = 'Oluşturuluyor…';

    const body = { level: selectedLevel };

    if (selectedLevel === 'machine') {
      body.newMachines = items;
    } else if (selectedLevel === 'equipment') {
      body.existingMachine = machineSelect.value;
      body.newEquipments   = items;
    } else {
      body.existingMachine   = machineSelect.value;
      body.existingEquipment = equipmentSelect.value;
      body.zones             = items;
    }

    try {
      const res = await fetch('/api/hierarchy', {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify(body)
      });
      if (!res.ok) throw new Error(await res.text() || `HTTP ${res.status}`);
      close();
      Sidebar.reload();
    } catch (e) {
      showError(`Hata: ${e.message}`);
    } finally {
      btnNext.disabled = false;
      btnNext.textContent = 'Oluştur ✓';
    }
  }

  // ── Helpers ────────────────────────────────────────────────────────────────
  function showError(msg) { errorEl.textContent = msg; errorEl.classList.toggle('hidden', !msg); return false; }
  function clearError()  { showError(''); }
  function esc(s) { return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;'); }

  return { open };
})();
