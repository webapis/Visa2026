// Person intake: only .person-intake-wizard__scroll scrolls, so the CRUD ribbon above it stays put.
// The ribbon stays in normal flow. Do not use position:fixed here: a dragged or resized popup has a
// CSS transform, which makes fixed coordinates relative to the popup instead of the window.
window.visaPersonIntakeToolbar = window.visaPersonIntakeToolbar || (function () {
    var observed = new WeakSet();
    var scheduled = 0;
    var resizeObserver = new ResizeObserver(schedule);

    function observe(node) {
        if (!node || observed.has(node))
            return;
        observed.add(node);
        resizeObserver.observe(node);
    }

    function layout(wizard) {
        var scroll = wizard.querySelector(":scope > .person-intake-wizard__scroll");
        var popup = wizard.closest(".dxbl-popup");
        if (!scroll || !popup)
            return;
        var body = wizard.closest(".dxbl-modal-body") || wizard.closest(".dxbl-popup-body") || popup;

        observe(popup);
        observe(body);
        observe(wizard.querySelector(":scope > .record-ribbon-host"));

        // Undo any scroll on the clipped wrappers; it would push the ribbon out of view.
        for (var node = wizard; node; node = node === popup ? null : node.parentElement) {
            if (node.scrollTop)
                node.scrollTop = 0;
        }

        var bottom = Math.min(body.getBoundingClientRect().bottom, popup.getBoundingClientRect().bottom);
        var height = Math.max(120, Math.floor(bottom - scroll.getBoundingClientRect().top - 8)) + "px";
        if (scroll.style.height !== height) {
            scroll.style.flex = "0 0 auto";
            scroll.style.height = height;
        }
    }

    function sync() {
        document.querySelectorAll(".person-intake-wizard").forEach(layout);
    }

    function schedule() {
        if (scheduled)
            return;
        scheduled = window.requestAnimationFrame(function () {
            scheduled = 0;
            sync();
        });
    }

    function start() {
        sync();
        new MutationObserver(schedule).observe(document.body, { childList: true, subtree: true });
        window.addEventListener("resize", schedule);
        window.addEventListener("scroll", function (event) {
            var target = event.target;
            if (target && target.querySelector && target.querySelector(".person-intake-wizard"))
                schedule();
        }, true);
    }

    if (document.readyState === "loading")
        document.addEventListener("DOMContentLoaded", start);
    else
        start();

    return { sync: sync };
})();