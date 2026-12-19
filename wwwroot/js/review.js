// Pharmacist review page.
// - "Reject" opens the reject form; the text box appears only for the reason "Other"
// - the zoom and turn buttons change how the prescription picture is shown
// These checks only make the page friendlier. The SERVER checks everything again.
$(function () {
    var $form = $("#rejectForm");
    var $panel = $("#rejectPanel");
    var $showReject = $("#showReject");
    var $noteBox = $("#reasonNoteBox");
    var $note = $("#reasonNote");

    // The reason that is ticked, or "" when none is
    function chosenReason() {
        return $form.find("input[name=reasonCategory]:checked").val() || "";
    }

    // ----- Open and close the reject form -----
    $showReject.on("click", function () {
        var open = !$panel.hasClass("is-open");
        $panel.toggleClass("is-open", open);
        $showReject.attr("aria-expanded", open ? "true" : "false");

        // Move the keyboard to the first reason, so it can be chosen right away
        if (open) {
            setTimeout(function () { $form.find("input[name=reasonCategory]").first().trigger("focus"); }, 250);
        }
    });

    // ----- Show the text box only for "Other" -----
    function toggleNote() {
        $noteBox.prop("hidden", chosenReason() !== "Other");
    }
    $form.on("change", "input[name=reasonCategory]", function () {
        toggleNote();
        $form.find(".js-error").remove();
    });
    toggleNote(); // also when the page is shown again after an error

    $form.on("submit", function (event) {
        // Clear old messages we added
        $form.find(".js-error").remove();

        var message = "";
        var $after = null;

        if (chosenReason() === "") {
            message = "Choose a reason for rejecting this prescription.";
            $after = $("#reasonList");
        } else if (chosenReason() === "Other" && $.trim($note.val()) === "") {
            message = "Please explain the reason.";
            $after = $note;
        }

        if (message) {
            event.preventDefault();
            $("<span class='text-danger d-block js-error'></span>").text(message).insertAfter($after);
            ($after.is("textarea") ? $after : $form.find("input[name=reasonCategory]").first()).trigger("focus");
        }
    });

    // ----- Zoom and turn the prescription picture -----
    var $image = $("#docImage");
    var zoom = 1;      // 1 = fits the box, up to 3 = three times bigger
    var turn = 0;      // 0, 90, 180 or 270 degrees

    function showImage() {
        // Wider than the box means the box can scroll to see every part
        $image.css({ width: (zoom * 100) + "%", rotate: turn + "deg" });
        $("#docViewer").toggleClass("is-zoomed", zoom > 1);
    }

    $("[data-doc]").on("click", function () {
        var action = $(this).data("doc");
        if (action === "in") zoom = Math.min(3, zoom + 0.5);
        if (action === "out") zoom = Math.max(1, zoom - 0.5);
        if (action === "rotate") turn = (turn + 90) % 360;
        showImage();
    });
});
