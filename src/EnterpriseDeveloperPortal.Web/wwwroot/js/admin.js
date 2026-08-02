/**
 * Shared admin utilities — toast notifications, loading overlay, fetch wrapper.
 * Loaded globally via _Layout.cshtml.
 */

/* ── Toast ────────────────────────────────────────────────────────────────── */
function showToast(message, type) {
    type = type || 'success';
    var container = document.getElementById('toastContainer');
    var el = document.createElement('div');
    el.className = 'toast align-items-center border-0 text-bg-' + type;
    el.setAttribute('role', 'alert');
    el.setAttribute('aria-live', 'assertive');
    el.innerHTML =
        '<div class="d-flex">' +
        '<div class="toast-body">' + escapeHtml(message) + '</div>' +
        '<button type="button" class="btn-close btn-close-white me-2 m-auto" data-bs-dismiss="toast"></button>' +
        '</div>';
    container.appendChild(el);
    var toast = new bootstrap.Toast(el, { autohide: true, delay: 4000 });
    toast.show();
    el.addEventListener('hidden.bs.toast', function () { el.remove(); });
}

/* ── Loading overlay ──────────────────────────────────────────────────────── */
function showLoading() {
    var el = document.getElementById('loadingOverlay');
    if (el) el.style.display = 'flex';
}
function hideLoading() {
    var el = document.getElementById('loadingOverlay');
    if (el) el.style.display = 'none';
}

/* ── Fetch wrapper ────────────────────────────────────────────────────────── */
async function adminFetch(url, options) {
    options = options || {};
    showLoading();
    try {
        var resp = await fetch(url, Object.assign({
            headers: { 'Content-Type': 'application/json', 'X-Requested-With': 'XMLHttpRequest' }
        }, options));
        var data = await resp.json();
        if (!resp.ok) {
            throw new Error(data.error || data.message || 'Request failed (' + resp.status + ')');
        }
        return data;
    } finally {
        hideLoading();
    }
}

/* ── Confirm dialog ───────────────────────────────────────────────────────── */
function adminConfirm(message) {
    return confirm(message || 'Are you sure?');
}

/* ── Helpers ──────────────────────────────────────────────────────────────── */
function escapeHtml(str) {
    var d = document.createElement('div');
    d.appendChild(document.createTextNode(String(str)));
    return d.innerHTML;
}

function formatDuration(ms) {
    if (ms == null) return '—';
    if (ms < 1000) return ms + 'ms';
    return (ms / 1000).toFixed(1) + 's';
}

function formatDateTime(isoStr) {
    if (!isoStr) return '—';
    try {
        return new Date(isoStr).toLocaleString();
    } catch (e) {
        return isoStr;
    }
}

function badgeHtml(text, cssClass) {
    return '<span class="badge ' + (cssClass || '') + '">' + escapeHtml(text) + '</span>';
}
