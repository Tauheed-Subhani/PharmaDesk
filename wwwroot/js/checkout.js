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

    // Tell the customer as soon as they pick a wrong file
    $file.on("change", function () {
        var message = $file[0].files[0] ? checkFile() : "";
        $fileError.text(message);
    });

    $form.on("submit", function (event) {
        var message = checkFile();
        if (message) {
            event.preventDefault();
            $fileError.text(message);
            $file.trigger("focus");
            return;
        }

        // Stop a double click from sending the order twice
        $button.prop("disabled", true)
               .html('<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Placing order');
    });
});
