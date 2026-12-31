window.renderAccessChart = function (canvasId, labels, allowed, denied) {
    var canvas = document.getElementById(canvasId);
    if (!canvas) return;
    var ctx = canvas.getContext("2d");
    var rect = canvas.parentElement.getBoundingClientRect();
    var w = Math.max(300, Math.floor(rect.width));
    var h = 220;
    canvas.width = w;
    canvas.height = h;

    ctx.clearRect(0, 0, w, h);
    var padLeft = 36, padRight = 14, padTop = 18, padBottom = 30;
    var plotW = w - padLeft - padRight;
    var plotH = h - padTop - padBottom;

    var maxVal = 1;
    for (var i = 0; i < labels.length; i++) {
        maxVal = Math.max(maxVal, allowed[i] || 0, denied[i] || 0);
    }

    ctx.strokeStyle = "#e2e8f0";
    ctx.lineWidth = 1;
    ctx.fillStyle = "#64748b";
    ctx.font = "11px Segoe UI, sans-serif";
    for (var g = 0; g <= 4; g++) {
        var y = padTop + plotH - (plotH * g / 4);
        ctx.beginPath();
        ctx.moveTo(padLeft, y);
        ctx.lineTo(w - padRight, y);
        ctx.stroke();
        var val = Math.round(maxVal * g / 4);
        ctx.fillText(String(val), 6, y + 4);
    }

    var count = Math.max(1, labels.length);
    var groupW = plotW / count;
    var barW = Math.min(24, Math.max(4, groupW * 0.32));

    for (var j = 0; j < labels.length; j++) {
        var cx = padLeft + j * groupW + groupW / 2;
        var aH = ((allowed[j] || 0) / maxVal) * plotH;
        var dH = ((denied[j] || 0) / maxVal) * plotH;

        ctx.fillStyle = "#10b981";
        ctx.fillRect(cx - barW - 2, padTop + plotH - aH, barW, aH);

        ctx.fillStyle = "#ef4444";
        ctx.fillRect(cx + 2, padTop + plotH - dH, barW, dH);

        if (labels.length <= 12 || j % Math.ceil(labels.length / 10) === 0) {
            ctx.fillStyle = "#475569";
            ctx.textAlign = "center";
            ctx.fillText(labels[j], cx, h - 10);
            ctx.textAlign = "left";
        }
    }
};

