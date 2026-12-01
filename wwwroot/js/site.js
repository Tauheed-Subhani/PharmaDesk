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
});
