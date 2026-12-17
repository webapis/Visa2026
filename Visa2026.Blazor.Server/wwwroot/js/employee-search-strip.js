window.visaEmployeeSearch = window.visaEmployeeSearch || {};
window.visaEmployeeSearch.focusField = function (key) {
    if (!key) {
        return;
    }

    var el = document.getElementById("esearch-field-" + key);
    if (!el) {
        return;
    }

    el.scrollIntoView({ block: "nearest", inline: "nearest" });
};
