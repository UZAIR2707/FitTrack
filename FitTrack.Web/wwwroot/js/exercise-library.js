(function ($) {
    "use strict";

    $(function () {
        var $message = $("#exercise-library-message");

        function showMessage(text, kind) {
            $message.removeClass("d-none alert-success alert-danger alert-warning")
                .addClass("alert alert-" + kind)
                .attr("role", kind === "danger" ? "alert" : "status")
                .text(text);
        }

        function updateCount(selector, count, label) {
            $(selector).text(count + " " + label);
        }

        $(document).on("submit", "[data-exercise-delete-form]", function (event) {
            event.preventDefault();

            var $form = $(this);
            if ($form.data("deleting")) return;
            var confirmation = $form.attr("data-confirm-message") || "Delete this exercise?";
            if (!window.confirm(confirmation)) return;

            var $button = $form.find("[data-delete-button]");
            var $label = $form.find("[data-delete-label]");
            var $spinner = $form.find("[data-delete-spinner]");
            var $row = $form.closest("[data-exercise-row]");
            $form.data("deleting", true);
            $button.prop("disabled", true);
            $label.text("Deleting…");
            $spinner.removeClass("d-none");

            $.ajax({
                url: $form.attr("action"),
                method: "POST",
                data: $form.serialize(),
                dataType: "json",
                headers: { Accept: "application/json" }
            }).done(function (response) {
                var $table = $("#exercise-table-section");
                $row.remove();

                var total = $table.find("[data-exercise-row]").length;
                var custom = $table.find('[data-exercise-row][data-exercise-type="custom"]').length;
                var defaults = $table.find('[data-exercise-row][data-exercise-type="default"]').length;

                updateCount("[data-exercise-total]", total, "total");
                updateCount("[data-exercise-custom-count]", custom, "custom");
                updateCount("[data-exercise-default-count]", defaults, "default");

                if (total === 0) {
                    $table.addClass("d-none");
                    $("#exercise-empty-state").removeClass("d-none");
                }

                showMessage(response.message || "Exercise deleted.", "success");
            }).fail(function (xhr) {
                var response = xhr.responseJSON || {};
                var message = response.message;
                if (!message && (xhr.status === 401 || xhr.status === 403)) {
                    message = "Your session may have expired. Sign in again before deleting an exercise.";
                }
                showMessage(message || "The exercise could not be deleted. Please try again.", "danger");
            }).always(function () {
                $form.data("deleting", false);
                $button.prop("disabled", false);
                $label.text("Delete");
                $spinner.addClass("d-none");
            });
        });
    });
})(jQuery);
