(function ($) {
    "use strict";

    $(function () {
        var $form = $("#workout-plan-form");
        if (!$form.length) return;

        var exerciseUrl = $form.data("exercises-url");
        var exerciseCache = new Map();
        var pendingRequests = new Map();
        var dayStates = new Map();
        var $message = $("#workout-plan-message");
        var $saveButton = $form.find("[data-save-button]");
        var $saveLabel = $form.find("[data-save-label]");
        var $saveSpinner = $form.find("[data-save-spinner]");
        var isSaving = false;

        function normalizeGroup(group) {
            return String(group || "").trim().toLocaleLowerCase();
        }

        function getDayState(dayIndex) {
            if (!dayStates.has(dayIndex)) {
                var selectedExercises = new Map();
                $form.find(".initial-exercise-selection[data-day-index='" + dayIndex + "'] [data-initial-exercise-id]").each(function () {
                    var $exercise = $(this);
                    var id = String($exercise.data("initial-exercise-id"));
                    selectedExercises.set(id, {
                        muscleGroup: String($exercise.data("muscle-group"))
                    });
                });
                dayStates.set(dayIndex, { selectedExercises: selectedExercises });
            }
            return dayStates.get(dayIndex);
        }

        function getGroupToggles(dayIndex) {
            return $form.find(".muscle-group-toggle[data-day-index='" + dayIndex + "']");
        }

        function selectedGroups(dayIndex) {
            var selected = new Map();
            getGroupToggles(dayIndex).filter(":checked").each(function () {
                selected.set(normalizeGroup(this.value), this.value);
            });
            return selected;
        }

        function getResultCard($results, groupKey) {
            return $results.children(".exercise-group-results").filter(function () {
                return $(this).attr("data-group-key") === groupKey;
            }).first();
        }

        function isGroupSelected(dayIndex, groupKey) {
            return selectedGroups(dayIndex).has(groupKey);
        }

        function setDayMessage(dayIndex, text, state) {
            var $message = $form.find("[data-filter-message='" + dayIndex + "']");
            $message.text(text || "").toggleClass("d-none", !text);
            $message.toggleClass("text-danger", state === "error");
            $message.toggleClass("text-white-50", state !== "error");
        }

        function showLoadingCard(dayIndex, groupName, groupKey) {
            var $results = $form.find("[data-exercise-results='" + dayIndex + "']");
            var $card = $("<div>", { "class": "col-12 exercise-group-results" })
                .attr("data-group-key", groupKey);
            var $panel = $("<div>", { "class": "rounded-3 border border-secondary bg-dark p-3" });
            var $title = $("<h4>", { "class": "h6 mb-3" }).text(groupName);
            var $loading = $("<div>", { "class": "small text-white-50", role: "status" })
                .append($("<span>", { "class": "spinner-border spinner-border-sm me-2", "aria-hidden": "true" }))
                .append(document.createTextNode("Loading exercises…"));

            $panel.append($title, $loading);
            $card.append($panel);
            $results.append($card);
            return $card;
        }

        function showGroupError($card, dayIndex, groupName, groupKey) {
            var $panel = $card.find(".rounded-3").empty();
            $panel.append($("<h4>", { "class": "h6 mb-2" }).text(groupName));
            $panel.append($("<p>", { "class": "small text-danger mb-2" })
                .text("Exercises could not be loaded. Check your connection and try again."));
            $panel.append($("<button>", {
                type: "button",
                "class": "btn btn-outline-light btn-sm",
                "data-retry-group": groupName,
                "data-day-index": dayIndex,
                "data-group-key": groupKey
            }).text("Retry"));
        }

        function renderGroupExercises($card, dayIndex, groupName, groupKey, exercises) {
            var $panel = $card.find(".rounded-3").empty();
            var $title = $("<h4>", { "class": "h6 mb-3" }).text(groupName);
            $panel.append($title);

            if (!exercises.length) {
                $panel.append($("<p>", { "class": "small text-white-50 mb-0" })
                    .text("No exercises are available for this muscle group."));
                return;
            }

            var $list = $("<div>", { "class": "row g-2" });
            var state = getDayState(dayIndex);

            exercises.forEach(function (exercise) {
                var exerciseId = String(exercise.id);
                var inputId = "planned-exercise-" + dayIndex + "-" + exerciseId;
                var group = exercise.muscleGroup || groupName;
                var $column = $("<div>", { "class": "col-sm-6 col-lg-4" });
                var $choice = $("<div>", { "class": "form-check rounded-3 border border-secondary bg-dark p-3 ps-5 h-100" });
                var $input = $("<input>", {
                    type: "checkbox",
                    id: inputId,
                    name: "Days[" + dayIndex + "].ExerciseIds",
                    value: exerciseId,
                    "class": "form-check-input",
                    checked: state.selectedExercises.has(exerciseId)
                }).attr("data-exercise-id", exerciseId)
                    .attr("data-muscle-group", group);
                var $label = $("<label>", {
                    "class": "form-check-label w-100",
                    "for": inputId
                }).append($("<span>", { "class": "d-block fw-semibold" }).text(exercise.exerciseName))
                    .append($("<span>", { "class": "small text-white-50" }).text(group));

                $input.on("change", function () {
                    if (this.checked) {
                        state.selectedExercises.set(exerciseId, { muscleGroup: group });
                    } else {
                        state.selectedExercises.delete(exerciseId);
                    }
                });

                $choice.append($input, $label);
                $column.append($choice);
                $list.append($column);
            });

            $panel.append($list);
        }

        function loadGroup(dayIndex, groupName, retry) {
            var groupKey = normalizeGroup(groupName);
            var requestKey = String(dayIndex) + "|" + groupKey;
            var $results = $form.find("[data-exercise-results='" + dayIndex + "']");

            if (!isGroupSelected(dayIndex, groupKey)) return;

            var $card = getResultCard($results, groupKey);
            if (!$card.length) $card = showLoadingCard(dayIndex, groupName, groupKey);
            else if (retry) {
                var $panel = $card.find(".rounded-3").empty();
                $panel.append($("<h4>", { "class": "h6 mb-3" }).text(groupName));
                $panel.append($("<div>", { "class": "small text-white-50", role: "status" })
                    .append($("<span>", { "class": "spinner-border spinner-border-sm me-2", "aria-hidden": "true" }))
                    .append(document.createTextNode("Loading exercises…")));
            }

            if (exerciseCache.has(groupKey) && !retry) {
                renderGroupExercises($card, dayIndex, groupName, groupKey, exerciseCache.get(groupKey));
                return;
            }
            if (pendingRequests.has(requestKey)) return;

            var request = $.ajax({
                url: exerciseUrl,
                method: "GET",
                data: { muscleGroup: groupName },
                dataType: "json",
                headers: { Accept: "application/json" }
            });
            pendingRequests.set(requestKey, { request: request, dayIndex: dayIndex, groupKey: groupKey });

            request.done(function (response) {
                var exercises = response && Array.isArray(response.exercises) ? response.exercises : [];
                exerciseCache.set(groupKey, exercises);
                if (isGroupSelected(dayIndex, groupKey)) {
                    renderGroupExercises($card, dayIndex, groupName, groupKey, exercises);
                }
            }).fail(function () {
                if (isGroupSelected(dayIndex, groupKey)) {
                    showGroupError($card, dayIndex, groupName, groupKey);
                }
            }).always(function () {
                pendingRequests.delete(requestKey);
                updateDay(dayIndex);
            });
        }

        function updateDay(dayIndex, changedGroup, wasChecked) {
            var $results = $form.find("[data-exercise-results='" + dayIndex + "']");
            var restDay = $form.find(".rest-day-toggle[data-day-index='" + dayIndex + "']").is(":checked");
            var $groups = getGroupToggles(dayIndex);
            var groups = selectedGroups(dayIndex);
            var state = getDayState(dayIndex);

            var summary = restDay
                ? "Rest day"
                : groups.size
                    ? Array.from(groups.values()).join(", ")
                    : "No workout planned";
            $form.find("[data-day-summary='" + dayIndex + "']").text(summary);

            $groups.prop("disabled", restDay);

            if (restDay) {
                state.selectedExercises.clear();
                $results.empty();
                setDayMessage(dayIndex, "Rest day selected. No exercises are assigned.");
                return;
            }

            if (changedGroup && !wasChecked) {
                state.selectedExercises.forEach(function (selection, id) {
                    if (normalizeGroup(selection.muscleGroup) === normalizeGroup(changedGroup)) {
                        state.selectedExercises.delete(id);
                    }
                });
                var $removedCard = getResultCard($results, normalizeGroup(changedGroup));
                $removedCard.remove();
            }

            $results.children(".exercise-group-results").each(function () {
                if (!groups.has(String($(this).attr("data-group-key")))) $(this).remove();
            });

            if (!groups.size) {
                $results.empty();
                setDayMessage(dayIndex, "Select a muscle group to load matching exercises.");
                return;
            }

            setDayMessage(dayIndex, "Exercises are shown for the selected muscle groups.");
            groups.forEach(function (groupName, groupKey) {
                var $card = getResultCard($results, groupKey);
                var requestKey = String(dayIndex) + "|" + groupKey;
                if (!$card.length && !pendingRequests.has(requestKey)) {
                    loadGroup(dayIndex, groupName, false);
                }
            });
        }

        function showSaveMessage(message, kind) {
            $message.removeClass("d-none alert-success alert-danger alert-warning")
                .addClass("alert alert-" + kind)
                .text(message)
                .attr("role", kind === "danger" ? "alert" : "status");
        }

        function pendingSelectedGroupExists() {
            var hasPending = false;
            pendingRequests.forEach(function (pending) {
                if (isGroupSelected(pending.dayIndex, pending.groupKey)) hasPending = true;
            });
            return hasPending;
        }

        $form.find(".rest-day-toggle").each(function () {
            var dayIndex = String($(this).data("day-index"));
            getDayState(dayIndex);
            $(this).on("change", function () {
                if (this.checked) getGroupToggles(dayIndex).prop("checked", false);
                updateDay(dayIndex);
            });
            updateDay(dayIndex);
        });

        $form.on("change", ".muscle-group-toggle", function () {
            updateDay(String($(this).data("day-index")), this.value, this.checked);
        });

        $form.on("click", "[data-retry-group]", function () {
            loadGroup(String($(this).attr("data-day-index")), String($(this).attr("data-retry-group")), true);
        });

        $form.on("submit", function (event) {
            event.preventDefault();
            if (isSaving) return;

            if (pendingSelectedGroupExists()) {
                showSaveMessage("Wait for the selected exercises to finish loading before saving.", "warning");
                return;
            }

            isSaving = true;
            $form.attr("aria-busy", "true");
            $saveButton.prop("disabled", true);
            $saveLabel.text("Saving…");
            $saveSpinner.removeClass("d-none");
            $message.addClass("d-none").empty();

            $.ajax({
                url: $form.attr("action"),
                method: "POST",
                data: $form.serialize(),
                dataType: "json",
                headers: { Accept: "application/json" }
            }).done(function (response) {
                showSaveMessage(response.message || "Your weekly plan has been saved.", "success");
            }).fail(function (xhr) {
                var response = xhr.responseJSON || {};
                var message = response.message;
                if (Array.isArray(response.errors) && response.errors.length) {
                    message = (message ? message + " " : "") + response.errors.join(" ");
                }
                if (!message && (xhr.status === 401 || xhr.status === 403)) {
                    message = "Your session has expired. Sign in again, then save your plan.";
                }
                showSaveMessage(message || "The weekly plan could not be saved. Please try again.", "danger");
            }).always(function () {
                isSaving = false;
                $form.removeAttr("aria-busy");
                $saveButton.prop("disabled", false);
                $saveLabel.text("Save Weekly Plan");
                $saveSpinner.addClass("d-none");
            });
        });
    });
})(jQuery);
