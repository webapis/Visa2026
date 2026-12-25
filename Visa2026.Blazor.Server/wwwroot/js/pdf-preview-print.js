// Ctrl+P while a PDF preview is on screen prints that PDF, the same as the viewer's own print icon.
// Without this the browser prints the Visa2026 page whenever focus is outside the PDF frame.
(function () {
    var frameSelector = "iframe.app-item-doc-copies-preview__iframe, iframe.visa-preview-drawer__iframe";

    // The frame must be the topmost element at its centre, so a hidden tab or a preview behind a dialog is skipped.
    function isOnTop(iframe) {
        var rect = iframe.getBoundingClientRect();
        if (rect.width < 1 || rect.height < 1) {
            return false;
        }
        return document.elementFromPoint(rect.left + rect.width / 2, rect.top + rect.height / 2) === iframe;
    }

    function visiblePdfFrame() {
        var iframes = document.querySelectorAll(frameSelector);
        for (var i = 0; i < iframes.length; i++) {
            var src = iframes[i].getAttribute("src") || "";
            if (src.indexOf("blob:") === 0 && isOnTop(iframes[i])) {
                return iframes[i];
            }
        }
        return null;
    }

    function printFrame(iframe) {
        try {
            iframe.contentWindow.focus();
            iframe.contentWindow.print();
        } catch (err) {
            // The browser does not let the page print its PDF viewer: keep the normal page print.
            window.print();
        }
    }

    window.addEventListener("keydown", function (event) {
        // event.code keeps the shortcut working on a Russian keyboard layout.
        var isP = event.code === "KeyP" || (event.key || "").toLowerCase() === "p";
        if (!isP || !(event.ctrlKey || event.metaKey) || event.shiftKey || event.altKey) {
            return;
        }
        var iframe = visiblePdfFrame();
        if (!iframe) {
            return;
        }
        event.preventDefault();
        event.stopPropagation();
        if (!event.repeat) {
            window.setTimeout(function () { printFrame(iframe); }, 0);
        }
    }, true);
})();
