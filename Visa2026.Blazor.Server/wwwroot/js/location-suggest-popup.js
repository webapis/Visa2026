window.visaLocPopup = (function () {
  var watches = new Map();

  function containingOrigin(el) {
    var node = el.parentElement;
    while (node && node !== document.documentElement) {
      var style = getComputedStyle(node);
      var transformed = style.transform !== "none"
        || style.perspective !== "none"
        || (style.filter && style.filter !== "none");
      if (transformed) {
        var bounds = node.getBoundingClientRect();
        return { top: bounds.top, left: bounds.left };
      }
      node = node.parentElement;
    }
    return { top: 0, left: 0 };
  }

  function place(listId, inputId) {
    var list = document.getElementById(listId);
    var input = document.getElementById(inputId);
    if (!list || !input) return;
    var box = input.closest(".cw-loc-ms__box")
      || input.closest(".pi-ac__box")
      || input;
    var rect = box.getBoundingClientRect();
    var origin = containingOrigin(list);
    var gap = 4;
    var max = 252;
    var spaceBelow = window.innerHeight - rect.bottom - gap;
    var spaceAbove = rect.top - gap;
    var openUp = spaceBelow < 160 && spaceAbove > spaceBelow;
    var available = Math.max(120, Math.min(max, (openUp ? spaceAbove : spaceBelow) - 8));
    list.style.position = "fixed";
    list.style.zIndex = "100000";
    list.style.left = (rect.left - origin.left) + "px";
    list.style.width = Math.max(rect.width, 220) + "px";
    list.style.right = "auto";
    list.style.margin = "0";
    list.style.maxHeight = available + "px";
    if (openUp) {
      var height = Math.min(list.scrollHeight || available, available);
      list.style.top = (rect.top - origin.top - height - gap) + "px";
    } else {
      list.style.top = (rect.bottom - origin.top + gap) + "px";
    }
    if (!watches.has(listId)) {
      var onMove = function () { place(listId, inputId); };
      watches.set(listId, onMove);
      window.addEventListener("scroll", onMove, true);
      window.addEventListener("resize", onMove);
    }
  }

  function clear(listId) {
    var onMove = watches.get(listId);
    if (!onMove) return;
    window.removeEventListener("scroll", onMove, true);
    window.removeEventListener("resize", onMove);
    watches.delete(listId);
  }

  return { place: place, clear: clear };
})();

window.visaAddr1Ui = window.visaAddr1Ui || {};
window.visaAddr1Ui.hideLoading = function () {
  try {
    if (window.xaf && window.xaf.loadingIndicator && typeof window.xaf.loadingIndicator.hide === "function") {
      window.xaf.loadingIndicator.hide();
    }
  } catch (e) { /* host indicator missing during a partial render */ }
  var overlay = document.getElementById("xaf-loading");
  if (overlay) overlay.classList.remove("show");
};