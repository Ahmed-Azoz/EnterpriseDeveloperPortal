/**
 * Enterprise Developer Portal — Shared UI utilities
 * Covers: theme, sidebar, toast, skeleton, fetch, confirm modal, clipboard, formatting.
 * Loaded globally via _Layout.cshtml (after Bootstrap JS).
 */

(function (window) {
    'use strict';

    /* ══════════════════════════════════════════════════════════
       THEME
       ══════════════════════════════════════════════════════════ */
    var THEME_KEY = 'ep-theme';
    var THEME_DARK  = 'dark';
    var THEME_LIGHT = 'light';

    function getTheme() {
        return localStorage.getItem(THEME_KEY) || THEME_DARK;
    }

    function applyTheme(theme) {
        document.documentElement.setAttribute('data-bs-theme', theme);
        // Sync toggle icon
        var icon = document.getElementById('themeToggleIcon');
        if (icon) {
            icon.className = theme === THEME_LIGHT ? 'bi bi-moon-stars' : 'bi bi-sun';
        }
        var btn = document.getElementById('themeToggleBtn');
        if (btn) btn.title = theme === THEME_LIGHT ? 'Switch to Dark Mode' : 'Switch to Light Mode';
    }

    function initTheme() {
        applyTheme(getTheme());
        var btn = document.getElementById('themeToggleBtn');
        if (btn) {
            btn.addEventListener('click', function () {
                var next = getTheme() === THEME_DARK ? THEME_LIGHT : THEME_DARK;
                localStorage.setItem(THEME_KEY, next);
                applyTheme(next);
            });
        }
    }

    /* ══════════════════════════════════════════════════════════
       SIDEBAR
       ══════════════════════════════════════════════════════════ */
    var SIDEBAR_KEY = 'ep-sidebar-collapsed';

    function initSidebar() {
        var wrapper = document.getElementById('appWrapper');
        var sidebar = document.querySelector('.ep-sidebar');
        var collapseBtn = document.getElementById('sidebarCollapseBtn');
        var mobileToggle = document.getElementById('sidebarToggle');
        var backdrop = document.getElementById('sidebarBackdrop');

        // Restore state
        if (wrapper && localStorage.getItem(SIDEBAR_KEY) === '1') {
            wrapper.classList.add('sidebar-collapsed');
            if (collapseBtn) {
                var ci = collapseBtn.querySelector('i');
                if (ci) ci.className = 'bi bi-chevron-right';
            }
        }

        // Desktop collapse toggle
        if (collapseBtn) {
            collapseBtn.addEventListener('click', function () {
                var collapsed = wrapper.classList.toggle('sidebar-collapsed');
                localStorage.setItem(SIDEBAR_KEY, collapsed ? '1' : '0');
                var ci = this.querySelector('i');
                if (ci) ci.className = collapsed ? 'bi bi-chevron-right' : 'bi bi-chevron-left';
            });
        }

        // Mobile open
        if (mobileToggle) {
            mobileToggle.addEventListener('click', function () {
                if (sidebar) sidebar.classList.add('show');
                if (backdrop) backdrop.classList.add('show');
                document.body.style.overflow = 'hidden';
            });
        }

        // Mobile close via backdrop
        if (backdrop) {
            backdrop.addEventListener('click', closeMobileSidebar);
        }

        function closeMobileSidebar() {
            if (sidebar) sidebar.classList.remove('show');
            if (backdrop) backdrop.classList.remove('show');
            document.body.style.overflow = '';
        }

        // Close on ESC
        document.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' && sidebar && sidebar.classList.contains('show')) {
                closeMobileSidebar();
            }
        });
    }

    /* ══════════════════════════════════════════════════════════
       TOAST NOTIFICATIONS
       ══════════════════════════════════════════════════════════ */
    var TOAST_ICONS = {
        success: 'bi-check-circle-fill',
        danger:  'bi-x-circle-fill',
        warning: 'bi-exclamation-triangle-fill',
        info:    'bi-info-circle-fill',
        error:   'bi-x-circle-fill'
    };
    var TOAST_COLORS = {
        success: 'var(--ep-success-text)',
        danger:  'var(--ep-danger-text)',
        warning: 'var(--ep-warning-text)',
        info:    'var(--ep-accent-hover)',
        error:   'var(--ep-danger-text)'
    };

    /**
     * Show a toast notification.
     * @param {string} message
     * @param {'success'|'danger'|'warning'|'info'} type
     * @param {number} [delay=4500]
     */
    window.showToast = function (message, type, delay) {
        type  = type  || 'info';
        delay = delay || 4500;
        var type_key = type === 'error' ? 'danger' : type;
        var container = document.getElementById('toastContainer');
        if (!container) return;

        var iconCls  = TOAST_ICONS[type] || TOAST_ICONS.info;
        var iconClr  = TOAST_COLORS[type] || TOAST_COLORS.info;

        var el = document.createElement('div');
        el.className = 'toast align-items-center border-0';
        el.setAttribute('role', 'alert');
        el.setAttribute('aria-live', 'assertive');
        el.setAttribute('aria-atomic', 'true');
        el.innerHTML =
            '<div class="d-flex align-items-start gap-2 p-3">' +
            '<i class="bi ' + iconCls + ' mt-1 flex-shrink-0" style="color:' + iconClr + ';font-size:1rem"></i>' +
            '<div class="toast-body flex-grow-1 p-0" style="font-size:0.875rem">' + escapeHtml(message) + '</div>' +
            '<button type="button" class="btn-close flex-shrink-0 ms-2" data-bs-dismiss="toast" aria-label="Close"></button>' +
            '</div>';
        container.appendChild(el);
        var t = new bootstrap.Toast(el, { autohide: true, delay: delay });
        t.show();
        el.addEventListener('hidden.bs.toast', function () { el.remove(); });
    };

    /* ══════════════════════════════════════════════════════════
       CONFIRM MODAL (replaces window.confirm)
       ══════════════════════════════════════════════════════════ */

    /**
     * Show a styled confirmation dialog.
     * @param {string} message  Body text
     * @param {string} [title]  Modal title (default: "Confirm")
     * @param {'danger'|'warning'|'primary'} [variant] Button style (default: 'danger')
     * @returns {Promise<boolean>}
     */
    window.adminConfirm = function (message, title, variant) {
        return new Promise(function (resolve) {
            var el = document.getElementById('confirmModal');
            if (!el) { resolve(window.confirm(message)); return; }
            var titleEl   = el.querySelector('#confirmModalTitle');
            var bodyEl    = el.querySelector('#confirmModalBody');
            var confirmBtn = el.querySelector('#confirmModalOk');
            if (titleEl)   titleEl.textContent = title   || 'Confirm Action';
            if (bodyEl)    bodyEl.innerHTML = escapeHtml(message);
            if (confirmBtn) {
                confirmBtn.className = 'btn btn-' + (variant || 'danger') + ' btn-sm';
            }
            var modal = bootstrap.Modal.getOrCreateInstance(el);
            modal.show();
            var resolved = false;
            function done(val) {
                if (!resolved) { resolved = true; resolve(val); }
                modal.hide();
            }
            if (confirmBtn) {
                var handler = function () { confirmBtn.removeEventListener('click', handler); done(true); };
                confirmBtn.addEventListener('click', handler);
            }
            el.addEventListener('hidden.bs.modal', function onHide() {
                el.removeEventListener('hidden.bs.modal', onHide);
                done(false);
            });
        });
    };

    /* ══════════════════════════════════════════════════════════
       SKELETON LOADING
       ══════════════════════════════════════════════════════════ */

    /**
     * Replace a container's content with skeleton rows.
     * @param {string|HTMLElement} container  CSS selector or element
     * @param {number} [rows=5]
     * @param {Array<string>} [widths] — per-column widths, e.g. ['30%','50%','20%']
     */
    window.showSkeleton = function (container, rows, widths) {
        var el = typeof container === 'string' ? document.querySelector(container) : container;
        if (!el) return;
        rows   = rows   || 5;
        widths = widths || ['40%', '60%', '25%'];
        var html = '';
        for (var i = 0; i < rows; i++) {
            html += '<tr>';
            widths.forEach(function (w) {
                html += '<td><span class="skeleton skeleton-text" style="width:' + w + '"></span></td>';
            });
            html += '</tr>';
        }
        el.innerHTML = html;
    };

    /**
     * Clear skeleton rows from a container.
     * @param {string|HTMLElement} container
     */
    window.hideSkeleton = function (container) {
        var el = typeof container === 'string' ? document.querySelector(container) : container;
        if (el) el.innerHTML = '';
    };

    /** Render card skeleton placeholders inside a grid container. */
    window.showCardSkeleton = function (container, count) {
        var el = typeof container === 'string' ? document.querySelector(container) : container;
        if (!el) return;
        count = count || 4;
        var html = '';
        for (var i = 0; i < count; i++) {
            html += '<div class="col-sm-6 col-xl-4"><span class="skeleton skeleton-card d-block"></span></div>';
        }
        el.innerHTML = html;
    };

    /* ══════════════════════════════════════════════════════════
       FULL-PAGE OVERLAY
       ══════════════════════════════════════════════════════════ */
    window.showLoading = function () {
        var el = document.getElementById('loadingOverlay');
        if (el) el.style.display = 'flex';
    };
    window.hideLoading = function () {
        var el = document.getElementById('loadingOverlay');
        if (el) el.style.display = 'none';
    };

    /* ══════════════════════════════════════════════════════════
       FETCH WRAPPER
       ══════════════════════════════════════════════════════════ */

    /**
     * Reads the XSRF request token from the meta tag injected by _Layout.cshtml.
     * The token is generated server-side via IAntiforgery.GetAndStoreTokens().
     * @returns {string}
     */
    function getXsrfToken() {
        var meta = document.querySelector('meta[name="xsrf-token"]');
        return meta ? (meta.getAttribute('content') || '') : '';
    }

    /**
     * Thin fetch wrapper — no full-page loading overlay.
     * Automatically includes the X-XSRF-TOKEN antiforgery header on every request
     * so the global AutoValidateAntiforgeryTokenAttribute is satisfied.
     * Throws Error on non-OK responses (uses error field from JSON body).
     */
    window.adminFetch = async function (url, options) {
        options = options || {};
        var resp = await fetch(url, Object.assign({
            headers: Object.assign(
                {
                    'Content-Type': 'application/json',
                    'X-Requested-With': 'XMLHttpRequest',
                    'X-XSRF-TOKEN': getXsrfToken()
                },
                options.headers || {}
            )
        }, options));

        var contentType = resp.headers.get('content-type') || '';
        var data = contentType.includes('application/json') ? await resp.json() : null;

        if (!resp.ok) {
            var msg = (data && (data.error || data.message)) || ('Request failed (' + resp.status + ')');
            throw new Error(msg);
        }
        return data;
    };

    /* ══════════════════════════════════════════════════════════
       CLIPBOARD
       ══════════════════════════════════════════════════════════ */
    window.copyToClipboard = async function (text, label) {
        try {
            await navigator.clipboard.writeText(text);
            showToast((label || 'Value') + ' copied to clipboard.', 'success', 2500);
        } catch (e) {
            // Fallback
            var ta = document.createElement('textarea');
            ta.value = text;
            ta.style.cssText = 'position:fixed;opacity:0;top:0;left:0';
            document.body.appendChild(ta);
            ta.focus(); ta.select();
            try { document.execCommand('copy'); showToast((label || 'Value') + ' copied.', 'success', 2500); }
            catch (e2) { showToast('Copy failed. Please copy manually.', 'warning'); }
            document.body.removeChild(ta);
        }
    };

    /* ══════════════════════════════════════════════════════════
       HELPERS
       ══════════════════════════════════════════════════════════ */
    /**
     * Assigns raw HTML (typically a partial view response) to an element's innerHTML
     * and then re-creates/executes any <script> tags contained within it.
     * Browsers never execute <script> elements inserted via innerHTML - assigning
     * HTML directly silently drops any inline wiring inside a fetched partial (e.g.
     * click handlers, form submit handlers). Partials such as Permissions/Roles and
     * Permissions/_RoleEdit rely on their own embedded <script> block to wire up
     * behavior after being injected, so callers loading those partials MUST use this
     * helper instead of a plain innerHTML assignment.
     */
    window.setHtmlWithScripts = function (container, html) {
        if (typeof container === 'string') container = document.getElementById(container);
        if (!container) return;
        container.innerHTML = html || '';
        var scripts = Array.prototype.slice.call(container.querySelectorAll('script'));
        scripts.forEach(function (oldScript) {
            var newScript = document.createElement('script');
            for (var i = 0; i < oldScript.attributes.length; i++) {
                var attr = oldScript.attributes[i];
                newScript.setAttribute(attr.name, attr.value);
            }
            newScript.text = oldScript.textContent;
            oldScript.parentNode.replaceChild(newScript, oldScript);
        });
    };

    /* ══════════════════════════════════════════════════════════════════
       SEARCHABLE SELECT (lightweight, reusable, no external dependency)
       ════════════════════════════════════════════════════════════════ */
    /**
     * Adds a small search/filter input above a native <select> so users can
     * type to narrow down large option lists (User, Project, Environment,
     * Role, Resource/Table, API, Resource Type, Action, etc.).
     *
     * Includes a live "N Result(s)" counter, an inline clear (×) button,
     * an empty-state message ("No results found"), and Escape-to-clear
     * behavior — matching the standard searchable-dropdown UX used
     * consistently across the application.
     *
     * IMPORTANT: the native <select> element is left fully visible, enabled,
     * and untouched in the DOM (same id, same position, same
     * value/change semantics) — only non-matching <option> elements are
     * given the `hidden` attribute while the user types. This guarantees:
     *   - All existing code that reads/writes `select.value`, listens for
     *     `change`, or repopulates `innerHTML` keeps working unmodified.
     *   - Dependent-dropdown logic (Project → Environment, Project →
     *     API/Table, Resource Type → Action) is fully preserved.
     *   - Automated UI tests (e.g. Playwright `selectOption`) that target
     *     the <select> by id continue to work, because the control is never
     *     hidden or replaced.
     *
     * Safe to call multiple times on the same select (idempotent) and safe
     * to call after the select's options have been repopulated.
     *
     * @param {HTMLSelectElement|string} select element or element id
     */
    window.enhanceSearchableSelect = function (select) {
        if (typeof select === 'string') select = document.getElementById(select);
        if (!select || select.tagName !== 'SELECT' || select.dataset.searchableInit === '1') return;
        select.dataset.searchableInit = '1';

        var wrapper = document.createElement('div');
        wrapper.className = 'ep-searchable-select';

        var inputGroup = document.createElement('div');
        inputGroup.className = 'ep-searchable-input-group';

        var searchIcon = document.createElement('i');
        searchIcon.className = 'bi bi-search ep-searchable-icon';
        searchIcon.setAttribute('aria-hidden', 'true');

        var input = document.createElement('input');
        input.type = 'text';
        input.className = 'form-control ' + (select.classList.contains('form-select-sm') ? 'form-control-sm' : '') + ' ep-searchable-input';
        input.setAttribute('autocomplete', 'off');
        input.setAttribute('aria-label', 'Search options');
        input.placeholder = select.getAttribute('data-placeholder') || 'Search…';

        var clearBtn = document.createElement('button');
        clearBtn.type = 'button';
        clearBtn.className = 'ep-searchable-clear';
        clearBtn.setAttribute('aria-label', 'Clear search');
        clearBtn.innerHTML = '&times;';
        clearBtn.hidden = true;

        var meta = document.createElement('div');
        meta.className = 'ep-searchable-meta';

        inputGroup.appendChild(searchIcon);
        inputGroup.appendChild(input);
        inputGroup.appendChild(clearBtn);

        select.parentNode.insertBefore(wrapper, select);
        wrapper.appendChild(inputGroup);
        wrapper.appendChild(meta);
        wrapper.appendChild(select);

        // Options that are not real, selectable choices (a blank/placeholder
        // "-- Select … --" entry) are excluded from the result count so the
        // count reflects only genuinely matchable items.
        function isCountable(opt) {
            if (opt.disabled) return false;
            return (opt.value || '').trim() !== '';
        }

        function applyFilter(filterText) {
            var q = (filterText || '').trim().toLowerCase();
            var matches = 0;
            var countable = 0;
            Array.prototype.forEach.call(select.options, function (opt) {
                var counts = isCountable(opt);
                if (counts) countable++;
                if (!q) { opt.hidden = false; if (counts) matches++; return; }
                var text = (opt.textContent || '').toLowerCase();
                var isMatch = text.indexOf(q) !== -1;
                opt.hidden = !isMatch;
                if (isMatch && counts) matches++;
            });

            clearBtn.hidden = !q;

            if (!q) {
                meta.textContent = '';
                meta.hidden = true;
                select.classList.remove('ep-searchable-empty');
                return;
            }

            meta.hidden = false;
            if (countable === 0) {
                meta.textContent = '';
            } else if (matches === 0) {
                meta.textContent = 'No results found';
                select.classList.add('ep-searchable-empty');
            } else {
                meta.textContent = matches + (matches === 1 ? ' Result' : ' Results');
                select.classList.remove('ep-searchable-empty');
            }
        }

        input.addEventListener('input', function () {
            applyFilter(input.value);
        });

        // Escape closes the native dropdown (native behavior) and, when the
        // input already has focus with an open filter, clears it first so a
        // second Escape press dismisses the control as users expect.
        input.addEventListener('keydown', function (e) {
            if (e.key === 'Escape' || e.keyCode === 27) {
                if (input.value) {
                    input.value = '';
                    applyFilter('');
                    e.stopPropagation();
                } else {
                    select.focus();
                }
            }
        });

        clearBtn.addEventListener('click', function () {
            input.value = '';
            applyFilter('');
            input.focus();
        });

        // Clear the filter once a value is chosen so all options are
        // available again next time the dropdown is opened.
        select.addEventListener('change', function () {
            input.value = '';
            applyFilter('');
        });

        select._searchableRefresh = function () { applyFilter(input.value); };
        applyFilter('');
    };

    /** Resync a searchable select's filtered option list after its options were repopulated programmatically. */
    window.refreshSearchableSelect = function (select) {
        if (typeof select === 'string') select = document.getElementById(select);
        if (select && select._searchableRefresh) select._searchableRefresh();
    };

    /** Enhance every select in (or under) a container marked with data-searchable="true". */
    window.enhanceSearchableSelectsIn = function (container) {
        if (typeof container === 'string') container = document.getElementById(container);
        if (!container) return;
        var selects = container.querySelectorAll('select[data-searchable="true"]');
        Array.prototype.forEach.call(selects, function (s) { enhanceSearchableSelect(s); });
    };

    window.escapeHtml = function (str) {
        var d = document.createElement('div');
        d.appendChild(document.createTextNode(String(str == null ? '' : str)));
        return d.innerHTML;
    };

    window.debounce = function (fn, delay) {
        var timer;
        return function () {
            var ctx = this, args = arguments;
            clearTimeout(timer);
            timer = setTimeout(function () { fn.apply(ctx, args); }, delay || 300);
        };
    };

    window.formatDuration = function (ms) {
        if (ms == null) return '—';
        if (ms < 1000) return ms + 'ms';
        if (ms < 60000) return (ms / 1000).toFixed(1) + 's';
        return Math.floor(ms / 60000) + 'm ' + Math.round((ms % 60000) / 1000) + 's';
    };

    window.formatDateTime = function (isoStr) {
        if (!isoStr) return '—';
        try { return new Date(isoStr).toLocaleString(); } catch (e) { return isoStr; }
    };

    window.formatRelativeTime = function (isoStr) {
        if (!isoStr) return '—';
        try {
            var diff = Date.now() - new Date(isoStr).getTime();
            if (diff < 60000)  return 'just now';
            if (diff < 3600000) return Math.floor(diff / 60000)   + 'm ago';
            if (diff < 86400000) return Math.floor(diff / 3600000) + 'h ago';
            return Math.floor(diff / 86400000) + 'd ago';
        } catch (e) { return isoStr; }
    };

    window.formatBytes = function (bytes) {
        if (bytes == null) return '—';
        if (bytes < 1024)       return bytes + ' B';
        if (bytes < 1048576)    return (bytes / 1024).toFixed(1)    + ' KB';
        if (bytes < 1073741824) return (bytes / 1048576).toFixed(1) + ' MB';
        return (bytes / 1073741824).toFixed(2) + ' GB';
    };

    window.badgeHtml = function (text, cssClass) {
        return '<span class="ep-badge ' + (cssClass || 'ep-badge-neutral') + '">' + escapeHtml(text) + '</span>';
    };

    window.verbBadge = function (verb) {
        var v = (verb || '').toUpperCase();
        var cls = { GET: 'verb-get', POST: 'verb-post', PUT: 'verb-put', PATCH: 'verb-patch', DELETE: 'verb-delete' }[v] || 'ep-badge-neutral';
        return '<span class="ep-badge ' + cls + '" style="min-width:58px;justify-content:center">' + escapeHtml(v) + '</span>';
    };

    window.jobStatusBadge = function (status) {
        var s = (status || '').toLowerCase();
        var cls = { idle: 'job-status-idle', running: 'job-status-running', completed: 'job-status-completed', failed: 'job-status-failed' }[s] || 'job-status-idle';
        return '<span class="ep-badge ' + cls + '">' + escapeHtml(status || '—') + '</span>';
    };

    /* ── Char counter helper for modals ─────────────────────── */
    window.addCharCounter = function (inputId, maxLen) {
        var input = document.getElementById(inputId);
        if (!input) return;
        var counter = document.createElement('div');
        counter.className = 'char-counter';
        counter.textContent = '0 / ' + maxLen;
        input.parentNode.appendChild(counter);
        input.addEventListener('input', function () {
            counter.textContent = this.value.length + ' / ' + maxLen;
            counter.style.color = this.value.length > maxLen * 0.9 ? 'var(--ep-warning-text)' : '';
        });
    };

    /* ══════════════════════════════════════════════════════════
       INIT
       ══════════════════════════════════════════════════════════ */
    document.addEventListener('DOMContentLoaded', function () {
        initTheme();
        initSidebar();

        // Admin-module nav: track last visited sections
        var navLinks = document.querySelectorAll('.admin-module-nav .nav-link');
        navLinks.forEach(function (link) {
            link.addEventListener('click', function () {
                var href = this.getAttribute('href');
                if (href && href !== '#') {
                    try { localStorage.setItem('ep-last-admin', href); } catch(e) {}
                }
            });
        });

        // Hub cards: show "last visited" badge
        var lastAdmin = '';
        try { lastAdmin = localStorage.getItem('ep-last-admin') || ''; } catch(e) {}
        if (lastAdmin) {
            var cards = document.querySelectorAll('.ep-hub-card[href]');
            cards.forEach(function (card) {
                if (card.getAttribute('href') === lastAdmin) {
                    var badge = document.createElement('span');
                    badge.className = 'ep-badge ep-badge-accent ms-auto mt-1';
                    badge.style.fontSize = '0.68rem';
                    badge.textContent = 'Last visited';
                    var linkEl = card.querySelector('.hub-link');
                    if (linkEl) linkEl.appendChild(badge);
                }
            });
        }
    });

}(window));
