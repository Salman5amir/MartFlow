// Shared helpers for every Tabulator grid in the project.

// Escape text before putting it in HTML (stops script injection from user data).
window.esc = function (value) {
    const d = document.createElement("div");
    d.textContent = value == null ? "" : String(value);
    return d.innerHTML;
};

window.showAlert = function (message, type) {
    const box = document.getElementById("alertBox");
    if (!box) return;
    box.innerHTML =
        '<div class="alert alert-' + (type || "success") + ' alert-dismissible fade show" role="alert">' +
        esc(message) +
        '<button type="button" class="btn-close" data-bs-dismiss="alert"></button></div>';
};

// opts: selector, dataUrl, columns, pageSize, getFilters() -> { name: value }
window.createGrid = function (opts) {
    const getFilters = opts.getFilters || function () { return {}; };

    const table = new Tabulator(opts.selector, {
        ajaxURL: opts.dataUrl,

        // Build the URL the server receives: page, size, sort, dir + our filters
        ajaxURLGenerator: function (url, config, params) {
            const q = new URLSearchParams();
            q.set("page", params.page || 1);
            q.set("size", params.size || opts.pageSize || 10);
            if (params.sort && params.sort.length) {
                q.set("sort", params.sort[0].field);
                q.set("dir", params.sort[0].dir);
            }
            const f = getFilters();
            Object.keys(f).forEach(function (k) {
                if (f[k] !== null && f[k] !== undefined && f[k] !== "") q.set(k, f[k]);
            });
            return url + "?" + q.toString();
        },

        pagination: true,
        paginationMode: "remote",              // server-side pagination
        paginationSize: opts.pageSize || 10,
        paginationSizeSelector: [10, 25, 50],
        paginationCounter: "rows",
        sortMode: "remote",                    // server-side sorting

        layout: "fitColumns",
        placeholder: "No records found",
        columns: opts.columns
    });

    // Query string for the export buttons: same filters + current sort, no page
    function exportQuery() {
        const q = new URLSearchParams();
        const f = getFilters();
        Object.keys(f).forEach(function (k) {
            if (f[k] !== null && f[k] !== undefined && f[k] !== "") q.set(k, f[k]);
        });
        const s = table.getSorters();
        if (s.length) { q.set("sort", s[0].field); q.set("dir", s[0].dir); }
        return q.toString();
    }

    return {
        table: table,
        reloadFirstPage: function () { table.setPage(1); },
        reloadCurrent: function () { table.replaceData(); },
        download: function (url) { window.location.href = url + "?" + exportQuery(); }
    };
};