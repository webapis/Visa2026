/* Bulk Address and Travel lists: show the circular indicator only until the first real rows paint. */
(function () {
    if (window.visaBulkListLoading)
        return;

    function loadingLabel() {
        var lang = (document.documentElement.lang || "").toLowerCase();
        if (lang.indexOf("tr") === 0)
            return "Yükleniyor…";
        if (lang.indexOf("ru") === 0)
            return "Загрузка…";
        if (lang.indexOf("en") === 0)
            return "Loading…";
        return "Ýüklenýär…";
    }

    function panelVisible(panel) {
        if (!panel)
            return false;
        if (panel.classList.contains("dxbl-loading-panel-hidden"))
            return false;
        if (panel.getAttribute("aria-hidden") === "true" || panel.hasAttribute("hidden"))
            return false;
        var style = window.getComputedStyle(panel);
        if (style.display === "none" || style.visibility === "hidden")
            return false;
        return true;
    }

    function hasPaintedRows(grid) {
        var rows = grid.querySelectorAll("table tbody tr");
        for (var i = 0; i < rows.length; i++) {
            var row = rows[i];
            if (row.querySelector(".dxbl-skeleton, .dxbl-skeleton-item"))
                continue;
            if (row.classList.contains("dxbl-grid-empty-row")
                || row.classList.contains("visa-travel-row-progress"))
                continue;
            var text = (row.textContent || "").replace(/\s+/g, " ").trim();
            if (text.length > 0)
                return true;
        }
        return false;
    }

    function isLoading(grid) {
        if (hasPaintedRows(grid))
            return false;
        if (grid.querySelector(".dxbl-skeleton, .dxbl-skeleton-item, .dxbl-grid-empty-data-loading"))
            return true;
        var panels = grid.querySelectorAll(".dxbl-loading-panel");
        for (var i = 0; i < panels.length; i++) {
            if (panelVisible(panels[i]))
                return true;
        }
        return false;
    }

    function ensureOverlay(grid) {
        var overlay = null;
        for (var i = 0; i < grid.children.length; i++) {
            if (grid.children[i].classList && grid.children[i].classList.contains("visa-bulk-list-scroll-load")) {
                overlay = grid.children[i];
                break;
            }
        }
        if (overlay)
            return overlay;
        overlay = document.createElement("div");
        overlay.className = "visa-bulk-list-scroll-load";
        overlay.setAttribute("role", "progressbar");
        overlay.setAttribute("aria-label", loadingLabel());
        overlay.innerHTML = '<div class="visa-bulk-list-scroll-load__spin" aria-hidden="true"></div>';
        grid.appendChild(overlay);
        return overlay;
    }

    function syncGrid(grid) {
        var overlay = ensureOverlay(grid);
        overlay.setAttribute("aria-label", loadingLabel());
        var loading = isLoading(grid);
        grid.classList.toggle("is-loading", loading);
        grid.setAttribute("aria-busy", loading ? "true" : "false");
    }

    function syncAll() {
        document.querySelectorAll(".visa-bulk-list").forEach(syncGrid);
    }

    var scheduled = false;
    function schedule() {
        if (scheduled)
            return;
        scheduled = true;
        window.requestAnimationFrame(function () {
            scheduled = false;
            syncAll();
        });
    }

    var observer = new MutationObserver(schedule);
    observer.observe(document.documentElement, { childList: true, subtree: true, attributes: true, attributeFilter: ["class", "style", "hidden"] });
    document.addEventListener("scroll", schedule, true);
    document.addEventListener("DOMContentLoaded", syncAll);
    syncAll();

    window.visaBulkListLoading = { sync: syncAll };
})();
