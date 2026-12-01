window.visaIntakeLeave = {
    set: function (warn) {
        window.onbeforeunload = warn
            ? function (event) {
                event.preventDefault();
                event.returnValue = "";
                return "";
            }
            : null;
    }
};
