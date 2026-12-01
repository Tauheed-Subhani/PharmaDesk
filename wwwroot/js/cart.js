// Cart buttons: Add to cart, change quantity, remove. All of them use AJAX (no page reload).
// Needs jQuery, toast.js and the hidden #antiForgeryForm from the layout.

// Every POST must carry the anti-forgery token
function antiForgeryToken() {
    return $('#antiForgeryForm input[name="__RequestVerificationToken"]').val();
}

// Updates the number next to the cart icon in the navbar
function updateCartCount(count) {
    $("#cartCount").text(count).toggleClass("d-none", count === 0);
}

// Sends one cart action. $button (optional) shows a loading state while we wait.
function postCart(url, data, $button, onDone) {
    data.__RequestVerificationToken = antiForgeryToken();

    var originalHtml = null;
    if ($button) {
        originalHtml = $button.html();
        $button.prop("disabled", true)
               .html('<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Please wait');
    }

    $.post(url, data)
        .done(function (result) {
            updateCartCount(result.count);
            if (onDone) onDone(result);
        })
        .fail(function () {
            showToast("Something went wrong. Please try again.", "danger");
        })
        .always(function () {
            if ($button) $button.prop("disabled", false).html(originalHtml);
        });
}

$(function () {
    // "Add to cart" on cards and on the details page
    $(document).on("click", ".js-add-to-cart", function () {
        var $btn = $(this);

        // The details page has a quantity box. Cards always add 1.
        var quantity = 1;
        if ($btn.data("qty-input")) {
            quantity = parseInt($($btn.data("qty-input")).val(), 10);
        }

        postCart("/Cart/Add", { medicineId: $btn.data("id"), quantity: quantity }, $btn, function (result) {
            showToast(result.message, result.success ? "success" : "danger");
        });
    });

    // ----- Cart page -----

    var $body = $("#cartBody");

    // Replace the cart lines and total with fresh ones from the server
    function reloadCart() {
        $.get($body.data("items-url")).done(function (html) {
            $body.html(html);
        });
    }

    // Change quantity
    $body.on("change", ".js-qty", function () {
        var $input = $(this);
        postCart("/Cart/Update", { medicineId: $input.data("id"), quantity: parseInt($input.val(), 10) }, null, function (result) {
            if (!result.success) showToast(result.message, "danger");
            reloadCart(); // also puts the right number back in the box after an error
        });
    });

    // Remove a line
    $body.on("click", ".js-remove", function () {
        var $btn = $(this);
        postCart("/Cart/Remove", { medicineId: $btn.data("id") }, $btn, function () {
            reloadCart();
        });
    });
});
