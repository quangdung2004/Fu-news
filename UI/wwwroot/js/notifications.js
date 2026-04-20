/**
 * Notification Center – SignalR Client
 * Connects to the backend hub and manages notification state in localStorage.
 */

(function () {
    'use strict';

    /* ============================
       CONFIG & STATE
       ============================ */
    const MAX_NOTIFICATIONS = 10;
    const STORAGE_KEY = 'funews_notifications';
    const UNREAD_KEY = 'funews_unread_count';

    const hubUrl = document.getElementById('notification-hub-url')?.dataset.hubUrl;

    let connection = null;
    let notifications = [];
    let unreadCount = 0;

    /* ============================
       DOM REFERENCES
       ============================ */
    const bellBtn = document.getElementById('notification-bell');
    const badge = document.getElementById('notification-badge');
    const dropdown = document.getElementById('notification-dropdown');
    const listEl = document.getElementById('notification-list');
    const statusEl = document.getElementById('notification-status');
    const markReadBtn = document.getElementById('notification-mark-read');
    const clearBtn = document.getElementById('notification-clear');
    const toastContainer = document.getElementById('notification-toast-container');

    /* ============================
       PERSISTENCE – localStorage
       ============================ */
    function saveState() {
        try {
            localStorage.setItem(STORAGE_KEY, JSON.stringify(notifications));
            localStorage.setItem(UNREAD_KEY, String(unreadCount));
        } catch (_) { /* quota exceeded – silently fail */ }
    }

    function loadState() {
        try {
            const raw = localStorage.getItem(STORAGE_KEY);
            if (raw) {
                notifications = JSON.parse(raw).slice(0, MAX_NOTIFICATIONS);
            }
            const uc = localStorage.getItem(UNREAD_KEY);
            unreadCount = uc ? parseInt(uc, 10) : 0;
        } catch (_) {
            notifications = [];
            unreadCount = 0;
        }
    }

    /* ============================
       RENDER HELPERS
       ============================ */
    function formatTime(isoStr) {
        try {
            const d = new Date(isoStr);
            if (isNaN(d.getTime())) return '';
            const hh = String(d.getHours()).padStart(2, '0');
            const mm = String(d.getMinutes()).padStart(2, '0');
            const dd = String(d.getDate()).padStart(2, '0');
            const MM = String(d.getMonth() + 1).padStart(2, '0');
            return `${hh}:${mm} ${dd}/${MM}`;
        } catch (_) { return ''; }
    }

    function renderBadge() {
        if (unreadCount > 0) {
            badge.textContent = unreadCount > 99 ? '99+' : unreadCount;
            badge.classList.remove('d-none');
        } else {
            badge.classList.add('d-none');
        }
    }

    function renderList() {
        if (notifications.length === 0) {
            listEl.innerHTML = `
                <div class="notification-empty">
                    <i class="bi bi-bell-slash"></i>
                    <p>No notifications yet</p>
                </div>`;
            return;
        }

        listEl.innerHTML = notifications.map((n, idx) => {
            const isUnread = idx < unreadCount;
            const iconClass = n.status ? 'article' : 'draft';
            const iconName = n.status ? 'bi-newspaper' : 'bi-file-earmark-text';
            return `
                <div class="notification-item ${isUnread ? 'unread' : ''}" data-id="${n.id}">
                    <div class="notification-item-icon ${iconClass}">
                        <i class="bi ${iconName}"></i>
                    </div>
                    <div class="notification-item-content">
                        <p class="notification-item-title" title="${escapeHtml(n.title)}">${escapeHtml(n.title)}</p>
                        <p class="notification-item-time">
                            <i class="bi bi-clock"></i> ${formatTime(n.createdAt)}
                            ${n.status ? '<span class="ms-2 text-success" style="font-size:.65rem"><i class="bi bi-check-circle-fill"></i> Published</span>'
                    : '<span class="ms-2 text-warning" style="font-size:.65rem"><i class="bi bi-pencil-fill"></i> Draft</span>'}
                        </p>
                    </div>
                </div>`;
        }).join('');
    }

    function escapeHtml(str) {
        const div = document.createElement('div');
        div.textContent = str || '';
        return div.innerHTML;
    }

    function renderAll() {
        renderBadge();
        renderList();
    }

    /* ============================
       TOAST
       ============================ */
    function showToast(title) {
        const id = 'toast-' + Date.now();
        const html = `
            <div id="${id}" class="toast" role="alert" aria-live="assertive" aria-atomic="true" data-bs-delay="4500">
                <div class="toast-accent"></div>
                <div class="toast-header">
                    <i class="bi bi-bell-fill me-2"></i>
                    <strong class="me-auto">New Article</strong>
                    <small class="opacity-75">just now</small>
                    <button type="button" class="btn-close btn-close-white ms-2" data-bs-dismiss="toast"></button>
                </div>
                <div class="toast-body">${escapeHtml(title)}</div>
            </div>`;
        toastContainer.insertAdjacentHTML('beforeend', html);

        const toastEl = document.getElementById(id);
        const bsToast = new bootstrap.Toast(toastEl);
        bsToast.show();

        // Remove from DOM after hidden
        toastEl.addEventListener('hidden.bs.toast', () => toastEl.remove());
    }

    /* ============================
       CONNECTION STATUS
       ============================ */
    function setStatus(state) {
        statusEl.className = 'notification-status'; // reset
        if (state === 'connected') {
            statusEl.classList.add('connected');
            statusEl.innerHTML = '<i class="bi bi-circle-fill"></i> Connected';
        } else if (state === 'offline') {
            statusEl.classList.add('offline');
            statusEl.innerHTML = '<i class="bi bi-exclamation-triangle-fill"></i> Offline Notifications';
        } else if (state === 'error') {
            statusEl.classList.add('error');
            statusEl.innerHTML = '<i class="bi bi-x-circle-fill"></i> Connection Error';
        }
    }

    /* ============================
       SIGNALR CONNECTION
       ============================ */
    function initSignalR() {
        if (!hubUrl) {
            console.warn('[Notifications] Hub URL not configured.');
            setStatus('error');
            return;
        }

        connection = new signalR.HubConnectionBuilder()
            .withUrl(hubUrl)
            .withAutomaticReconnect([0, 2000, 5000, 10000, 30000]) // retry intervals
            .configureLogging(signalR.LogLevel.Warning)
            .build();

        // Lifecycle
        connection.onreconnecting(() => setStatus('offline'));
        connection.onreconnected(() => setStatus('connected'));
        connection.onclose(() => setStatus('error'));

        // Listen for "NewArticle"
        connection.on('NewArticle', (payload) => {
            const notification = {
                id: payload.id || crypto.randomUUID(),
                title: payload.title || 'Untitled',
                createdAt: payload.createdAt || new Date().toISOString(),
                status: payload.status ?? true,
                read: false
            };

            // Push to front, keep max 10
            notifications.unshift(notification);
            if (notifications.length > MAX_NOTIFICATIONS) {
                notifications = notifications.slice(0, MAX_NOTIFICATIONS);
            }

            unreadCount = Math.min(unreadCount + 1, notifications.length);

            saveState();
            renderAll();
            showToast(notification.title);
        });

        // Start
        connection.start()
            .then(() => {
                console.log('[Notifications] Connected to hub.');
                setStatus('connected');
            })
            .catch((err) => {
                console.error('[Notifications] Connection failed:', err);
                setStatus('error');
            });
    }

    /* ============================
       DROPDOWN TOGGLE
       ============================ */
    function toggleDropdown(e) {
        e.stopPropagation();
        dropdown.classList.toggle('show');
    }

    function closeDropdown() {
        dropdown.classList.remove('show');
    }

    // Click outside to close
    document.addEventListener('click', (e) => {
        if (!dropdown.contains(e.target) && e.target !== bellBtn && !bellBtn.contains(e.target)) {
            closeDropdown();
        }
    });

    // Escape to close
    document.addEventListener('keydown', (e) => {
        if (e.key === 'Escape') closeDropdown();
    });

    /* ============================
       ACTIONS
       ============================ */
    function markAllRead() {
        unreadCount = 0;
        notifications = notifications.map(n => ({ ...n, read: true }));
        saveState();
        renderAll();
    }

    function clearAll() {
        notifications = [];
        unreadCount = 0;
        saveState();
        renderAll();
    }

    /* ============================
       INIT
       ============================ */
    function init() {
        if (!bellBtn) return; // guard – elements not present

        loadState();
        renderAll();

        bellBtn.addEventListener('click', toggleDropdown);
        markReadBtn.addEventListener('click', (e) => { e.stopPropagation(); markAllRead(); });
        clearBtn.addEventListener('click', (e) => { e.stopPropagation(); clearAll(); });

        initSignalR();
    }

    // Run when DOM is ready
    if (document.readyState === 'loading') {
        document.addEventListener('DOMContentLoaded', init);
    } else {
        init();
    }
})();
