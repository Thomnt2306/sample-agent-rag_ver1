// ─── Constants ─────────────────────────────────────────────────
const API = '/api';
let currentSessionId = null;

// ─── Auth: verify session on load ──────────────────────────────
(async function checkAuth() {
  try {
    const res = await fetch('/auth/me');
    if (res.status === 401) {
      const data = await res.json().catch(() => ({}));
      // `redirect` points to the correct login URL (direct or SSO, set server-side)
      window.location.href = data.redirect || '/login.html';
    }
  } catch (_) {
    // Network error — let the rest of the page load; API calls will handle 401
  }
})();

// ─── Markdown Rendering ────────────────────────────────────────
(function setupMarked() {
  if (typeof marked === 'undefined') return;

  // Support both marked v12+ (token object) and older (positional args)
  function codeRenderer(codeOrToken, langArg) {
    let text, lang;
    if (codeOrToken !== null && typeof codeOrToken === 'object') {
      // marked v12+: receives token { text, lang, escaped }
      text = String(codeOrToken.text || '');
      lang = codeOrToken.lang || '';
    } else {
      // marked <v12: receives (code, language, isEscaped)
      text = String(codeOrToken || '');
      lang = langArg || '';
    }

    if (typeof hljs !== 'undefined' && text) {
      try {
        const validLang = lang && hljs.getLanguage(lang) ? lang : null;
        const highlighted = validLang
          ? hljs.highlight(text, { language: validLang }).value
          : hljs.highlightAuto(text).value;
        return `<pre><code class="hljs">${highlighted}</code></pre>`;
      } catch (e) {
        // fallthrough to plain rendering if hljs fails
      }
    }
    return `<pre><code>${escapeHtml(text)}</code></pre>`;
  }

  marked.use({
    gfm: true,
    breaks: true,
    renderer: { code: codeRenderer },
  });
})();

/**
 * Convert raw markdown text to sanitized HTML.
 * Falls back to escaped plain text if libraries are unavailable or on error.
 */
function renderMarkdown(rawText) {
  if (!rawText) return '';
  try {
    if (typeof marked === 'undefined' || typeof DOMPurify === 'undefined') {
      return `<span>${escapeHtml(rawText)}</span>`;
    }
    const html = marked.parse(rawText);
    return DOMPurify.sanitize(html, { USE_PROFILES: { html: true } });
  } catch (e) {
    console.warn('renderMarkdown error:', e);
    return `<span>${escapeHtml(rawText)}</span>`;
  }
}
let isStreaming = false;
let ctxMenuSessionId = null;  // session targeted by context menu
let pendingDeleteId = null;   // session pending delete confirmation
let renameTargetId = null;    // session being renamed in modal

// ─── API Wrappers ──────────────────────────────────────────────
async function apiCreateSession() {
  const res = await fetch(`${API}/sessions`, { method: 'POST', headers: { 'Content-Type': 'application/json' }, body: JSON.stringify({}) });
  return res.json();
}

async function apiListSessions() {
  const res = await fetch(`${API}/sessions`);
  return res.json();
}

async function apiGetSession(id) {
  const res = await fetch(`${API}/sessions/${id}`);
  return res.json();
}

async function apiRenameSession(id, title) {
  const res = await fetch(`${API}/sessions/${id}`, {
    method: 'PATCH',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ title }),
  });
  return res.json();
}

async function apiDeleteSession(id) {
  await fetch(`${API}/sessions/${id}`, { method: 'DELETE' });
}

// ─── Session List ──────────────────────────────────────────────
async function loadSessions() {
  const sessions = await apiListSessions();
  const list = document.getElementById('session-list');
  list.innerHTML = '';
  for (const s of sessions) {
    const li = document.createElement('li');
    li.className = 'session-item' + (s.id === currentSessionId ? ' active' : '');
    li.dataset.id = s.id;

    const title = document.createElement('span');
    title.className = 'session-title';
    title.textContent = s.title || 'Chat mới';

    const more = document.createElement('button');
    more.className = 'btn-more';
    more.textContent = '⋮';
    more.title = 'Tuỳ chọn';
    more.addEventListener('click', (e) => {
      e.stopPropagation();
      showContextMenu(s.id, e.clientX, e.clientY);
    });

    li.appendChild(title);
    li.appendChild(more);
    li.addEventListener('click', () => selectSession(s.id));
    list.appendChild(li);
  }
}

async function createSession() {
  const session = await apiCreateSession();
  currentSessionId = session.id;
  await loadSessions();
  renderMessages([]);
  document.getElementById('msg-input').focus();
}

async function selectSession(id) {
  currentSessionId = id;
  await loadSessions();
  const session = await apiGetSession(id);
  renderMessages(session.messages || []);
  closeMobileSidebar();
}

async function deleteSession(id) {
  await apiDeleteSession(id);
  if (currentSessionId === id) {
    currentSessionId = null;
    const sessions = await apiListSessions();
    if (sessions.length) {
      await selectSession(sessions[0].id);
    } else {
      await loadSessions();
      renderMessages([]);
    }
  } else {
    await loadSessions();
  }
}

// ─── Responsive Sidebar Helpers ────────────────────────────────
function closeMobileSidebar() {
  const sidebar = document.getElementById('app-sidebar');
  const overlay = document.getElementById('sidebar-overlay');
  if (sidebar && sidebar.classList.contains('open')) {
    sidebar.classList.remove('open');
    if (overlay) {
      overlay.classList.remove('visible');
      setTimeout(() => {
        if (!sidebar.classList.contains('open')) overlay.classList.add('hidden');
      }, 300);
    }
  }
}

function openMobileSidebar() {
  const sidebar = document.getElementById('app-sidebar');
  const overlay = document.getElementById('sidebar-overlay');
  if (sidebar) {
    sidebar.classList.add('open');
    if (overlay) {
      overlay.classList.remove('hidden');
      setTimeout(() => overlay.classList.add('visible'), 10);
    }
  }
}

// ─── Context Menu ──────────────────────────────────────────────
function showContextMenu(sessionId, x, y) {
  ctxMenuSessionId = sessionId;
  const menu = document.getElementById('ctx-menu');
  menu.classList.remove('hidden');
  // Clamp to viewport
  const menuW = 170, menuH = 80;
  const left = Math.min(x, window.innerWidth - menuW - 8);
  const top  = Math.min(y, window.innerHeight - menuH - 8);
  menu.style.left = left + 'px';
  menu.style.top  = top + 'px';
}

function hideContextMenu() {
  document.getElementById('ctx-menu').classList.add('hidden');
  ctxMenuSessionId = null;
}

// ─── Rename Modal ──────────────────────────────────────────────
async function openRenameModal(id) {
  renameTargetId = id;
  const session = await apiGetSession(id);
  const input = document.getElementById('rename-input');
  input.value = session.title || '';
  document.getElementById('rename-modal').classList.remove('hidden');
  input.focus();
  input.select();
}

async function commitRename() {
  if (!renameTargetId) return;
  const id = renameTargetId;
  const title = document.getElementById('rename-input').value.trim();
  if (title) {
    await apiRenameSession(id, title);
    await loadSessions();
  }
  document.getElementById('rename-modal').classList.add('hidden');
  renameTargetId = null;
}

// ─── Status Bar ────────────────────────────────────────────────
function showStatus(text) {
  document.getElementById('status-text').textContent = text;
  document.getElementById('status-bar').classList.remove('hidden');
}

function hideStatus() {
  document.getElementById('status-bar').classList.add('hidden');
}

// ─── Message Rendering ─────────────────────────────────────────
function renderMessages(messages) {
  const container = document.getElementById('messages');
  container.innerHTML = '';

  if (!messages.length) {
    const empty = document.createElement('div');
    empty.className = 'empty-state';
    empty.innerHTML = `
      <svg class="empty-icon-svg" width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">
        <path d="M21 15a2 2 0 0 1-2 2H7l-4 4V5a2 2 0 0 1 2-2h14a2 2 0 0 1 2 2z"/>
      </svg>
      <h3>DMS Trợ lý AI</h3>
      <p>Hỏi bất cứ điều gì về tài liệu, quy trình quản lý, OCR trích xuất hoặc tra cứu thông tin văn bản.</p>`;
    container.appendChild(empty);
    return;
  }

  for (const msg of messages) {
    if (msg.role === 'user') {
      appendUserBubble(msg.content);
    } else if (msg.role === 'assistant') {
      appendAssistantBubble(msg.content, msg.tool_calls);
    }
  }
  scrollToBottom();
}

function appendUserBubble(text) {
  const container = document.getElementById('messages');
  const row = document.createElement('div');
  row.className = 'msg-row user';
  const bubble = document.createElement('div');
  bubble.className = 'msg-bubble';
  bubble.textContent = text;
  row.appendChild(bubble);
  container.appendChild(row);
}

function appendAssistantBubble(text, toolCalls, showTyping = false) {
  const container = document.getElementById('messages');
  const row = document.createElement('div');
  row.className = 'msg-row assistant';
  const bubble = document.createElement('div');
  bubble.className = 'msg-bubble';

  if (toolCalls && toolCalls.length) {
    for (const tc of toolCalls) {
      // Stored tool calls use { tool, args, result }; fallback to tc.name for safety
      const disc = buildToolDisclosure(tc.tool || tc.name, tc.args, tc.result);
      bubble.appendChild(disc);
    }
  }

  const mdContainer = document.createElement('div');
  mdContainer.className = 'md-content';
  if (text) {
    mdContainer.innerHTML = renderMarkdown(text);
  }
  bubble.appendChild(mdContainer);

  // Typing indicator — visible while streaming, hidden when done
  const typingEl = document.createElement('div');
  typingEl.className = 'typing-indicator';
  typingEl.innerHTML = '<div class="typing-dot"></div><div class="typing-dot"></div><div class="typing-dot"></div>';
  if (!showTyping) typingEl.style.display = 'none';
  bubble.appendChild(typingEl);

  row.appendChild(bubble);
  container.appendChild(row);
  return { row, bubble, mdContainer, typingEl };
}

function buildToolDisclosure(toolName, args, result) {
  const disc = document.createElement('div');
  disc.className = 'tool-disclosure';

  const header = document.createElement('div');
  header.className = 'tool-header';
  header.innerHTML = `
    <span class="tool-arrow">▶</span>
    <span>🔧</span>
    <span class="tool-label-text">${escapeHtml(toolName)}</span>
    ${result === undefined ? '<span class="tool-status-icon">⏳</span>' : '<span class="tool-status-icon">✅</span>'}`;

  const body = document.createElement('div');
  body.className = 'tool-body';

  if (args !== undefined) {
    const argSec = document.createElement('div');
    argSec.className = 'tool-section';
    argSec.innerHTML = `<div class="tool-section-label">Tham số</div><div class="tool-code">${escapeHtml(typeof args === 'string' ? args : JSON.stringify(args, null, 2))}</div>`;
    body.appendChild(argSec);
  }

  if (result !== undefined) {
    const resSec = document.createElement('div');
    resSec.className = 'tool-section';
    resSec.innerHTML = `<div class="tool-section-label">Kết quả</div><div class="tool-code">${escapeHtml(typeof result === 'string' ? result : JSON.stringify(result, null, 2))}</div>`;
    body.appendChild(resSec);
  }

  header.addEventListener('click', () => {
    const open = body.classList.toggle('visible');
    header.querySelector('.tool-arrow').classList.toggle('open', open);
  });

  disc.appendChild(header);
  disc.appendChild(body);
  return disc;
}

// ─── Send Message / Streaming ──────────────────────────────────
async function sendMessage() {
  if (isStreaming) return;

  const input = document.getElementById('msg-input');
  const text = input.value.trim();
  if (!text) return;

  if (!currentSessionId) {
    await createSession();
  }

  input.value = '';
  resizeTextarea(input);

  appendUserBubble(text);
  scrollToBottom();

  // Typing indicator
  const container = document.getElementById('messages');
  const typingRow = document.createElement('div');
  typingRow.className = 'msg-row assistant';
  const typingBubble = document.createElement('div');
  typingBubble.className = 'msg-bubble';
  typingBubble.innerHTML = `<div class="typing-indicator"><div class="typing-dot"></div><div class="typing-dot"></div><div class="typing-dot"></div></div>`;
  typingRow.appendChild(typingBubble);
  container.appendChild(typingRow);
  scrollToBottom();

  isStreaming = true;
  document.getElementById('btn-send').disabled = true;
  showStatus('Đang xử lý...');

  let typingEl = null;

  try {
    const body = { message: text };

    const response = await fetch(`${API}/sessions/${currentSessionId}/chat`, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json' },
      body: JSON.stringify(body),
    });

    if (!response.ok) {
      typingRow.remove();
      appendErrorMessage(`Lỗi máy chủ: ${response.status}`);
      return;
    }

    const reader = response.body.getReader();
    const decoder = new TextDecoder();

    // Replace typing indicator with real assistant bubble (keep typing dots visible)
    typingRow.remove();
    const { row: assistantRow, bubble: assistantBubble, mdContainer, typingEl: _te } = appendAssistantBubble('', [], true);
    typingEl = _te;
    const pendingToolCalls = {};
    let rawText = '';

    let buffer = '';
    while (true) {
      const { done, value } = await reader.read();
      if (done) break;

      buffer += decoder.decode(value, { stream: true });
      const lines = buffer.split('\n');
      buffer = lines.pop(); // Keep incomplete line

      for (const line of lines) {
        if (!line.startsWith('data: ')) continue;
        const data = line.slice(6).trim();
        if (!data || data === '[DONE]') continue;

        let event;
        try { event = JSON.parse(data); } catch { continue; }

        if (event.type === 'token') {
          rawText += event.content;
          // Show plain text while streaming so user sees progress
          mdContainer.textContent = rawText;
          scrollToBottom();

        } else if (event.type === 'tool_call') {
          showStatus(`Đang gọi công cụ: ${event.tool}...`);
          const disc = buildToolDisclosure(event.tool, event.args, undefined);
          disc.dataset.tool = event.tool;
          assistantBubble.insertBefore(disc, mdContainer);
          pendingToolCalls[event.tool] = disc;
          scrollToBottom();

        } else if (event.type === 'tool_result') {
          showStatus('Đang xử lý...');
          const disc = pendingToolCalls[event.tool];
          if (disc) {
            // Update status icon to done
            const icon = disc.querySelector('.tool-status-icon');
            if (icon) icon.textContent = '✅';
            // Add result section
            const body = disc.querySelector('.tool-body');
            if (body) {
              const sec = document.createElement('div');
              sec.className = 'tool-section';
              sec.innerHTML = `<div class="tool-section-label">Kết quả</div><div class="tool-code">${escapeHtml(typeof event.result === 'string' ? event.result : JSON.stringify(event.result, null, 2))}</div>`;
              body.appendChild(sec);
            }
          }

        } else if (event.type === 'error') {
          hideStatus();
          if (typingEl) typingEl.style.display = 'none';
          appendErrorMessage(event.message);

        } else if (event.type === 'done') {
          hideStatus();
          if (typingEl) typingEl.style.display = 'none';
          // Render accumulated markdown now that stream is complete
          mdContainer.innerHTML = renderMarkdown(rawText);
          scrollToBottom();
          await loadSessions();
        }
      }
    }
  } catch (err) {
    if (typingEl) typingEl.style.display = 'none';
    appendErrorMessage('Lỗi kết nối: ' + err.message);
  } finally {
    hideStatus();
    if (typingEl) typingEl.style.display = 'none';
    isStreaming = false;
    document.getElementById('btn-send').disabled = false;
    input.focus();
    scrollToBottom();
  }
}

function appendErrorMessage(text) {
  const container = document.getElementById('messages');
  const row = document.createElement('div');
  row.className = 'msg-row assistant';
  const bubble = document.createElement('div');
  bubble.className = 'msg-bubble msg-error';
  bubble.textContent = '⚠ ' + text;
  row.appendChild(bubble);
  container.appendChild(row);
  scrollToBottom();
}

// ─── Helpers ───────────────────────────────────────────────────
function scrollToBottom() {
  const el = document.getElementById('messages');
  el.scrollTop = el.scrollHeight;
}

function escapeHtml(str) {
  return String(str).replace(/&/g,'&amp;').replace(/</g,'&lt;').replace(/>/g,'&gt;').replace(/"/g,'&quot;');
}

function resizeTextarea(el) {
  el.style.height = 'auto';
  el.style.height = Math.min(el.scrollHeight, 140) + 'px';
}

// ─── Event Listeners ───────────────────────────────────────────
document.addEventListener('DOMContentLoaded', async () => {
  await loadSessions();

  const sessions = await apiListSessions();
  if (sessions.length) {
    await selectSession(sessions[0].id);
  } else {
    renderMessages([]);
  }

  // Mobile/Desktop Hamburger & Overlay events
  const hamburger = document.getElementById('btn-hamburger');
  const overlay = document.getElementById('sidebar-overlay');
  if (hamburger) {
    hamburger.addEventListener('click', () => {
      if (window.innerWidth <= 768) {
        openMobileSidebar();
      } else {
        const app = document.querySelector('.app');
        if (app) app.classList.toggle('sidebar-hidden');
      }
    });
  }
  if (overlay) overlay.addEventListener('click', closeMobileSidebar);

  // New chat
  document.getElementById('btn-new-chat').addEventListener('click', async () => {
    await createSession();
    closeMobileSidebar();
  });

  // Message input
  const input = document.getElementById('msg-input');
  input.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      sendMessage();
    }
  });
  input.addEventListener('input', () => resizeTextarea(input));
  document.getElementById('btn-send').addEventListener('click', sendMessage);

  // Context menu
  document.getElementById('ctx-rename').addEventListener('click', () => {
    const id = ctxMenuSessionId;
    hideContextMenu();
    openRenameModal(id);
  });
  document.getElementById('ctx-delete').addEventListener('click', () => {
    pendingDeleteId = ctxMenuSessionId;
    hideContextMenu();
    document.getElementById('delete-confirm-modal').classList.remove('hidden');
  });
  // Close context menu on outside click
  document.addEventListener('click', (e) => {
    const menu = document.getElementById('ctx-menu');
    if (!menu.classList.contains('hidden') && !menu.contains(e.target)) {
      hideContextMenu();
    }
  });

  // Rename modal
  document.getElementById('btn-rename-save').addEventListener('click', commitRename);
  document.getElementById('btn-rename-cancel').addEventListener('click', () => {
    document.getElementById('rename-modal').classList.add('hidden');
    renameTargetId = null;
  });
  document.getElementById('rename-input').addEventListener('keydown', (e) => {
    if (e.key === 'Enter') commitRename();
    if (e.key === 'Escape') {
      document.getElementById('rename-modal').classList.add('hidden');
      renameTargetId = null;
    }
  });
  // Delete confirm modal
  document.getElementById('btn-delete-confirm').addEventListener('click', async () => {
    if (pendingDeleteId) {
      const id = pendingDeleteId;
      pendingDeleteId = null;
      document.getElementById('delete-confirm-modal').classList.add('hidden');
      await deleteSession(id);
    }
  });
  document.getElementById('btn-delete-cancel').addEventListener('click', () => {
    pendingDeleteId = null;
    document.getElementById('delete-confirm-modal').classList.add('hidden');
  });

  // Settings — navigate directly to LLM config page
  document.getElementById('btn-settings').addEventListener('click', () => {
    window.location.href = '/llm-configs.html';
  });
});
