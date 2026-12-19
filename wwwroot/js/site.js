// Site-wide behaviour for every page.

$(function () {
    // Loading state for forms: after a form is sent, its submit button shows a spinner and is
    // disabled, so a double click cannot send the same form twice.
    // (A form can opt out with data-no-loading.)
    $(document).on("submit", "form[method=post]", function (event) {
        var $form = $(this);

        // Do nothing if the form was stopped (a confirm() said no) or the checks found a problem
        if (event.isDefaultPrevented()) return;
        if ($form.data("no-loading") !== undefined) return;
        if ($.fn.valid && $form.data("validator") && !$form.valid()) return;

        var $button = $form.find("button[type=submit]").first();
        if ($button.length === 0 || $button.prop("disabled")) return;

        // Wait one moment: disabling a button inside the submit event could stop the form being sent
        setTimeout(function () {
            $button.data("original-html", $button.html());
            $button.prop("disabled", true)
                   .html('<span class="spinner-border spinner-border-sm" aria-hidden="true"></span> Please wait');
        }, 0);
    });

    // If the visitor comes back with the Back button, give the buttons their normal look again
    $(window).on("pageshow", function (event) {
        if (!event.originalEvent.persisted) return;

        $("button[type=submit]").each(function () {
            var original = $(this).data("original-html");
            if (original) {
                $(this).prop("disabled", false).html(original);
            }
        });
    });

    // ----- Header shadow -----
    // Once the page is scrolled, the sticky header gets a soft shadow
    var $header = $("#siteHeader");
    function updateHeader() {
        $header.toggleClass("is-scrolled", window.scrollY > 8);
    }
    $(window).on("scroll", updateHeader);
    updateHeader();

    // ----- Quantity stepper (- and + buttons next to a number box) -----
    // Keeps the number between the box's min and max, then fires "change"
    // (on the cart page cart.js listens for "change" and saves the new quantity).
    $(document).on("click", ".qty-stepper__btn", function () {
        var $input = $(this).closest(".qty-stepper").find("input");
        var min = parseInt($input.attr("min"), 10) || 1;
        var max = parseInt($input.attr("max"), 10) || 99;
        var current = parseInt($input.val(), 10) || min;
        var next = Math.min(max, Math.max(min, current + parseInt($(this).data("step"), 10)));

        if (next !== current) {
            $input.val(next).trigger("change");
        }
    });

    // ----- Scroll reveal -----
    // Items with class "reveal" fade up when they scroll into view (see "Motion" in style.css)
    revealIn(document);
});

// Watches the "reveal" items inside root and shows each one when it scrolls into view.
// catalog.js calls this again after it puts new cards into the grid.
var revealObserver = null;
function revealIn(root) {
    var items = $(root).find(".reveal").not(".is-visible");

    // Old browser: just show everything
    if (!("IntersectionObserver" in window)) {
        items.addClass("is-visible");
        return;
    }

    if (revealObserver === null) {
        revealObserver = new IntersectionObserver(function (entries) {
            entries.forEach(function (entry) {
                if (entry.isIntersecting) {
                    entry.target.classList.add("is-visible");
                    revealObserver.unobserve(entry.target);   // animate only once
                }
            });
        }, { rootMargin: "0px 0px -40px 0px" });
    }

    items.each(function () {
        revealObserver.observe(this);
    });
}
