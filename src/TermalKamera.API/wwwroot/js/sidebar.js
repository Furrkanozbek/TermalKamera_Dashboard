// ── sidebar.js — Accordion tree with hover CRUD actions ───────────────────────
window.Sidebar = (() => {
  'use strict';

  const treeEl = document.getElementById('sidebar-tree');

  async function load() {
    try {
      const res   = await fetch('/api/hierarchy');
      const nodes = await res.json();
      render(nodes);
    } catch {
      treeEl.innerHTML = '<div style="padding:12px 16px;color:var(--muted-fg);font-size:11px;">Hiyerarşi yüklenemedi.</div>';
    }
  }

  function render(machines) {
    if (!machines || machines.length === 0) {
      treeEl.innerHTML = '<div style="padding:12px 16px;color:var(--muted-fg);font-size:11px;">Henüz makine yok.</div>';
      return;
    }
    treeEl.innerHTML = '';
    machines.forEach(m => treeEl.appendChild(buildMachine(m)));
  }

  // ── Machine ────────────────────────────────────────────────────────────────
  function buildMachine(machine) {
    const wrapper = document.createElement('div');
    wrapper.className = 'tree-machine';

    const header = document.createElement('div');
    header.className = 'tree-machine-header';
    header.innerHTML = `
      <button class="tree-toggle-btn" aria-expanded="false">
        <span class="tree-chevron">
          <svg viewBox="0 0 12 12" fill="none"><path d="M4 2l4 4-4 4" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>
        </span>
        <svg class="tree-machine-icon" viewBox="0 0 13 13" fill="none">
          <rect x="1" y="1" width="11" height="11" rx="2" stroke="currentColor" stroke-width="1.5"/>
          <rect x="4" y="4" width="5" height="5" rx="1" fill="currentColor" opacity=".4"/>
        </svg>
        <span class="tree-machine-name">${escHtml(machine.name)}</span>
      </button>
      <div class="tree-actions">
        <button class="tree-action-btn rename-btn" title="Yeniden adlandır" aria-label="${escHtml(machine.name)} yeniden adlandır">
          <svg viewBox="0 0 14 14" fill="none"><path d="M9.5 2.5l2 2L5 11H3V9l6.5-6.5z" stroke="currentColor" stroke-width="1.3" stroke-linejoin="round"/></svg>
        </button>
        <button class="tree-action-btn delete-btn" title="Sil" aria-label="${escHtml(machine.name)} sil">
          <svg viewBox="0 0 14 14" fill="none"><path d="M2.5 4h9M5.5 4V2.5h3V4M6 6.5v4M8 6.5v4" stroke="currentColor" stroke-width="1.3" stroke-linecap="round"/></svg>
        </button>
      </div>
    `;

    const toggleBtn = header.querySelector('.tree-toggle-btn');
    toggleBtn.addEventListener('click', () => {
      const isOpen = wrapper.classList.toggle('open');
      toggleBtn.setAttribute('aria-expanded', isOpen);
    });

    // Rename
    header.querySelector('.rename-btn').addEventListener('click', e => {
      e.stopPropagation();
      promptRename('machine', machine.path, machine.name, machine.name, null, null);
    });
    // Delete
    header.querySelector('.delete-btn').addEventListener('click', e => {
      e.stopPropagation();
      confirmDelete(machine.path, machine.name, null, null, machine.name);
    });

    const children = document.createElement('div');
    children.className = 'tree-children';
    (machine.children || []).forEach(eq => children.appendChild(buildEquipment(machine.name, eq)));

    wrapper.appendChild(header);
    wrapper.appendChild(children);
    return wrapper;
  }

  // ── Equipment ──────────────────────────────────────────────────────────────
  function buildEquipment(machineName, eq) {
    const wrapper = document.createElement('div');
    wrapper.className = 'tree-equipment';

    const header = document.createElement('div');
    header.className = 'tree-equipment-header';
    header.innerHTML = `
      <button class="tree-toggle-btn" aria-expanded="false">
        <span class="equipment-chevron">
          <svg viewBox="0 0 11 11" fill="none"><path d="M3 1.5l4 4-4 4" stroke="currentColor" stroke-width="1.5" stroke-linecap="round"/></svg>
        </span>
        <svg width="12" height="12" viewBox="0 0 12 12" fill="none">
          <circle cx="6" cy="6" r="4.5" stroke="currentColor" stroke-width="1.5"/>
          <circle cx="6" cy="6" r="1.5" fill="currentColor"/>
        </svg>
        <span class="tree-equipment-name">${escHtml(eq.name)}</span>
      </button>
      <div class="tree-actions">
        <button class="tree-action-btn rename-btn" title="Yeniden adlandır" aria-label="${escHtml(eq.name)} yeniden adlandır">
          <svg viewBox="0 0 14 14" fill="none"><path d="M9.5 2.5l2 2L5 11H3V9l6.5-6.5z" stroke="currentColor" stroke-width="1.3" stroke-linejoin="round"/></svg>
        </button>
        <button class="tree-action-btn delete-btn" title="Sil" aria-label="${escHtml(eq.name)} sil">
          <svg viewBox="0 0 14 14" fill="none"><path d="M2.5 4h9M5.5 4V2.5h3V4M6 6.5v4M8 6.5v4" stroke="currentColor" stroke-width="1.3" stroke-linecap="round"/></svg>
        </button>
      </div>
    `;

    const toggleBtn = header.querySelector('.tree-toggle-btn');
    toggleBtn.addEventListener('click', () => {
      wrapper.classList.toggle('open');
    });

    header.querySelector('.rename-btn').addEventListener('click', e => {
      e.stopPropagation();
      promptRename('equipment', eq.path, eq.name, machineName, eq.name, null);
    });
    header.querySelector('.delete-btn').addEventListener('click', e => {
      e.stopPropagation();
      confirmDelete(eq.path, machineName, eq.name, null, eq.name);
    });

    const zonesEl = document.createElement('div');
    zonesEl.className = 'tree-zones';
    (eq.children || []).forEach(zone => zonesEl.appendChild(buildZone(machineName, eq.name, zone)));

    wrapper.appendChild(header);
    wrapper.appendChild(zonesEl);
    return wrapper;
  }

  // ── Zone ───────────────────────────────────────────────────────────────────
  function buildZone(machine, equipment, zone) {
    const wrapper = document.createElement('div');
    wrapper.className = 'tree-zone-row';

    const btn = document.createElement('button');
    btn.className = 'tree-zone';
    btn.dataset.machine   = machine;
    btn.dataset.equipment = equipment;
    btn.dataset.zone      = zone.name;
    btn.innerHTML = `
      <svg width="11" height="11" viewBox="0 0 11 11" fill="none">
        <rect x="1" y="1" width="9" height="9" rx="1.5" stroke="currentColor" stroke-width="1.2"/>
      </svg>
      <span class="tree-zone-name">${escHtml(zone.name)}</span>
    `;
    btn.addEventListener('click', () => {
      document.querySelectorAll('.tree-zone').forEach(z => z.classList.remove('active'));
      btn.classList.add('active');
      document.getElementById('nav-highlights')?.classList.remove('active');
      window.Router?.navigate('zone-detail', { machine, equipment, zone: zone.name });
    });

    const actions = document.createElement('div');
    actions.className = 'tree-actions';
    actions.innerHTML = `
      <button class="tree-action-btn rename-btn" title="Yeniden adlandır" aria-label="${escHtml(zone.name)} yeniden adlandır">
        <svg viewBox="0 0 14 14" fill="none"><path d="M9.5 2.5l2 2L5 11H3V9l6.5-6.5z" stroke="currentColor" stroke-width="1.3" stroke-linejoin="round"/></svg>
      </button>
      <button class="tree-action-btn delete-btn" title="Sil" aria-label="${escHtml(zone.name)} sil">
        <svg viewBox="0 0 14 14" fill="none"><path d="M2.5 4h9M5.5 4V2.5h3V4M6 6.5v4M8 6.5v4" stroke="currentColor" stroke-width="1.3" stroke-linecap="round"/></svg>
      </button>
    `;

    actions.querySelector('.rename-btn').addEventListener('click', e => {
      e.stopPropagation();
      promptRename('zone', zone.path, zone.name, machine, equipment, zone.name);
    });
    actions.querySelector('.delete-btn').addEventListener('click', e => {
      e.stopPropagation();
      confirmDelete(zone.path, machine, equipment, zone.name, zone.name);
    });

    wrapper.appendChild(btn);
    wrapper.appendChild(actions);
    return wrapper;
  }

  // ── CRUD actions ───────────────────────────────────────────────────────────
  async function promptRename(level, oldPath, currentName, machine, equipment, zone) {
    const newName = window.prompt(`"${currentName}" için yeni isim:`, currentName);
    if (!newName || newName.trim() === currentName.trim()) return;

    try {
      const res = await fetch('/api/hierarchy/rename', {
        method: 'PUT',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ level, oldAbsolutePath: oldPath, newName: newName.trim(), machine, equipment, zone })
      });
      if (!res.ok) throw new Error(await res.text());
      load(); // Refresh tree
    } catch (e) {
      alert(`Hata: ${e.message}`);
    }
  }

  async function confirmDelete(absolutePath, machine, equipment, zone, displayName) {
    const confirmed = await window.ConfirmDialog?.show(
      'Silme İşlemi',
      `"${displayName}" ve altındaki tüm veriler (PDF, görüntüler, kayıtlar) kalıcı olarak silinecek. Emin misiniz?`
    );
    if (!confirmed) return;

    try {
      const res = await fetch('/api/hierarchy', {
        method: 'DELETE',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ absolutePath, machine, equipment, zone })
      });
      if (!res.ok) throw new Error(await res.text());
      load(); // Refresh tree
      // If we deleted the currently viewed zone, go back to highlights
      if (zone && window.ZoneDetailPage?.currentParams?.zone === zone) {
        window.Router?.navigate('highlights');
      }
    } catch (e) {
      alert(`Hata: ${e.message}`);
    }
  }

  function escHtml(s) {
    return String(s||'').replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;');
  }

  return { load, reload: load };
})();
