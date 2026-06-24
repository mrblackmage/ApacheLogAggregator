// Проверка авторизации
const token = localStorage.getItem('token');
if (!token) {
    window.location.href = 'login.html';
}

// Отображаем имя пользователя
const username = localStorage.getItem('username');
if (username) {
    document.getElementById('userInfo').textContent = '👤 ' + username;
}

// Заголовки для всех запросов
const headers = {
    'Authorization': `Bearer ${token}`,
    'Content-Type': 'application/json'
};

// ==================== SignalR подключение ====================
let connection = null;

function initSignalR() {
    connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/progress', {
            accessTokenFactory: () => localStorage.getItem('token')
        })
        .withAutomaticReconnect()
        .build();

    connection.on('DownloadProgress', (data) => {
        console.log('📥 Прогресс:', data);
        const wrap = document.getElementById('progressWrap');
        const bar = document.getElementById('progressBar');
        const info = document.getElementById('progressInfo');

        if (wrap && bar && info) {
            wrap.style.display = 'block';
            bar.style.width = data.Progress + '%';
            bar.textContent = data.Progress.toFixed(1) + '%';
            info.textContent = `${formatBytes(data.DownloadedSize)} / ${formatBytes(data.TotalSize)}`;
        }
    });

    connection.on('DownloadCompleted', (data) => {
        console.log('✅ Загрузка завершена:', data);
        alert('✅ Загрузка завершена!');
        loadDownloads();
    });

    connection.on('DownloadFailed', (data) => {
        console.log('❌ Ошибка загрузки:', data);
        alert('❌ Ошибка: ' + (data.Error || 'Неизвестная ошибка'));
    });

    connection.start()
        .then(() => console.log('🔗 SignalR подключён'))
        .catch(err => console.error('❌ SignalR ошибка:', err));
}

// ==================== Универсальная функция API ====================
async function api(path, opts = {}) {
    try {
        // Добавляем заголовки, если не переданы
        const fetchOpts = {
            ...opts,
            headers: {
                ...headers,
                ...(opts.headers || {})
            }
        };

        const res = await fetch(path, fetchOpts);

        // Получаем текст ответа
        const text = await res.text();

        // Если ответ пустой
        if (!text || text.trim() === '') {
            if (!res.ok) {
                throw new Error(`Сервер вернул ошибку ${res.status} (пустой ответ)`);
            }
            return null;
        }

        // Пытаемся распарсить JSON
        let data;
        try {
            data = JSON.parse(text);
        } catch (parseErr) {
            console.warn('⚠️ Ответ не является JSON:', text.substring(0, 100));
            // Если это HTML-страница (например, 404 страница)
            if (text.trim().startsWith('<')) {
                throw new Error(`Сервер вернул HTML вместо JSON (код ${res.status})`);
            }
            data = { message: text };
        }

        // Проверяем статус ответа
        if (!res.ok) {
            const errorMsg = data?.error?.message || data?.error || `Ошибка ${res.status}`;
            throw new Error(errorMsg);
        }

        return data;
    } catch (e) {
        console.error('❌ API ошибка:', e);

        if (e.message && (e.message.includes('401') || e.message.includes('Unauthorized'))) {
            logout();
            return null;
        }

        // Показываем ошибку пользователю
        if (e.message) {
            alert('❌ ' + e.message);
        }

        throw e;
    }
}

// ==================== Загрузка данных ====================
async function loadData() {
    console.log('🔍 Загрузка данных...');

    const groupBy = document.getElementById('groupBy')?.value || '';
    const params = queryParams();

    try {
        if (groupBy === 'ip') {
            const data = await api(`/api/stats/by-ip?${params}`);
            if (data && Array.isArray(data)) {
                renderTable(data, ['ip', 'count', 'totalBytes', 'lastSeen'], '📊 Статистика по IP');
            }
        } else if (groupBy === 'date') {
            const data = await api(`/api/stats/by-date?${params}`);
            if (data && Array.isArray(data)) {
                renderTable(data, ['date', 'count', 'totalBytes'], '📊 Статистика по дате');
            }
        } else {
            const data = await api(`/api/logs?${params}`);
            if (data && data.items) {
                renderTable(data.items, ['timestamp', 'ip', 'method', 'url', 'status', 'size'],
                    `📋 Записи (всего: ${data.total || 0})`);
            } else {
                document.getElementById('results').innerHTML = '<p class="text-muted">Нет данных</p>';
            }
        }
        loadUrls();
    } catch (e) {
        console.error('Ошибка при загрузке данных:', e);
    }
}

function queryParams() {
    const p = new URLSearchParams();
    const f = document.getElementById('fromDate')?.value;
    const t = document.getElementById('toDate')?.value;
    const ip = document.getElementById('ipFilter')?.value;
    const kw = document.getElementById('keyword')?.value;

    if (f) p.set('from', f);
    if (t) p.set('to', t);
    if (ip) p.set('ip', ip);
    if (kw) p.set('keyword', kw);

    return p.toString();
}

function renderTable(items, cols, title) {
    const resultsEl = document.getElementById('results');
    if (!resultsEl) return;

    if (!items || items.length === 0) {
        resultsEl.innerHTML = `<div class="alert alert-info">${title}: нет данных</div>`;
        return;
    }

    let html = `<h5>${title}</h5>
        <div class="table-responsive">
        <table class="table table-striped table-sm table-hover">
        <thead class="table-dark"><tr>`;

    cols.forEach(c => html += `<th>${c}</th>`);
    html += '</tr></thead><tbody>';

    items.forEach(it => {
        html += '<tr>';
        cols.forEach(c => {
            const val = it?.[c] ?? '';
            // Форматируем дату, если это timestamp
            if (c === 'timestamp' && val) {
                html += `<td>${new Date(val).toLocaleString('ru-RU')}</td>`;
            } else if (c === 'size' && typeof val === 'number') {
                html += `<td>${formatBytes(val)}</td>`;
            } else {
                html += `<td>${escapeHtml(String(val))}</td>`;
            }
        });
        html += '</tr>';
    });

    html += '</tbody></table></div>';
    resultsEl.innerHTML = html;
}

// ==================== Загрузка URL ====================
async function loadUrls() {
    const kw = document.getElementById('urlSearch')?.value || '';
    try {
        const urls = await api(`/api/logs/urls?keyword=${encodeURIComponent(kw)}`);
        const sel = document.getElementById('urlList');
        if (sel) {
            if (urls && Array.isArray(urls) && urls.length > 0) {
                sel.innerHTML = urls.map(u => `<option>${escapeHtml(u)}</option>`).join('');
            } else {
                sel.innerHTML = '<option>Нет URL</option>';
            }
        }
    } catch (e) {
        console.error('Ошибка при загрузке URL:', e);
    }
}

// ==================== Принудительный парсинг ====================
async function forceParse() {
    if (!confirm('Запустить принудительный парсинг логов?')) return;

    try {
        const r = await api('/api/parse/force', { method: 'POST' });
        if (r) {
            alert(`✅ Обработано файлов: ${r.processedFiles || 0}/${r.totalFiles || 0}\nСтрок: ${r.totalLines || 0}`);
            loadData();
        }
    } catch (e) {
        console.error('Ошибка при парсинге:', e);
    }
}

// ==================== Модалка загрузки ====================
function showDownloadModal() {
    // Очищаем поле при открытии
    const input = document.getElementById('downloadUrl');
    if (input) input.value = '';

    // Скрываем прогресс
    const wrap = document.getElementById('progressWrap');
    if (wrap) wrap.style.display = 'none';

    // Показываем модалку
    const modalEl = document.getElementById('downloadModal');
    if (modalEl) {
        const modal = bootstrap.Modal.getOrCreateInstance(modalEl);
        modal.show();
    }
}

// ==================== Старт загрузки ====================
async function startDownload() {
    console.log('🔵 startDownload() вызвана');

    const urlInput = document.getElementById('downloadUrl');
    if (!urlInput) {
        alert('❌ Не найдено поле для ввода URL');
        return;
    }

    const url = urlInput.value.trim();

    // Валидация на клиенте
    if (!url) {
        alert('⚠️ Введите URL для скачивания');
        urlInput.focus();
        return;
    }

    if (!url.startsWith('http://') && !url.startsWith('https://')) {
        alert('⚠️ URL должен начинаться с http:// или https://');
        urlInput.focus();
        return;
    }

    try {
        const result = await api('/api/download/start', {
            method: 'POST',
            body: JSON.stringify({ url })
        });

        if (result && result.taskId) {
            console.log('✅ Загрузка начата, taskId:', result.taskId);
            // Скрываем модалку
            const modalEl = document.getElementById('downloadModal');
            if (modalEl) {
                const modal = bootstrap.Modal.getInstance(modalEl);
                if (modal) modal.hide();
            }
            // Обновляем список загрузок
            setTimeout(loadDownloads, 1000);
        }
    } catch (e) {
        console.error('❌ Ошибка при запуске загрузки:', e);
        // Ошибка уже показана в api()
    }
}

// ==================== Список загрузок ====================
async function loadDownloads() {
    console.log('📥 Загрузка списка загрузок...');

    try {
        const tasks = await api('/api/download');
        const container = document.getElementById('downloadsList');
        if (!container) return;

        if (tasks && Array.isArray(tasks) && tasks.length > 0) {
            container.innerHTML = tasks.map(t => `
                <div class="border p-2 mb-2 rounded">
                    <div class="d-flex justify-content-between align-items-start">
                        <strong class="text-break">${escapeHtml(t.url)}</strong>
                        <span class="badge bg-${statusColor(t.status)} ms-2">${t.status}</span>
                    </div>
                    <div class="small text-muted mt-1">
                        ${t.progress?.toFixed(1) || 0}% | ${formatBytes(t.downloadedSize || 0)} / ${formatBytes(t.totalSize || 0)}
                    </div>
                    ${t.status === 'Completed' ? `<button class="btn btn-sm btn-link p-0 mt-1" onclick="viewContent(${t.id})">👁 Просмотр</button>` : ''}
                </div>
            `).join('');
        } else {
            container.innerHTML = '<p class="text-muted">Нет загрузок</p>';
        }
    } catch (e) {
        console.error('Ошибка при загрузке списка:', e);
        const container = document.getElementById('downloadsList');
        if (container) {
            container.innerHTML = '<p class="text-danger">Ошибка загрузки списка</p>';
        }
    }
}

// ==================== Просмотр содержимого ====================
async function viewContent(id) {
    console.log('👁 Просмотр содержимого, id:', id);

    try {
        const d = await api(`/api/download/${id}/content`);
        if (d && d.content) {
            const w = window.open('', '_blank');
            if (w) {
                w.document.write(`
                    <!DOCTYPE html>
                    <html>
                    <head><meta charset="UTF-8"><title>Просмотр лога</title>
                    <style>body{font-family:monospace;padding:20px;white-space:pre-wrap;}</style></head>
                    <body>${escapeHtml(d.content)}</body></html>
                `);
                w.document.close();
            }
        }
    } catch (e) {
        console.error('Ошибка при просмотре:', e);
    }
}

// ==================== Вспомогательные функции ====================
function statusColor(s) {
    const colors = {
        Completed: 'success',
        Failed: 'danger',
        Downloading: 'primary',
        Pending: 'secondary'
    };
    return colors[s] || 'secondary';
}

function formatBytes(b) {
    if (!b && b !== 0) return '0 B';
    const k = 1024, sizes = ['B', 'KB', 'MB', 'GB', 'TB'];
    const i = Math.floor(Math.log(b) / Math.log(k));
    return (b / Math.pow(k, i)).toFixed(1) + ' ' + sizes[i];
}

function escapeHtml(str) {
    if (!str) return '';
    return String(str).replace(/[&<>"']/g, c => ({
        '&': '&amp;',
        '<': '&lt;',
        '>': '&gt;',
        '"': '&quot;',
        "'": '&#39;'
    }[c]));
}

function logout() {
    console.log('🚪 Выход из системы');
    localStorage.removeItem('token');
    localStorage.removeItem('username');
    if (connection) {
        connection.stop().catch(() => { });
    }
    window.location.href = 'login.html';
}

// ==================== Инициализация при загрузке ====================
document.addEventListener('DOMContentLoaded', () => {
    console.log('🚀 Приложение загружено');

    // Инициализируем SignalR
    initSignalR();

    // Загружаем данные
    loadData();
    loadDownloads();

    // Добавляем обработчик на кнопку "Поиск" в фильтрах
    const searchBtn = document.querySelector('button[onclick="loadData()"]');
    if (searchBtn) {
        searchBtn.addEventListener('click', (e) => {
            e.preventDefault();
            loadData();
        });
    }
});