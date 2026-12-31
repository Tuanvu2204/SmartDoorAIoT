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
