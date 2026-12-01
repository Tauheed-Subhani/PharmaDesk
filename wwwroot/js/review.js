// Pharmacist review page: shows the explanation box when the reason is "Other".
// These checks only make the page friendlier. The SERVER checks everything again.
$(function () {
    var $form = $("#rejectForm");
    var $reason = $("#reasonCategory");
    var $noteBox = $("#reasonNoteBox");
    var $note = $("#reasonNote");

    // Show the text box only for "Other"
    function toggleNote() {
        var isOther = $reason.val() === "Other";
        $noteBox.prop("hidden", !isOther);
    }

    $reason.on("change", toggleNote);
    toggleNote(); // also when the page is shown again after an error

    $form.on("submit", function (event) {
        // Clear old messages we added
        $form.find(".js-error").remove();

        var message = "";
        var $target = null;

        if (!$reason.val()) {
            message = "Choose a reason for rejecting this prescription.";
            $target = $reason;
        } else if ($reason.val() === "Other" && $.trim($note.val()) === "") {
            message = "Please explain the reason.";
            $target = $note;
        }

        if (message) {
            event.preventDefault();
            $("<span class='text-danger d-block js-error'></span>").text(message).insertAfter($target);
            $target.trigger("focus");
        }
    });
});
