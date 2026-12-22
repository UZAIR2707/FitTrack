(function ($) {
    "use strict";
    var $root = $("#live-progress");
    if (!$root.length) return;
    var $content = $("#workout-progress-content");
    var $status = $("#live-progress-status");
    var refreshRequest = null;
    var retryTimer = null;
    var connection = new signalR.HubConnectionBuilder()
        .withUrl($root.attr("data-hub-url"))
        .withAutomaticReconnect()
        .build();

    function status(text, live) {
        $status.text(text).toggleClass("text-bg-success", live).toggleClass("text-bg-secondary", !live);
    }

    function refresh(exerciseId) {
        if (refreshRequest) refreshRequest.abort();
        refreshRequest = $.ajax({ url: $root.attr("data-refresh-url"), method: "GET", cache: false,
            data: { exerciseId: exerciseId || $("#progress-exercise").val() } })
            .done(function (html) {
                $content.html(html);
                window.renderWorkoutProgress();
            }).fail(function (xhr, reason) {
                if (reason !== "abort") status("Progress refresh failed. Try reloading.", false);
            });
    }

    $content.on("change", "#progress-exercise", function () { refresh($(this).val()); });
    $content.on("submit", "form", function (event) {
        event.preventDefault();
        refresh($(this).find("#progress-exercise").val());
    });
    connection.on("ProgressChanged", function () { refresh(); });
    connection.onreconnecting(function () { status("Reconnecting live updates…", false); });
    connection.onreconnected(function () { status("Live updates connected", true); refresh(); });

    function start() {
        connection.start().then(function () {
            status("Live updates connected", true);
            refresh();
        }).catch(function () {
            status("Live updates disconnected. Retrying…", false);
            clearTimeout(retryTimer);
            retryTimer = setTimeout(start, 5000);
        });
    }
    connection.onclose(function () {
        status("Live updates disconnected. Retrying…", false);
        clearTimeout(retryTimer);
        retryTimer = setTimeout(start, 5000);
    });
    start();
})(jQuery);
