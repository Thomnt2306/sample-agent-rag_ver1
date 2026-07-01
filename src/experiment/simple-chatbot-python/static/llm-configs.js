// ─── API helpers ──────────────────────────────────────────────
const API = '/api';

async function apiListConfigs() {
  const res = await fetch(`${API}/llm-configs`);
  if (!res.ok) throw new Error('Failed to load configs');
  return res.json();
}

async function apiCreateConfig(data) {
  const res = await fetch(`${API}/llm-configs`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(data),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.detail || `HTTP ${res.status}`);
  }
  return res.json();
}

async function apiUpdateConfig(id, data) {
  const res = await fetch(`${API}/llm-configs/${id}`, {
    method: 'PUT',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(data),
  });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.detail || `HTTP ${res.status}`);
  }
  return res.json();
}

async function apiDeleteConfig(id) {
  const res = await fetch(`${API}/llm-configs/${id}`, { method: 'DELETE' });
  if (!res.ok && res.status !== 204) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.detail || `HTTP ${res.status}`);
  }
}

async function apiActivateConfig(id) {
  const res = await fetch(`${API}/llm-configs/${id}/activate`, { method: 'POST' });
  if (!res.ok) {
    const err = await res.json().catch(() => ({}));
    throw new Error(err.detail || `HTTP ${res.status}`);
  }
  return res.json();
}

// ─── Render ───────────────────────────────────────────────────
function escapeHtml(str) {
  return String(str)
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;');
}

async function loadConfigs() {
  const container = document.getElementById('config-list');
  try {
    const configs = await apiListConfigs();
    if (!configs.length) {
      container.innerHTML = '<p class="loading-text">Chưa có cấu hình nào.</p>';
      return;
    }
    container.innerHTML = `
      <table class="config-table">
        <thead>
          <tr>
            <th>Tên</th>
            <th>URL</th>
            <th>Model</th>
            <th>API Key</th>
            <th>Trạng thái</th>
            <th>Thao tác</th>
          </tr>
        </thead>
        <tbody>
          ${configs.map(c => `
            <tr data-id="${escapeHtml(c.id)}" class="${c.is_active ? 'row-active' : ''}">
              <td>${escapeHtml(c.name)}</td>
              <td class="cell-url">${escapeHtml(c.base_url)}</td>
              <td>${escapeHtml(c.model_name)}</td>
              <td class="cell-key">${escapeHtml(c.api_key)}</td>
              <td>${c.is_active ? '<span class="badge-active">✔ Active</span>' : ''}</td>
              <td class="cell-actions">
                ${!c.is_active ? `<button class="btn-activate btn-sm btn-primary" data-id="${escapeHtml(c.id)}">Set Active</button>` : ''}
                <button class="btn-edit btn-sm btn-secondary" data-id="${escapeHtml(c.id)}">Sửa</button>
                ${!c.is_active ? `<button class="btn-delete btn-sm btn-danger" data-id="${escapeHtml(c.id)}">Xóa</button>` : ''}
              </td>
            </tr>
          `).join('')}
        </tbody>
      </table>`;

    // Attach action buttons
    container.querySelectorAll('.btn-activate').forEach(btn => {
      btn.addEventListener('click', () => activateConfig(btn.dataset.id));
    });
    container.querySelectorAll('.btn-edit').forEach(btn => {
      btn.addEventListener('click', () => openEditForm(btn.dataset.id, configs));
    });
    container.querySelectorAll('.btn-delete').forEach(btn => {
      btn.addEventListener('click', () => deleteConfig(btn.dataset.id));
    });
  } catch (e) {
    container.innerHTML = `<p class="error-text">⚠ Lỗi: ${escapeHtml(e.message)}</p>`;
  }
}

// ─── Form helpers ─────────────────────────────────────────────
function showForm(title) {
  document.getElementById('form-title').textContent = title;
  document.getElementById('config-form-section').classList.remove('hidden');
  document.getElementById('form-name').focus();
}

function hideForm() {
  document.getElementById('config-form-section').classList.add('hidden');
  document.getElementById('config-form').reset();
  document.getElementById('form-id').value = '';
}

function openAddForm() {
  document.getElementById('form-id').value = '';
  document.getElementById('form-name').value = '';
  document.getElementById('form-url').value = '';
  document.getElementById('form-key').value = '';
  document.getElementById('form-model').value = '';
  showForm('Thêm cấu hình mới');
}

function openEditForm(id, configs) {
  const cfg = configs.find(c => c.id === id);
  if (!cfg) return;
  document.getElementById('form-id').value = cfg.id;
  document.getElementById('form-name').value = cfg.name;
  document.getElementById('form-url').value = cfg.base_url;
  // api_key is masked — leave blank so user can re-enter if they want to change
  document.getElementById('form-key').value = '';
  document.getElementById('form-key').placeholder = 'Để trống nếu không đổi API Key';
  document.getElementById('form-model').value = cfg.model_name;
  showForm('Sửa cấu hình');
}

// ─── Actions ──────────────────────────────────────────────────
async function saveConfig(e) {
  e.preventDefault();
  const id = document.getElementById('form-id').value;
  const name = document.getElementById('form-name').value.trim();
  const base_url = document.getElementById('form-url').value.trim();
  const api_key = document.getElementById('form-key').value.trim();
  const model_name = document.getElementById('form-model').value.trim();

  const btnSave = document.getElementById('btn-save-form');
  btnSave.disabled = true;
  btnSave.textContent = 'Đang lưu...';
  try {
    if (id) {
      // Update — only send api_key if user entered a new value
      const payload = { name, base_url, model_name };
      if (api_key) payload.api_key = api_key;
      await apiUpdateConfig(id, payload);
    } else {
      await apiCreateConfig({ name, base_url, api_key, model_name });
    }
    hideForm();
    await loadConfigs();
  } catch (err) {
    alert('Lỗi: ' + err.message);
  } finally {
    btnSave.disabled = false;
    btnSave.textContent = 'Lưu';
  }
}

async function activateConfig(id) {
  try {
    await apiActivateConfig(id);
    await loadConfigs();
  } catch (err) {
    alert('Lỗi: ' + err.message);
  }
}

async function deleteConfig(id) {
  if (!confirm('Bạn có chắc muốn xóa cấu hình này?')) return;
  try {
    await apiDeleteConfig(id);
    await loadConfigs();
  } catch (err) {
    alert('Lỗi: ' + err.message);
  }
}

// ─── Init ─────────────────────────────────────────────────────
document.addEventListener('DOMContentLoaded', async () => {
  await loadConfigs();

  document.getElementById('btn-add').addEventListener('click', openAddForm);
  document.getElementById('btn-cancel-form').addEventListener('click', hideForm);
  document.getElementById('btn-cancel-form-2').addEventListener('click', hideForm);
  document.getElementById('config-form').addEventListener('submit', saveConfig);
});
