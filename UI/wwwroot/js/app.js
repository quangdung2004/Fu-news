// =============================================================================
// File: wwwroot/js/app.js
// Purpose: Global UI behaviors:
//   1. Loading indicator (overlay + progress bar) for form submits & AJAX
//   2. Offline mode: disable CRUD buttons when offline
//   3. Modal focus management (accessibility)
//   4. Toast helper for JS-initiated alerts
// =============================================================================

(function () {
    'use strict';

    // ── Selectors ──
    var overlay = document.getElementById('globalLoadingOverlay');
    var progressBar = document.getElementById('topProgressBar');
    var offlineFlag = document.getElementById('offlineFlag');
    var isOffline = offlineFlag && offlineFlag.dataset.offline === 'true';

    // ═══════════════════════════════════════════════════════════════════════
    // 1. Loading Indicator
    // ═══════════════════════════════════════════════════════════════════════

    function showLoading() {
        if (overlay) overlay.classList.add('active');
        if (progressBar) {
            progressBar.style.width = '0';
            progressBar.classList.remove('done');
            // Force reflow to restart animation
            void progressBar.offsetWidth;
            progressBar.classList.add('active');
        }
    }

    function hideLoading() {
        if (overlay) overlay.classList.remove('active');
        if (progressBar) {
            progressBar.classList.remove('active');
            progressBar.classList.add('done');
            setTimeout(function () {
                progressBar.style.width = '0';
                progressBar.classList.remove('done');
            }, 400);
        }
    }

    // ── Form submit: show loading + disable submit button ──
    document.addEventListener('submit', function (e) {
        var form = e.target;
        if (form.tagName !== 'FORM') return;

        // Don't intercept search/filter forms (GET method)
        if (form.method.toUpperCase() === 'GET') return;

        var submitBtn = form.querySelector('[type="submit"]');
        if (submitBtn) {
            submitBtn.disabled = true;
            var originalHtml = submitBtn.innerHTML;
            submitBtn.innerHTML =
                '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span> Processing…';
            // Restore after 10s safety net (in case page doesn't navigate)
            setTimeout(function () {
                submitBtn.disabled = false;
                submitBtn.innerHTML = originalHtml;
                hideLoading();
            }, 10000);
        }

        showLoading();
    });

    // ── Intercept fetch for AJAX loading ──
    var origFetch = window.fetch;
    window.fetch = function () {
        showLoading();
        return origFetch.apply(this, arguments)
            .then(function (response) {
                hideLoading();
                return response;
            })
            .catch(function (err) {
                hideLoading();
                throw err;
            });
    };

    // ═══════════════════════════════════════════════════════════════════════
    // 2. Offline Mode: Disable CRUD buttons
    // ═══════════════════════════════════════════════════════════════════════

    if (isOffline) {
        // Disable all create/edit/delete buttons
        var crudSelectors = [
            'a[href*="Create"]',
            'a[href*="Edit"]',
            'button[onclick*="delete"]',
            'button[onclick*="Delete"]',
            'button[onclick*="duplicate"]',
            'button[onclick*="Duplicate"]',
            '.btn-crud',
            'form[method="post"] button[type="submit"]'
        ];

        crudSelectors.forEach(function (sel) {
            document.querySelectorAll(sel).forEach(function (el) {
                el.classList.add('disabled');
                el.setAttribute('disabled', 'disabled');
                el.setAttribute('aria-disabled', 'true');
                el.setAttribute('title', 'Unavailable in offline mode');
                el.style.pointerEvents = 'none';
                el.style.opacity = '0.5';
            });
        });
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 3. Modal Focus Management (Accessibility)
    // ═══════════════════════════════════════════════════════════════════════

    document.addEventListener('shown.bs.modal', function (e) {
        var modal = e.target;
        var firstInput = modal.querySelector('input:not([type="hidden"]), textarea, select');
        if (firstInput) {
            firstInput.focus();
        }
    });

    // ═══════════════════════════════════════════════════════════════════════
    // 4. JS Toast Helper
    // ═══════════════════════════════════════════════════════════════════════

    window.showAppToast = function (message, type) {
        type = type || 'info';
        var bgClass = {
            success: 'bg-success text-white',
            danger: 'bg-danger text-white',
            warning: 'bg-warning text-dark',
            info: 'bg-info text-dark'
        }[type] || 'bg-secondary text-white';

        var iconClass = {
            success: 'bi-check-circle-fill',
            danger: 'bi-exclamation-triangle-fill',
            warning: 'bi-exclamation-circle-fill',
            info: 'bi-info-circle-fill'
        }[type] || 'bi-bell-fill';

        var container = document.querySelector('.toast-container.position-fixed')
            || createToastContainer();

        var toastId = 'jsToast_' + Date.now();
        var toastHtml =
            '<div id="' + toastId + '" class="toast align-items-center ' + bgClass + ' border-0 shadow-lg" ' +
            'role="alert" aria-live="assertive" aria-atomic="true" data-bs-delay="4000" data-bs-autohide="true">' +
            '<div class="d-flex">' +
            '<div class="toast-body fw-semibold">' +
            '<i class="bi ' + iconClass + ' me-2"></i> ' + escapeHtml(message) +
            '</div>' +
            '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>' +
            '</div></div>';

        container.insertAdjacentHTML('beforeend', toastHtml);
        var el = document.getElementById(toastId);
        var toast = new bootstrap.Toast(el);
        toast.show();

        // Clean up DOM after hidden
        el.addEventListener('hidden.bs.toast', function () {
            el.remove();
        });
    };

    function createToastContainer() {
        var c = document.createElement('div');
        c.className = 'toast-container position-fixed top-0 end-0 p-3';
        c.style.zIndex = '9999';
        document.body.appendChild(c);
        return c;
    }

    function escapeHtml(str) {
        var div = document.createElement('div');
        div.appendChild(document.createTextNode(str));
        return div.innerHTML;
    }

    // ═══════════════════════════════════════════════════════════════════════
    // 5. Keyboard Navigation: Skip to main content
    // ═══════════════════════════════════════════════════════════════════════

    // Add skip link if not present
    if (!document.getElementById('skipToMain')) {
        var skipLink = document.createElement('a');
        skipLink.id = 'skipToMain';
        skipLink.href = '#';
        skipLink.className = 'visually-hidden-focusable position-absolute top-0 start-0 p-2 bg-primary text-white';
        skipLink.textContent = 'Skip to main content';
        skipLink.style.zIndex = '10002';
        skipLink.addEventListener('click', function (e) {
            e.preventDefault();
            var main = document.querySelector('main[role="main"]');
            if (main) {
                main.setAttribute('tabindex', '-1');
                main.focus();
            }
        });
        document.body.insertBefore(skipLink, document.body.firstChild);
    }

})();
