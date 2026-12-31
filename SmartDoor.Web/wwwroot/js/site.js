window.smartDoorNewRequestId = function () {
    if (window.crypto && crypto.randomUUID) {
        return "sim-" + crypto.randomUUID();
    }
    return "sim-" + Date.now() + "-" + Math.floor(Math.random() * 1000000);
};

window.togglePasswordVisibility = function (inputId, btn) {
    var input = document.getElementById(inputId);
    if (!input) return;
    if (input.type === "password") {
        input.type = "text";
        if (btn) btn.textContent = "Ẩn";
    } else {
        input.type = "password";
        if (btn) btn.textContent = "Hiện";
    }
};

window.toggleSmartDoorTheme = function () {
    var html = document.documentElement;
    var next = html.getAttribute("data-theme") === "dark" ? "light" : "dark";
    html.setAttribute("data-theme", next);
    try { localStorage.setItem("sd-theme", next); } catch (e) { }
};

window.toggleSmartDoorSidebar = function () {
    var sb = document.querySelector(".sd-sidebar");
    if (sb) sb.classList.toggle("collapsed");
};

(function () {
    try {
        var saved = localStorage.getItem("sd-theme");
        if (saved === "dark" || saved === "light") {
            document.documentElement.setAttribute("data-theme", saved);
        }
    } catch (e) { }

    function tickClock() {
        var el = document.getElementById("sdLiveClock");
        if (!el) return;
        var now = new Date();
        el.textContent = now.toLocaleTimeString("vi-VN", { hour12: false });
    }
    tickClock();
    setInterval(tickClock, 1000);
})();
