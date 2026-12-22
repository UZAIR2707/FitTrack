(function ($) {
    "use strict";
    var $form = $("#workout-log-form");
    if (!$form.length) return;
    var $list = $("#log-exercises");
    var $message = $("#workout-log-message");
    var saving = false;
    var optionsReady = false;
    var current = null;
    var request = null;
    var requestNumber = 0;
    var $area = $("#exercise-editor-area");
    var $date = $form.find('[name="WorkoutDate"]');
    var $unplanned = $form.find('[name="IsUnplanned"]');
    var $other = $form.find('[name="IncludeOtherExercises"]');
    var logId = $form.attr("data-log-id");

    function updateKind($select) {
        var $selected = $select.find("option:selected");
        var kind = $selected.attr("data-kind") || ($selected.is("[data-archived]") ? "recorded" : "");
        var labels = { planned: "Planned muscle group", recorded: "Previously recorded", other: "Additional exercise", pending: "Outside this date’s plan" };
        $select.closest(".log-exercise").find(".exercise-kind").text(labels[kind] || "");
    }

    function populateSelect($select) {
        if (!current) return;
        var $selected = $select.find("option:selected");
        var value = $select.val() || "";
        var archived = $select.find("option[data-archived]").first().text();
        var selectedArchived = $selected.is("[data-archived]");
        var oldLabel = $selected.attr("data-label") || $selected.text();
        $select.empty();
        if (archived) {
            $("<option>", { value: "", text: archived }).attr({ "data-archived": "true", "data-kind": "recorded" }).appendTo($select);
        } else {
            $("<option>", { value: "", text: "Choose an exercise" }).appendTo($select);
        }
        var groups = {};
        var found = false;
        current.exercises.forEach(function (exercise) {
            var kind = exercise.planned ? "planned" : exercise.recorded ? "recorded" : "other";
            var group = kind === "planned" ? "Planned muscle groups" : kind === "recorded" ? "Previously recorded" : "Other · " + exercise.group;
            if (!groups[group]) groups[group] = $("<optgroup>", { label: group }).appendTo($select);
            $("<option>", { value: exercise.id, text: exercise.name + (kind === "planned" ? " · " + exercise.group : "") })
                .attr("data-kind", kind).appendTo(groups[group]);
            if (String(exercise.id) === value) found = true;
        });
        if (value && !found) {
            $("<option>", { value: value, text: "Previously selected · " + oldLabel })
                .attr({ "data-kind": "pending", "data-label": oldLabel }).appendTo($select);
        }
        $select.val(selectedArchived ? "" : value).prop("required", !selectedArchived);
        updateKind($select);
    }

    function loadOptions() {
        var date = $date.val();
        var number = ++requestNumber;
        if (request) request.abort();
        optionsReady = false;
        $("#save-workout-log").prop("disabled", true);
        $("#retry-exercise-options").addClass("d-none");
        $("#selection-mode").text("Loading exercise choices…");
        request = $.ajax({ url: $form.attr("data-options-url"), method: "GET", dataType: "json",
            data: { date: date, id: logId || undefined, all: $unplanned.val() === "true" || $other.val() === "true" } })
            .done(function (result) {
                if (number !== requestNumber) return;
                current = result;
                var unplanned = $unplanned.val() === "true";
                var other = $other.val() === "true";
                $("#plan-title").text(result.isRestDay ? "Rest Day" : result.hasPlan ? "Planned workout" : "No workout planned");
                $("#plan-description").text(result.isRestDay ? "This date is marked for rest and recovery." : result.hasPlan ? "Planned muscle groups and exercises for this date." : "No workout is scheduled for this date.");
                var $groups = $("#plan-groups").empty();
                if (result.hasPlan) result.groups.forEach(function (group) {
                    $("<span>", { class: "badge rounded-pill text-bg-success", text: group }).appendTo($groups);
                });
                $("#plan-names").text(result.hasPlan ? "Planned exercises: " + result.plannedNames.join(", ") : "");
                $("#log-unplanned").toggleClass("d-none", result.hasPlan || unplanned);
                $("#add-other-exercises").toggleClass("d-none", (!result.hasPlan && !logId) || unplanned || other);
                $("#selection-mode").text(unplanned ? "Unplanned workout · Entire Exercise Library" : other ? "Entire Exercise Library available." : logId && !result.hasPlan ? "Previously recorded exercises remain editable." : "Showing planned muscle groups and any previously recorded exercises.");
                var visible = !!logId || result.hasPlan || unplanned;
                $area.toggleClass("d-none", !visible).prop("disabled", !visible);
                $list.find('select[data-field="ExerciseId"]').each(function () { populateSelect($(this)); });
                optionsReady = true;
                $("#save-workout-log").prop("disabled", false);
            }).fail(function (xhr, status) {
                if (number !== requestNumber || status === "abort") return;
                $("#selection-mode").text("Could not load exercises. Check the date and try again.");
                $("#retry-exercise-options").removeClass("d-none");
            });
    }

    $date.on("change", function () {
        $unplanned.val("false");
        $other.val("false");
        loadOptions();
    });
    $("#log-unplanned").on("click", function () { $unplanned.val("true"); $other.val("false"); loadOptions(); });
    $("#add-other-exercises").on("click", function () { $other.val("true"); loadOptions(); });
    $("#retry-exercise-options").on("click", loadOptions);
    $list.on("change", 'select[data-field="ExerciseId"]', function () {
        var $select = $(this);
        $select.prop("required", !$select.find("option:selected").is("[data-archived]"));
        updateKind($select);
    });

    function showMessage(kind, text) {
        $message.removeClass("d-none alert-success alert-danger alert-info")
            .addClass("alert alert-" + kind).empty().text(text);
    }

    function reindex() {
        var $exercises = $list.children(".log-exercise");
        $exercises.each(function (i) {
            var $exercise = $(this);
            var prefix = "Exercises[" + i + "]";
            $exercise.find(".log-exercise-title").text("Exercise " + (i + 1));
            $exercise.find('[data-field="ExerciseId"], [data-field="LogExerciseId"]').each(function () {
                $(this).attr("name", prefix + "." + $(this).attr("data-field"));
            });
            $exercise.find(".log-set").each(function (j) {
                var $set = $(this);
                $set.find(".set-label").text("Set " + (j + 1));
                $set.find("[data-field]").each(function () {
                    $(this).attr("name", prefix + ".Sets[" + j + "]." + $(this).attr("data-field"));
                });
            });
            $exercise.find(".remove-set").prop("disabled", $exercise.find(".log-set").length <= 1);
            $exercise.find(".add-set").prop("disabled", $exercise.find(".log-set").length >= 50);
        });
        $exercises.find(".remove-exercise").prop("disabled", $exercises.length <= 1);
        $("#add-log-exercise").prop("disabled", $exercises.length >= 50);
    }

    $("#add-log-exercise").on("click", function () {
        if ($list.children().length >= 50 || $list.find(".log-set").length >= 200) return;
        var node = document.getElementById("log-exercise-template").content.firstElementChild.cloneNode(true);
        $(node).find(".log-set input").val("");
        $list.append(node);
        populateSelect($(node).find("select"));
        reindex();
        $(node).find("select").trigger("focus");
    });
    $list.on("click", ".remove-exercise", function () {
        if ($list.children().length > 1) $(this).closest(".log-exercise").remove();
        reindex();
    }).on("click", ".add-set", function () {
        var $sets = $(this).closest(".log-exercise").find(".log-sets");
        if ($sets.children().length >= 50 || $list.find(".log-set").length >= 200) {
            showMessage("info", "A workout can contain up to 200 sets, with 50 per exercise.");
            return;
        }
        var node = document.getElementById("log-set-template").content.firstElementChild.cloneNode(true);
        $sets.append(node);
        reindex();
        $(node).find("input").first().trigger("focus");
    }).on("click", ".remove-set", function () {
        var $sets = $(this).closest(".log-sets");
        if ($sets.children().length > 1) $(this).closest(".log-set").remove();
        reindex();
    });

    $form.on("submit", function (event) {
        event.preventDefault();
        if (saving || !optionsReady) return;
        if ($list.find('option[data-kind="pending"]:selected').length) {
            showMessage("danger", "An exercise is outside this date’s plan. Choose Add Other Exercises, log an unplanned workout, or change the selection.");
            return;
        }
        reindex();
        saving = true;
        var $button = $("#save-workout-log");
        $button.prop("disabled", true).text("Saving…");
        $message.addClass("d-none");
        $.ajax({ url: $form.attr("action"), method: "POST", data: $form.serialize(), dataType: "json" })
            .done(function (result) {
                if (!result.success) { showMessage("danger", "The workout could not be saved."); return; }
                showMessage("success", "Workout saved. ");
                $("<a>", { href: result.redirectUrl, text: "View workout", class: "alert-link" }).appendTo($message);
                $("<span>").text(" · ").appendTo($message);
                $("<a>", { href: $form.attr("data-history-url"), text: "Workout history", class: "alert-link" }).appendTo($message);
                $form.find(":input").prop("disabled", true);
                $message[0].scrollIntoView({ behavior: "smooth", block: "nearest" });
            }).fail(function (xhr) {
                var errors = xhr.responseJSON && xhr.responseJSON.errors;
                showMessage("danger", errors && errors.length ? errors.join(" ") : "The workout could not be saved. Please try again.");
            }).always(function () {
                if (!$form.find(":input:enabled").length) return;
                saving = false;
                $button.prop("disabled", false).text("Save workout");
            });
    });
    reindex();
    loadOptions();
})(jQuery);
