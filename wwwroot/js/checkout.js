// Checkout page helpers. These only make the page friendlier.
// The SERVER checks everything again, so nothing here is a security rule.
$(function () {
    var $form = $("#checkoutForm");
    var $file = $("#prescription");
    var $fileError = $("#prescriptionError");
    var $button = $("#placeOrderButton");

    // Returns a message if the chosen prescription file looks wrong, otherwise ""
    function checkFile() {
        if ($file.length === 0) return "";

        var file = $file[0].files[0];
        if (!file) return "Attach your prescription. One of your medicines needs it.";

        var maxBytes = parseInt($file.data("max-mb"), 10) * 1024 * 1024;
        if (file.size > maxBytes) return "The prescription is too large. The maximum size is 5 MB.";

        var name = file.name.toLowerCase();
        if (!/\.(jpg|jpeg|png|pdf)$/.test(name)) return "The prescription must be a JPG, PNG or PDF file.";

        return "";
    }

    var $drop = $("#prescriptionDrop");
    var $fileName = $("#prescriptionName");
    var emptyText = $fileName.html();

    // Tell the customer as soon as they pick a wrong file, and show the chosen file's name
    $file.on("change", function () {
        var file = $file[0].files[0];
        var message = file ? checkFile() : "";
        $fileError.text(message);

        if (file) {
            // .text() keeps the file name safe (no HTML)
            $fileName.empty()
                .append($('<i class="bi bi-file-earmark-check" aria-hidden="true"></i>'))
                .append(" ")
                .append($("<strong></strong>").text(file.name));
        } else {
            $fileName.html(emptyText);
        }
        $drop.toggleClass("has-file", !!file && !message)
             .toggleClass("has-error", !!message);
    });

    // Highlight the box while a file is dragged over it
    $file.on("dragenter dragover", function () { $drop.addClass("is-dragging"); });
    $file.on("dragleave drop", function () { $drop.removeClass("is-dragging"); });

    $form.on("submit", function (event) {
        var message = checkFile();
        if (message) {
            event.preventDefault();
            $fileError.text(message);
            $drop.addClass("has-error");
            $file.trigger("focus");
            return;
        }

        // Stop a double click from sending the order twice
        $button.prop("disabled", true)
               .html('<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Placing order');
    });
});
