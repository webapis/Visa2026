/* Travel lists: show a linear progress bar under the clicked row while history opens. */
(function () {
    if (window.visaTravelListHistory)
        return;

    var anchor = null;
    var anchorUntil = 0;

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

    function gridOf(node) {
        return node && node.closest ? node.closest(".visa-travel-list") : null;
    }

    function personRow(node) {
        return node && node.closest ? node.closest("tr[data-visa-travel-person]") : null;
    }

    function ignored(node) {
        if (!node || !node.closest)
            return true;
        return !!node.closest("button, a, input, textarea, select, .dxbl-grid-selection-cell, .visa-travel-history, .visa-travel-row-progress");
    }

    function nextContentRow(row) {
        var next = row.nextElementSibling;
        if (next && next.classList.contains("visa-travel-row-progress"))
            next = next.nextElementSibling;
        return next;
    }

    function rowExpanded(row) {
        var next = nextContentRow(row);
        if (!next)
            return false;
        if (next.querySelector && next.querySelector(".visa-travel-history"))
            return true;
        var cls = next.className || "";
        return cls.indexOf("detail") >= 0;
    }

    function scrollParent(node) {
        var current = node;
        while (current && current !== document.body) {
            var style = window.getComputedStyle(current);
            var overflowY = style.overflowY;
            if ((overflowY === "auto" || overflowY === "scroll") && current.scrollHeight > current.clientHeight + 1)
                return current;
            current = current.parentElement;
        }
        return document.scrollingElement || document.documentElement;
    }

    function rememberAnchor(row) {
        if (!row)
            return;
        anchor = {
            personId: row.getAttribute("data-visa-travel-person"),
            top: row.getBoundingClientRect().top
        };
        anchorUntil = Date.now() + 900;
    }

    function restoreAnchor() {
        if (!anchor || !anchor.personId || Date.now() > anchorUntil)
            return;
        var row = document.querySelector('.visa-travel-list tr[data-visa-travel-person="' + anchor.personId + '"]');
        if (!row)
            return;
        var delta = row.getBoundingClientRect().top - anchor.top;
        if (Math.abs(delta) < 1)
            return;
        var scroller = scrollParent(row);
        scroller.scrollTop += delta;
    }

    function removeProgressRows() {
        document.querySelectorAll(".visa-travel-list tr.visa-travel-row-progress").forEach(function (row) {
            row.remove();
        });
    }

    function ensureProgress(row) {
        if (!row || !row.parentNode)
            return;
        var next = row.nextElementSibling;
        if (next && next.classList.contains("visa-travel-row-progress"))
            return;
        var progress = document.createElement("tr");
        progress.className = "visa-travel-row-progress";
        var cell = document.createElement("td");
        cell.colSpan = Math.max(row.children.length, 1);
        cell.innerHTML = '<div class="visa-travel-linear" role="progressbar" aria-label="' + loadingLabel() + '"><div class="visa-travel-linear__bar"></div></div>';
        progress.appendChild(cell);
        row.parentNode.insertBefore(progress, row.nextSibling);
    }

    function clearLoading() {
        document.querySelectorAll(".visa-travel-list tr.visa-travel-row--loading").forEach(function (row) {
            row.classList.remove("visa-travel-row--loading");
            row.removeAttribute("aria-busy");
        });
        removeProgressRows();
    }

    function setLoading(personId) {
        clearLoading();
        if (!personId)
            return;
        var row = document.querySelector('.visa-travel-list tr[data-visa-travel-person="' + personId + '"]');
        if (!row)
            return;
        rememberAnchor(row);
        row.classList.add("visa-travel-row--loading");
        row.setAttribute("aria-busy", "true");
        ensureProgress(row);
    }

    function syncProgress() {
        var row = document.querySelector(".visa-travel-list tr.visa-travel-row--loading");
        if (!row) {
            removeProgressRows();
            return;
        }
        if (rowExpanded(row)) {
            clearLoading();
            return;
        }
        ensureProgress(row);
    }

    document.addEventListener("click", function (event) {
        var grid = gridOf(event.target);
        if (!grid || ignored(event.target))
            return;
        var row = personRow(event.target);
        if (!row)
            return;
        var personId = row.getAttribute("data-visa-travel-person");
        if (!personId)
            return;
        rememberAnchor(row);
        if (rowExpanded(row))
            clearLoading();
        else
            setLoading(personId);
        window.requestAnimationFrame(function () {
            restoreAnchor();
            window.requestAnimationFrame(restoreAnchor);
        });
    }, true);

    var observer = new MutationObserver(function () {
        syncProgress();
    });
    observer.observe(document.documentElement, { childList: true, subtree: true });

    window.visaTravelListHistory = {
        setLoading: setLoading,
        clearLoading: clearLoading,
        restoreAnchor: restoreAnchor
    };
})();