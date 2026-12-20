// Log in and Create account pages.
// - the eye button shows or hides the password
// - on Create account, each password rule turns green once the password meets it
// These only help the user. The SERVER checks the password rules again (ASP.NET Core Identity).
$(function () {
    // ----- Show / hide password -----
    $(".js-toggle-password").on("click", function () {
        var $button = $(this);
        var $input = $button.closest(".password-field").find("input");
        var show = $input.attr("type") === "password";

        $input.attr("type", show ? "text" : "password");
        $button.attr("aria-pressed", show ? "true" : "false")
               .attr("aria-label", show ? "Hide password" : "Show password");
        $button.find("i").toggleClass("bi-eye", !show).toggleClass("bi-eye-slash", show);
        $input.trigger("focus");
    });

    // ----- Password rules (Create account only) -----
    var $rules = $("#pwRules");
    if ($rules.length === 0) return;

    var $password = $("#Input_Password");

    // The same rules Identity uses by default
    var checks = {
        length: function (text) { return text.length >= 6; },
        upper:  function (text) { return /[A-Z]/.test(text); },
        lower:  function (text) { return /[a-z]/.test(text); },
        digit:  function (text) { return /[0-9]/.test(text); },
        symbol: function (text) { return /[^a-zA-Z0-9]/.test(text); }
    };

    $password.on("input", function () {
        var text = $password.val();
        $rules.find("li").each(function () {
            var rule = $(this).data("rule");
            $(this).toggleClass("is-met", checks[rule](text));
        });
    });
});
