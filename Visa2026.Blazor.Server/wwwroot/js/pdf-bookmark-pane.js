(function () {
    var pdfjsPromise = null;
    var paneByIframe = new WeakMap();
    var tokenByIframe = new WeakMap();

    function loadPdfJs() {
        if (!pdfjsPromise) {
            pdfjsPromise = import("/lib/pdfjs/pdf.min.mjs").then(function (pdfjs) {
                if (pdfjs.GlobalWorkerOptions) {
                    pdfjs.GlobalWorkerOptions.workerSrc = "/lib/pdfjs/pdf.worker.min.mjs";
                }
                return pdfjs;
            });
        }
        return pdfjsPromise;
    }

    function blobBase(src) {
        if (!src) {
            return "";
        }
        var hash = src.indexOf("#");
        return hash >= 0 ? src.slice(0, hash) : src;
    }

    function currentHash(src) {
        if (!src) {
            return "view=FitH";
        }
        var hash = src.indexOf("#");
        return hash >= 0 ? src.slice(hash + 1) : "view=FitH";
    }

    function viewPart(hash) {
        var parts = String(hash || "").split("&").filter(function (part) {
            return part && part.indexOf("page=") !== 0 && part.indexOf("pagemode=") !== 0 && part.indexOf("navpanes=") !== 0;
        });
        return parts.length ? parts.join("&") : "view=FitH";
    }

    async function resolvePageNumber(pdf, dest) {
        if (!dest) {
            return 1;
        }
        var explicit = dest;
        if (typeof dest === "string") {
            explicit = await pdf.getDestination(dest);
        }
        if (!explicit || !explicit.length) {
            return 1;
        }
        var ref = explicit[0];
        if (typeof ref === "number") {
            return ref + 1;
        }
        try {
            var index = await pdf.getPageIndex(ref);
            return index + 1;
        } catch (err) {
            return 1;
        }
    }

    async function flattenOutline(pdf, items, depth, rows) {
        if (!items || !items.length) {
            return;
        }
        for (var i = 0; i < items.length; i++) {
            var item = items[i];
            if (!item) {
                continue;
            }
            var title = (item.title || "").trim();
            if (title) {
                rows.push({
                    title: title,
                    depth: depth,
                    page: await resolvePageNumber(pdf, item.dest)
                });
            }
            if (item.items && item.items.length) {
                await flattenOutline(pdf, item.items, depth + 1, rows);
            }
        }
    }

    function jumpToPage(iframe, page) {
        var src = iframe.getAttribute("src") || "";
        var base = blobBase(src);
        if (!base) {
            return;
        }
        var hash = viewPart(currentHash(src));
        iframe.setAttribute("src", base + "#page=" + page + "&" + hash);
    }

    function renderPane(iframe, rows) {
        var shell = iframe.closest(".app-item-doc-copies-preview__viewer-shell, .report-package-inline-preview__viewer-shell");
        if (!shell) {
            return;
        }
        var existing = paneByIframe.get(iframe);
        if (existing && existing.parentNode === shell) {
            existing.remove();
        }
        if (!rows.length) {
            shell.classList.remove("visa-pdf-bookmarks-open");
            paneByIframe.delete(iframe);
            return;
        }
        var pane = document.createElement("nav");
        pane.className = "visa-pdf-bookmark-pane";
        pane.setAttribute("aria-label", "Bookmarks");
        var list = document.createElement("div");
        list.className = "visa-pdf-bookmark-pane__list";
        rows.forEach(function (row) {
            var button = document.createElement("button");
            button.type = "button";
            button.className = "visa-pdf-bookmark-pane__item" + (row.depth > 0 ? " visa-pdf-bookmark-pane__item--child" : " visa-pdf-bookmark-pane__item--group");
            button.style.paddingLeft = (10 + row.depth * 14) + "px";
            button.textContent = row.title;
            button.title = row.title;
            button.addEventListener("click", function () {
                jumpToPage(iframe, row.page);
            });
            list.appendChild(button);
        });
        pane.appendChild(list);
        shell.classList.add("visa-pdf-bookmarks-open");
        shell.insertBefore(pane, iframe);
        paneByIframe.set(iframe, pane);
    }

    async function syncIframe(iframe) {
        var src = iframe.getAttribute("src") || "";
        if (!src || src.indexOf("blob:") !== 0) {
            renderPane(iframe, []);
            return;
        }
        var token = (tokenByIframe.get(iframe) || 0) + 1;
        tokenByIframe.set(iframe, token);
        try {
            var response = await fetch(blobBase(src));
            var buffer = await response.arrayBuffer();
            if (tokenByIframe.get(iframe) !== token) {
                return;
            }
            var pdfjs = await loadPdfJs();
            var loadingTask = pdfjs.getDocument({ data: new Uint8Array(buffer) });
            var pdf = await loadingTask.promise;
            var outline = await pdf.getOutline();
            var rows = [];
            await flattenOutline(pdf, outline, 0, rows);
            if (tokenByIframe.get(iframe) !== token) {
                return;
            }
            renderPane(iframe, rows);
            if (typeof pdf.destroy === "function") {
                pdf.destroy();
            }
        } catch (err) {
            if (tokenByIframe.get(iframe) === token) {
                renderPane(iframe, []);
            }
        }
    }

    function scan() {
        var iframes = document.querySelectorAll("iframe.app-item-doc-copies-preview__iframe");
        for (var i = 0; i < iframes.length; i++) {
            var iframe = iframes[i];
            var src = iframe.getAttribute("src") || "";
            var previous = iframe.getAttribute("data-visa-bookmark-src") || "";
            if (previous === src) {
                continue;
            }
            iframe.setAttribute("data-visa-bookmark-src", src);
            if (blobBase(previous) === blobBase(src) && paneByIframe.get(iframe)) {
                continue;
            }
            syncIframe(iframe);
        }
    }

    var scheduled = false;
    function scheduleScan() {
        if (scheduled) {
            return;
        }
        scheduled = true;
        window.requestAnimationFrame(function () {
            scheduled = false;
            scan();
        });
    }

    var observer = new MutationObserver(scheduleScan);
    function start() {
        observer.observe(document.documentElement, {
            childList: true,
            subtree: true,
            attributes: true,
            attributeFilter: ["src"]
        });
        scan();
    }

    if (document.readyState === "loading") {
        document.addEventListener("DOMContentLoaded", start);
    } else {
        start();
    }
})();