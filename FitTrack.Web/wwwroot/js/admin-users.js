(function ($) {
    "use strict";
    $("#admin-user-search").on("input", function () {
        var query = $(this).val().trim().toLowerCase();
        var visible = 0;
        $("#admin-user-table .admin-user-row").each(function () {
            var match = $(this).text().toLowerCase().indexOf(query) !== -1;
            $(this).toggleClass("d-none", !match);
            if (match) visible++;
        });
        $("#admin-users-empty").toggleClass("d-none", visible > 0);
    });
})(jQuery);
