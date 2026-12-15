window.visaCaseWorkspaceNav = window.visaCaseWorkspaceNav || (function () {
    var holds = 0;
    var rightWidthStorageKey = "visa.caseRight.widthPx.v2";
    var rightDefaultWidth = 560;
    var rightMinWidth = 360;
    var rightMinMain = 320;

    function shell() {
        return document.getElementById("visa-app-shell");
    }

    function caseVisible() {
        var nodes = document.querySelectorAll(".officer-case-workspace");
        for (var i = 0; i < nodes.length; i++) {
            if (nodes[i].getClientRects().length > 0)
                return true;
        }
        return false;
    }

    function apply() {
        var el = shell();
        if (!el)
            return;
        // Keep the XAF left navigation open while a case is on screen.
        el.classList.remove("visa-app-shell--nav-collapsed-for-case");
        fitPeopleLinks();
        fitWorkPermitItems();
        fitCaseRight();
    }

    // Bottom edge of the visible case, so the list's horizontal bar stays on screen
    // when the case's own vertical scroller is at the top.
    // skipMatch: ignore nested issued overflow hosts (height:100% + overflow:auto cages).
    function visibleBottom(el, skipMatch) {
        var limit = window.innerHeight;
        var node = el.parentElement;
        while (node && node !== document.documentElement) {
            if (skipMatch && node.matches && node.matches(skipMatch)) {
                node = node.parentElement;
                continue;
            }
            var style = window.getComputedStyle(node);
            var overflowY = style.overflowY;
            var bounded = overflowY === "auto" || overflowY === "scroll";
            if (bounded) {
                var height = style.height;
                var maxHeight = style.maxHeight;
                var hasBox = (height && height !== "auto") || (maxHeight && maxHeight !== "none");
                if (!hasBox && node.scrollHeight <= node.clientHeight + 2)
                    bounded = false;
            }
            if (bounded) {
                var rect = node.getBoundingClientRect();
                if (rect.height > 40 && rect.bottom < limit)
                    limit = rect.bottom;
            }
            node = node.parentElement;
        }
        return limit;
    }

    function fitScrollBox(el, extraBottom, skipMatch) {
        if (!el.getClientRects().length)
            return;
        var top = el.getBoundingClientRect().top;
        var height = Math.floor(visibleBottom(el, skipMatch) - top - extraBottom);
        if (height < 120)
            height = 120;
        var px = height + "px";
        if (el.style.height !== px) {
            el.style.height = px;
            el.style.maxHeight = px;
        }
    }

    // People & links table fills the visible case under the summary.
    function fitPeopleLinks() {
        var scrollers = document.querySelectorAll(".officer-case-workspace .cw-people-links-scroll");
        for (var i = 0; i < scrollers.length; i++) {
            var scroller = scrollers[i];
            var bottom = 8;
            var main = scroller.closest(".cw-main");
            if (main) {
                var mainStyle = window.getComputedStyle(main);
                bottom += parseFloat(mainStyle.paddingBottom) || 0;
                bottom += parseFloat(mainStyle.borderBottomWidth) || 0;
            }
            fitScrollBox(scroller, bottom);
        }
    }

    // Issued visa, invitation people, and work-permit items fill the case under the form.
    function fitWorkPermitItems() {
        var lists = document.querySelectorAll(".officer-case-workspace .cw-issued-list-fill");
        for (var i = 0; i < lists.length; i++) {
            var list = lists[i];
            if (!list.getClientRects().length)
                continue;
            var bottom = 8;
            var main = list.closest(".cw-main");
            if (main) {
                var mainStyle = window.getComputedStyle(main);
                bottom += parseFloat(mainStyle.paddingBottom) || 0;
                bottom += parseFloat(mainStyle.borderBottomWidth) || 0;
            }
            // Shared tab strip panel chrome (padding + border under the list).
            var tabPanel = list.closest("[role='tabpanel']");
            if (tabPanel) {
                var tabPanelStyle = window.getComputedStyle(tabPanel);
                bottom += parseFloat(tabPanelStyle.paddingBottom) || 0;
                bottom += parseFloat(tabPanelStyle.borderBottomWidth) || 0;
            }
            var section = list.closest(".wp-split-items");
            if (section) {
                var sectionStyle = window.getComputedStyle(section);
                bottom += parseFloat(sectionStyle.paddingBottom) || 0;
                bottom += parseFloat(sectionStyle.borderBottomWidth) || 0;
            }
            var catalog = list.closest(".issue-issued-header-slot");
            if (catalog) {
                var catalogStyle = window.getComputedStyle(catalog);
                bottom += parseFloat(catalogStyle.paddingBottom) || 0;
            }
            var card = list.closest(".cw-card");
            if (card) {
                var cardStyle = window.getComputedStyle(card);
                bottom += parseFloat(cardStyle.paddingBottom) || 0;
                bottom += parseFloat(cardStyle.borderBottomWidth) || 0;
            }
            // Skip issued stack cages so the list grows into free Application Result height.
            fitScrollBox(list, bottom,
                ".cw-wp-tab, .cw-issued-panel, .cw-hybrid-issued, .cw-hybrid--section-result, " +
                ".issue-issued-header-slot, .issue-issued-header-slot-panel, " +
                ".resminamalar-slot-panel__body, .resminamalar-slot-panel__catalog, .wp-split-items");
        }
    }

    // Templates / Overview / Progress right pane: fill the window under its top edge.
    // Do not match the hybrid tab column height (People, Invitation, Rejection, Issued visa).
    function fitCaseRight() {
        var panels = document.querySelectorAll(".officer-case-workspace .cw-layout--right-case > .cw-case-right");
        for (var i = 0; i < panels.length; i++) {
            var panel = panels[i];
            if (!panel.getClientRects().length)
                continue;
            // Narrow stacked layout: let CSS height:auto win.
            if (window.matchMedia && window.matchMedia("(max-width: 1100px)").matches) {
                panel.style.height = "";
                panel.style.maxHeight = "";
                continue;
            }
            fitScrollBox(panel, 8);
        }
    }

    function rightLayout() {
        return document.querySelector(".officer-case-workspace .cw-layout--right-case");
    }

    function clampRightWidth(layout, width) {
        var max = rightDefaultWidth * 2;
        if (layout && layout.clientWidth > 0)
            max = Math.max(rightMinWidth, layout.clientWidth - rightMinMain);
        return Math.max(rightMinWidth, Math.min(max, Math.round(width)));
    }

    function readSavedRightWidth() {
        try {
            var raw = sessionStorage.getItem(rightWidthStorageKey);
            if (!raw)
                return 0;
            var saved = JSON.parse(raw);
            if (saved && saved.width > 0)
                return saved.width;
        } catch (e) { }
        return 0;
    }

    function persistRightWidth(width) {
        try {
            sessionStorage.setItem(rightWidthStorageKey, JSON.stringify({ width: width }));
        } catch (e) { }
    }

    function setRightWidth(layout, width, persist) {
        if (!layout)
            return 0;
        var next = clampRightWidth(layout, width);
        layout.style.setProperty("--cw-case-right-width", next + "px");
        layout.classList.add("cw-layout--right-sized");
        if (persist)
            persistRightWidth(next);
        return next;
    }

    function restoreRightWidth(layout) {
        if (!layout)
            return;
        var saved = readSavedRightWidth();
        setRightWidth(layout, saved > 0 ? saved : rightDefaultWidth, false);
    }

    function bindRightPanelResize() {
        var layout = rightLayout();
        if (!layout)
            return;
        restoreRightWidth(layout);

        var handle = layout.querySelector(".cw-case-right__resize");
        if (!handle || handle.getAttribute("data-cw-resize-bound") === "1")
            return;
        handle.setAttribute("data-cw-resize-bound", "1");

        var dragging = false;
        var activePointerId = null;
        var resizeRafId = 0;
        var pendingClientX = 0;

        var detachDocDrag = function () {
            document.removeEventListener("pointermove", onDocPointerMove);
            document.removeEventListener("pointerup", onDocPointerUp);
            document.removeEventListener("pointercancel", onDocPointerUp);
        };

        var flushResizeFrame = function () {
            resizeRafId = 0;
            if (!dragging)
                return;
            var rect = layout.getBoundingClientRect();
            var width = rect.right - pendingClientX;
            setRightWidth(layout, width, false);
        };

        var scheduleResize = function (clientX) {
            pendingClientX = clientX;
            if (resizeRafId)
                return;
            resizeRafId = window.requestAnimationFrame(flushResizeFrame);
        };

        var stopDrag = function () {
            if (!dragging)
                return;
            dragging = false;
            activePointerId = null;
            detachDocDrag();
            if (resizeRafId) {
                window.cancelAnimationFrame(resizeRafId);
                resizeRafId = 0;
                flushResizeFrame();
            }
            layout.classList.remove("cw-layout--right-resizing");
            document.body.style.cursor = "";
            document.body.style.userSelect = "";
            var current = layout.style.getPropertyValue("--cw-case-right-width");
            var px = parseInt(current, 10);
            if (px > 0)
                setRightWidth(layout, px, true);
        };

        var onDocPointerMove = function (event) {
            if (!dragging || event.pointerId !== activePointerId)
                return;
            event.preventDefault();
            scheduleResize(event.clientX);
        };

        var onDocPointerUp = function (event) {
            if (!dragging || (event.pointerId != null && event.pointerId !== activePointerId))
                return;
            stopDrag();
        };

        handle.addEventListener("pointerdown", function (event) {
            if (event.button !== 0)
                return;
            event.preventDefault();
            event.stopPropagation();
            dragging = true;
            activePointerId = event.pointerId != null ? event.pointerId : -1;
            layout.classList.add("cw-layout--right-resizing");
            document.body.style.cursor = "col-resize";
            document.body.style.userSelect = "none";
            document.addEventListener("pointermove", onDocPointerMove, { passive: false });
            document.addEventListener("pointerup", onDocPointerUp);
            document.addEventListener("pointercancel", onDocPointerUp);
            scheduleResize(event.clientX);
        });

        handle.addEventListener("dblclick", function (event) {
            event.preventDefault();
            try {
                sessionStorage.removeItem(rightWidthStorageKey);
            } catch (e) { }
            setRightWidth(layout, rightDefaultWidth, false);
        });
    }

    window.addEventListener("resize", apply);
    var fitScheduled = false;
    document.addEventListener("scroll", function () {
        if (fitScheduled)
            return;
        fitScheduled = true;
        requestAnimationFrame(function () {
            fitScheduled = false;
            fitPeopleLinks();
            fitWorkPermitItems();
            fitCaseRight();
        });
    }, true);
    document.addEventListener("click", function () {
        if (holds > 0)
            requestAnimationFrame(apply);
    }, true);

    // Arrow keys on shared Application / result tab strips (role=tablist.cw-hybrid__level2).
    document.addEventListener("keydown", function (event) {
        if (event.key !== "ArrowLeft" && event.key !== "ArrowRight" && event.key !== "Home" && event.key !== "End")
            return;
        var tab = event.target && event.target.closest
            ? event.target.closest(".cw-hybrid__level2 [role='tab']")
            : null;
        if (!tab)
            return;
        var list = tab.closest(".cw-hybrid__level2");
        if (!list)
            return;
        var tabs = list.querySelectorAll("[role='tab']:not(:disabled)");
        if (!tabs.length)
            return;
        var index = -1;
        for (var i = 0; i < tabs.length; i++) {
            if (tabs[i] === tab) {
                index = i;
                break;
            }
        }
        if (index < 0)
            return;
        var next = index;
        if (event.key === "ArrowLeft")
            next = (index - 1 + tabs.length) % tabs.length;
        else if (event.key === "ArrowRight")
            next = (index + 1) % tabs.length;
        else if (event.key === "Home")
            next = 0;
        else
            next = tabs.length - 1;
        if (next === index)
            return;
        event.preventDefault();
        tabs[next].focus();
        tabs[next].click();
    }, true);

    if (window.MutationObserver) {
        var observer = new MutationObserver(function () {
            if (holds > 0 || caseVisible())
                apply();
        });
        observer.observe(document.documentElement, { childList: true, subtree: true });
    }

    return {
        hold: function () {
            holds++;
            apply();
            requestAnimationFrame(apply);
        },
        release: function () {
            holds = Math.max(0, holds - 1);
            apply();
        },
        bindRightPanelResize: bindRightPanelResize,
        readActiveSummaryField: function () {
            var el = document.activeElement;
            if (!el || typeof el.closest !== "function")
                return null;
            // Location chips / address search-select commit via ValueChanged.
            // Reading el.value (search box or edit button) would wipe the selected address.
            if (el.closest(".cw-loc-ms") || el.closest(".cw-addr-ac"))
                return null;
            var host = el.closest("[data-summary-key]");
            if (!host)
                return null;
            return {
                key: host.getAttribute("data-summary-key") || "",
                kind: host.getAttribute("data-summary-kind") || "",
                value: "value" in el ? (el.value || "") : ""
            };
        },
        readSummaryLocationChips: function () {
            var rows = [];
            var hosts = document.querySelectorAll(".cw-summary-form [data-summary-key]");
            for (var i = 0; i < hosts.length; i++) {
                var host = hosts[i];
                var loc = host.querySelector(".cw-loc-ms");
                if (!loc)
                    continue;
                var value = (loc.getAttribute("data-loc-value") || "").trim();
                if (!value)
                    continue;
                rows.push({
                    key: host.getAttribute("data-summary-key") || "",
                    value: value
                });
            }
            return rows;
        },
        selectInput: function (id, text) {
            var el = document.getElementById(id);
            if (!el)
                return;
            if (!el._visaLocEditGuard) {
                el._visaLocEditGuard = true;
                el.addEventListener("mousedown", function (ev) {
                    if (ev.detail > 1)
                        ev.preventDefault();
                });
            }
            el.focus();
            if (typeof text === "string") {
                var restore = function () {
                    if (el.value !== text)
                        el.value = text;
                    var end = el.value.length;
                    try { el.setSelectionRange(0, end); } catch (e) { }
                };
                restore();
                setTimeout(restore, 0);
                return;
            }
            if (typeof el.select === "function")
                el.select();
        },
        readInputValue: function (id) {
            var el = document.getElementById(id);
            if (!el)
                return null;
            if ("value" in el && typeof el.value === "string")
                return el.value;
            var input = el.querySelector("input, textarea");
            return input ? (input.value || "") : null;
        },
        // Masked dates do not bubble input. Read the box after the mask updates.
        watchDateInput: function (host, dotNet) {
            if (!host || host._visaDateWatch)
                return;
            var timer = 0;
            var notify = function () {
                if (timer)
                    window.clearTimeout(timer);
                timer = window.setTimeout(function () {
                    timer = 0;
                    if (!host.isConnected)
                        return;
                    var input = host.querySelector("input");
                    var text = input ? (input.value || "") : "";
                    dotNet.invokeMethodAsync("NotifyMaskText", text);
                }, 0);
            };
            host.addEventListener("input", notify, true);
            host.addEventListener("keyup", notify, true);
            host.addEventListener("change", notify, true);
            host._visaDateWatch = notify;
        },
        releaseDateInput: function (host) {
            if (!host || !host._visaDateWatch)
                return;
            host.removeEventListener("input", host._visaDateWatch, true);
            host.removeEventListener("keyup", host._visaDateWatch, true);
            host.removeEventListener("change", host._visaDateWatch, true);
            delete host._visaDateWatch;
        },
        scrollJustLinkedPerson: function () {
            var row = document.querySelector(".officer-case-workspace .os-person-row.is-just-linked");
            if (!row)
                return;
            var scroller = row.closest(".cw-people-links-scroll");
            if (scroller)
                scroller.scrollTop = 0;
            if (row.scrollIntoView)
                row.scrollIntoView({ block: "nearest" });
        }
    };
})();