// Cart buttons: Add to cart, change quantity, remove. All of them use AJAX (no page reload).
// Needs jQuery, toast.js and the hidden #antiForgeryForm from the layout.

// Every POST must carry the anti-forgery token
function antiForgeryToken() {
    return $('#antiForgeryForm input[name="__RequestVerificationToken"]').val();
}

// true when the visitor asked their system for less motion
function prefersLessMotion() {
    return window.matchMedia("(prefers-reduced-motion: reduce)").matches;
}

// Updates the number next to the cart icon in the header, with a small "bump" when it changes
function updateCartCount(count) {
    var $count = $("#cartCount");
    var changed = $count.text() !== String(count);
    $count.text(count).toggleClass("d-none", count === 0);

    if (changed && count > 0 && !prefersLessMotion() && $count[0].animate) {
        $count[0].animate(
            [{ transform: "scale(1)" }, { transform: "scale(1.35)" }, { transform: "scale(1)" }],
            { duration: 350, easing: "cubic-bezier(0.23, 1, 0.32, 1)" });
    }
}

// A small dot flies from the clicked button to the cart icon (Web Animations API)
function flyToCart($button, onArrive) {
    var cart = document.getElementById("cartLink");
    if (!cart || prefersLessMotion() || !document.body.animate) {
        onArrive();
        return;
    }

    var from = $button[0].getBoundingClientRect();
    var to = cart.getBoundingClientRect();
    var dx = (to.left + to.width / 2) - (from.left + from.width / 2);
    var dy = (to.top + to.height / 2) - (from.top + from.height / 2);

    var $dot = $('<span class="fly-dot" aria-hidden="true"></span>')
        .css({ left: from.left + from.width / 2, top: from.top + from.height / 2 })
        .appendTo("body");

    // Moves along a curve: up first, then down into the cart
    var flight = $dot[0].animate([
        { transform: "translate(0, 0) scale(1)", opacity: 1 },
        { transform: "translate(" + dx * 0.5 + "px, " + (dy * 0.5 - 80) + "px) scale(1.1)", opacity: 1, offset: 0.5 },
        { transform: "translate(" + dx + "px, " + dy + "px) scale(0.5)", opacity: 0.6 }
    ], { duration: 650, easing: "cubic-bezier(0.77, 0, 0.175, 1)" });

    flight.onfinish = function () {
        $dot.remove();
        onArrive();
    };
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
            // After "Add to cart" the count changes when the flying dot reaches the cart
            if ($button && $button.hasClass("js-add-to-cart") && result.success) {
                flyToCart($button, function () { updateCartCount(result.count); });
            } else {
                updateCartCount(result.count);
            }
            if (onDone) onDone(result);
        })
        .fail(function () {
            showToast("Something went wrong. Please try again.", "danger");
        })
        .always(function () {
            if ($button) $button.prop("disabled", false).html(originalHtml);
        });
}

// The button turns green and says "Added" for a moment
function showAdded($btn) {
    // Wait one moment, until postCart has put the normal text back
    setTimeout(function () {
        var normalHtml = $btn.html();
        $btn.addClass("is-added").prop("disabled", true)
            .html('<i class="bi bi-check2" aria-hidden="true"></i> Added');
        setTimeout(function () {
            $btn.removeClass("is-added").prop("disabled", false).html(normalHtml);
        }, 1400);
    }, 0);
}

// Opens the cart page after a medicine was added.
// It waits until the animations are over: dot flies (650 ms) + number bumps (350 ms).
var openCartTimer = null;
function openCartSoon() {
    clearTimeout(openCartTimer);
    openCartTimer = setTimeout(function () {
        window.location.href = $("#cartLink").attr("href");
    }, prefersLessMotion() ? 0 : 1100);
}

$(function () {
    // "Add to cart" on cards and on the details page
    $(document).on("click", ".js-add-to-cart", function () {
        var $btn = $(this);

        // A second medicine clicked quickly: wait for that one too before opening the cart
        clearTimeout(openCartTimer);

        // The details page has a quantity box. Cards always add 1.
        var quantity = 1;
        if ($btn.data("qty-input")) {
            quantity = parseInt($($btn.data("qty-input")).val(), 10);
        }

        postCart("/Cart/Add", { medicineId: $btn.data("id"), quantity: quantity }, $btn, function (result) {
            showToast(result.message, result.success ? "success" : "danger");
            if (result.success) {
                showAdded($btn);
                openCartSoon();
            }
        });
    });

    // ----- Cart page -----

    var $body = $("#cartBody");

    // Replace the cart lines and total with fresh ones from the server
    function reloadCart() {
        $.get($body.data("items-url")).done(function (html) {
            $body.removeClass("is-first-load");   // the slide-in is only for the first view
            $body.html(html);

            // The total gives a small "tick" so the customer sees it changed
            var total = document.getElementById("cartTotal");
            if (total && total.animate && !prefersLessMotion()) {
                total.animate(
                    [{ transform: "scale(1)" }, { transform: "scale(1.04)" }, { transform: "scale(1)" }],
                    { duration: 300, easing: "cubic-bezier(0.23, 1, 0.32, 1)" });
            }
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

    // Remove a line: it slides away first, then the cart reloads
    $body.on("click", ".js-remove", function () {
        var $btn = $(this);
        var $line = $btn.closest(".cart-line");

        postCart("/Cart/Remove", { medicineId: $btn.data("id") }, null, function () {
            $line.addClass("is-leaving");
            setTimeout(reloadCart, prefersLessMotion() ? 0 : 250);
        });
    });
});
