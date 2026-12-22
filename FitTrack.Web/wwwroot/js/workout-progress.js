(function ($) {
    "use strict";
    window.renderWorkoutProgress = function () {
    var chart = document.getElementById("progress-chart");
    if (!chart) return;
    var points = JSON.parse(chart.getAttribute("data-points"));
    if (!points.length) return;
    var ns = "http://www.w3.org/2000/svg";
    var svg = document.createElementNS(ns, "svg");
    svg.setAttribute("viewBox", "0 0 640 260");
    svg.setAttribute("role", "img");
    svg.setAttribute("aria-label", "Highest weight per workout over time. Values are also listed in the table below.");
    svg.style.width = "100%";
    function element(tag, attributes, text) {
        var node = document.createElementNS(ns, tag);
        Object.keys(attributes).forEach(function (key) { node.setAttribute(key, attributes[key]); });
        if (text != null) node.textContent = text;
        svg.appendChild(node);
        return node;
    }
    var max = points.reduce(function (value, p) { return Math.max(value, Number(p.weight)); }, 1);
    var top = max * 1.15, left = 58, right = 595, bottom = 212, height = 184;
    for (var i = 0; i <= 4; i++) {
        var y = bottom - height * i / 4;
        element("line", { x1: left, x2: right, y1: y, y2: y, stroke: "#41464c", "stroke-width": 1 });
        element("text", { x: left - 8, y: y + 4, fill: "#c5cbd1", "text-anchor": "end", "font-size": 12 }, (top * i / 4).toFixed(1) + " kg");
    }
    var dates = points.map(function (p) { return Date.parse(p.date + "T00:00:00Z"); });
    var start = dates[0], end = dates[dates.length - 1];
    var coords = points.map(function (p, index) {
        return [start === end ? (left + right) / 2 : left + (right - left) * (dates[index] - start) / (end - start),
            bottom - height * Number(p.weight) / top];
    });
    element("polyline", { points: coords.map(function (p) { return p.join(","); }).join(" "), fill: "none", stroke: "#38d989", "stroke-width": 3, "stroke-linejoin": "round" });
    coords.forEach(function (p, index) {
        var circle = element("circle", { cx: p[0], cy: p[1], r: 4, fill: "#38d989" });
        var title = document.createElementNS(ns, "title");
        title.textContent = points[index].date + " · " + points[index].weight + " kg";
        circle.appendChild(title);
    });
    var labelIndexes = Array.from(new Set([0, Math.floor((points.length - 1) / 2), points.length - 1]));
    labelIndexes.forEach(function (index) {
        element("text", { x: coords[index][0], y: 238, fill: "#c5cbd1", "font-size": 12, "text-anchor": "middle" }, points[index].date);
    });
    chart.appendChild(svg);
    };
    window.renderWorkoutProgress();
})(jQuery);
