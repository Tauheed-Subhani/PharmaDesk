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

    // ----- Changing words (home page title) -----
    // Every few seconds the next phrase slides in and the old one slides out.
    // Screen readers only hear the phrase that is showing (the others are aria-hidden).
    $(".rotator").each(function () {
        var $words = $(this).find(".rotator__word");
        var delay = parseInt($(this).data("rotate"), 10) || 3000;
        var current = 0;

        if ($words.length < 2 || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;

        setInterval(function () {
            var $old = $words.eq(current);
            current = (current + 1) % $words.length;
            var $next = $words.eq(current);

            $old.removeClass("is-active").addClass("is-leaving").attr("aria-hidden", "true");
            $next.removeClass("is-leaving").addClass("is-active").removeAttr("aria-hidden");

            // Once the old phrase has slid out, put it back below, ready for its next turn.
            // The jump back happens with no animation ("is-resetting"), so it never slides
            // down across the new phrase.
            setTimeout(function () {
                $old.addClass("is-resetting").removeClass("is-leaving");
                $old[0].offsetHeight; // makes the browser apply the jump now, before animations come back
                $old.removeClass("is-resetting");
            }, 700);
        }, delay);
    });

    // ----- Hero: the picture and icons follow the mouse a little, and the picture scrolls slower -----
    // We change the CSS "translate" property, so the zoom animation (which uses "transform") keeps running.
    var hero = document.getElementById("hero");
    if (hero && !window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        var heroImg = hero.querySelector(".hero__img");
        var floaters = hero.querySelectorAll(".floater");
        var mouseX = 0, mouseY = 0, scrollY = 0;

        function moveHero() {
            // Picture: up to 12px with the mouse (opposite way), plus a slow scroll effect
            heroImg.style.translate = (mouseX * -12) + "px " + (mouseY * -12 + scrollY * 0.25) + "px";
            // Icons: each moves by its own data-depth
            floaters.forEach(function (icon) {
                var depth = parseInt(icon.dataset.depth, 10) || 10;
                icon.style.translate = (mouseX * depth) + "px " + (mouseY * depth) + "px";
            });
        }

        // Only on a computer with a mouse
        if (window.matchMedia("(hover: hover) and (pointer: fine)").matches) {
            hero.addEventListener("mousemove", function (e) {
                var box = hero.getBoundingClientRect();
                mouseX = (e.clientX - box.left) / box.width - 0.5;  // -0.5 (left) to 0.5 (right)
                mouseY = (e.clientY - box.top) / box.height - 0.5;  // -0.5 (top) to 0.5 (bottom)
                moveHero();
            });
            hero.addEventListener("mouseleave", function () {
                mouseX = 0; mouseY = 0;
                moveHero();
            });
        }

        window.addEventListener("scroll", function () {
            // Stop working once the hero is off the screen
            if (window.scrollY > hero.offsetHeight) return;
            scrollY = window.scrollY;
            moveHero();
        }, { passive: true });
    }

    // ----- My orders: filter chips (All / In progress / Delivered / Rejected) -----
    // Each order row has data-group; we just hide the rows of the other groups.
    $(document).on("click", ".order-filters .chip", function () {
        var filter = $(this).data("filter");

        $(".order-filters .chip").removeClass("chip--active").attr("aria-pressed", "false");
        $(this).addClass("chip--active").attr("aria-pressed", "true");

        var $rows = $(".order-row");
        var $shown = filter === "all" ? $rows : $rows.filter("[data-group=" + filter + "]");
        $rows.addClass("d-none");
        $shown.removeClass("d-none");

        // Play the slide-in again for the rows that are now showing
        $shown.removeClass("is-visible");
        $shown.each(function (index) { this.style.setProperty("--i", index % 6); });
        if (window.revealIn) window.revealIn($(".order-list"));

        $("#ordersNone").toggleClass("d-none", $shown.length > 0);
    });

    // ----- Numbers that count up from 0 when the page opens (dashboards) -----
    // <span data-count-to="12">12</span> shows 0, 1, 2 ... 12 over about 0.8 seconds.
    if (!window.matchMedia("(prefers-reduced-motion: reduce)").matches) {
        $("[data-count-to]").each(function () {
            var el = this;
            var target = parseInt($(el).data("count-to"), 10) || 0;
            if (target === 0) return;

            var start = null;
            function step(time) {
                if (start === null) start = time;
                var progress = Math.min((time - start) / 800, 1);
                var eased = 1 - Math.pow(1 - progress, 3);   // fast at first, slow at the end
                el.textContent = Math.round(target * eased);
                if (progress < 1) requestAnimationFrame(step);
            }
            el.textContent = "0";
            requestAnimationFrame(step);
        });
    }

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
