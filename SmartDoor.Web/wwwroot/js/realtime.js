// Kết nối SignalR realtime tới /hubs/smartdoor với chống cộng trùng sự kiện
(function () {
    const seenLogIds = new Set();
    const seenAlertIds = new Set();

    const api = {
        connected: false,
        connection: null,
        onAccessLogged: null,
        onAlertCreated: null,
        onDeviceUpdated: null,
        onReconnected: null
    };

    window.smartDoorRealtime = api;

    if (document.getElementById("statTotal")) {
        api.onAccessLogged = function (payload) {
            const isAllowed = payload.decision === "Allowed";
            const total = document.getElementById("statTotal");
            const result = document.getElementById(isAllowed ? "statAllowed" : "statDenied");
            if (total) total.textContent = String((Number(total.textContent) || 0) + 1);
            if (result) result.textContent = String((Number(result.textContent) || 0) + 1);
            const lcd = document.getElementById("lcdLine2");
            if (lcd) lcd.textContent = isAllowed ? "HOP LE: CHO PHEP" : "TU CHOI TRUY CAP";
            const ledGreen = document.getElementById("dashboardLedGreen");
            const ledRed = document.getElementById("dashboardLedRed");
            if (ledGreen) ledGreen.style.background = isAllowed ? "#22c55e" : "#cbd5e1";
            if (ledRed) ledRed.style.background = isAllowed ? "#cbd5e1" : "#ef4444";
            const buzzer = document.getElementById("dashboardBuzzerStatus");
            if (buzzer) buzzer.textContent = isAllowed ? "Ch?" : "C?nh b?o";
            const servo = document.getElementById("dashboardServoStatus");
            if (servo) servo.textContent = isAllowed ? payload.decisionText : "\u0110ang kh\u00f3a";
            const tbody = document.getElementById("recentAccessLogs");
            if (tbody) {
                const empty = tbody.querySelector("td[colspan]");
                if (empty) empty.closest("tr").remove();
                const row = document.createElement("tr");
                [payload.accessTimeVn, payload.userName, payload.cardUid === "PIN" ? "PIN" : "RFID", payload.cardUid].forEach(function (value) {
                    const cell = document.createElement("td");
                    cell.textContent = value || "-";
                    row.appendChild(cell);
                });
                const resultCell = document.createElement("td");
                const badge = document.createElement("span");
                badge.className = "badge " + (isAllowed ? "bg-success" : "bg-danger");
                badge.textContent = payload.decisionText || (isAllowed ? "Allowed" : "Denied");
                resultCell.appendChild(badge);
                row.appendChild(resultCell);
                const reason = document.createElement("td");
                reason.className = "small";
                reason.textContent = payload.reason || "";
                row.appendChild(reason);
                tbody.prepend(row);
                while (tbody.rows.length > 10) tbody.deleteRow(-1);
            }
            const chart = window.smartDoorChartData;
            if (chart) {
                const today = new Intl.DateTimeFormat("vi-VN", { timeZone: "Asia/Ho_Chi_Minh", day: "2-digit", month: "2-digit" }).format(new Date());
                const index = chart.labels.indexOf(today);
                if (index >= 0) { (isAllowed ? chart.allowed : chart.denied)[index]++; window.renderAccessChart("accessChart", chart.labels, chart.allowed, chart.denied); }
            }
        };
        api.onAlertCreated = function () {
            const alerts = document.getElementById("statAlerts");
            if (alerts) alerts.textContent = String((Number(alerts.textContent) || 0) + 1);
        };
        api.onDeviceUpdated = function (device) {
            const status = document.getElementById("dashboardDeviceStatus");
            if (status && device.statusText) { status.textContent = "ESP32: " + device.statusText; status.className = "badge " + (device.status === "Online" ? "bg-success" : device.status === "Offline" ? "bg-danger" : "bg-secondary"); }
            const temperature = document.getElementById("dashboardTemperature");
            if (temperature && device.lastTemperature != null) temperature.textContent = Number(device.lastTemperature).toFixed(1);
            const humidity = document.getElementById("dashboardHumidity");
            if (humidity && device.lastHumidity != null) humidity.textContent = Number(device.lastHumidity).toFixed(1);
            const distance = document.getElementById("dashboardDistance");
            if (distance && device.lastDistanceCm != null) distance.textContent = Number(device.lastDistanceCm).toFixed(0);
            const door = document.getElementById("dashboardDoorStatus");
            if (door && device.doorSensorText) door.textContent = device.doorSensorText;
            const doorPanel = document.getElementById("dashboardDoorPanel");
            if (doorPanel && device.doorSensorStatus) {
                const isOpen = device.doorSensorStatus === "Open";
                doorPanel.style.background = isOpen ? "#22c55e" : "#1e3a8a";
                doorPanel.style.transform = isOpen ? "rotateY(-42deg)" : "rotateY(0deg)";
            }
        };
    }

    if (typeof window.signalR === "undefined" || !window.signalR.HubConnectionBuilder) {
        return;
    }

    const connection = new window.signalR.HubConnectionBuilder()
        .withUrl("/hubs/smartdoor")
        .withAutomaticReconnect([0, 2000, 5000, 10000])
        .build();

    api.connection = connection;

    connection.on("AccessLogged", function (payload) {
        if (payload && payload.logId != null) {
            if (seenLogIds.has(payload.logId)) return;
            seenLogIds.add(payload.logId);
        }
        if (typeof api.onAccessLogged === "function") {
            api.onAccessLogged(payload);
        }
    });

    connection.on("AlertCreated", function (payload) {
        if (payload && payload.alertId != null) {
            if (seenAlertIds.has(payload.alertId)) return;
            seenAlertIds.add(payload.alertId);
        }
        if (typeof api.onAlertCreated === "function") {
            api.onAlertCreated(payload);
        }
    });

    connection.on("DeviceUpdated", function (payload) {
        if (typeof api.onDeviceUpdated === "function") {
            api.onDeviceUpdated(payload);
        }
    });

    connection.onreconnecting(function () {
        api.connected = false;
    });

    connection.onreconnected(function () {
        api.connected = true;
        if (typeof api.onReconnected === "function") {
            api.onReconnected();
        }
    });

    connection.onclose(function () {
        api.connected = false;
    });

    connection.start()
        .then(function () {
            api.connected = true;
        })
        .catch(function () {
            api.connected = false;
        });
})();
