// Shows a small message in the corner of the screen for 4 seconds.
// type is "success", "danger" or "info". Needs jQuery and #toast-stack in the layout.
// It slides up when it appears and slides down when it leaves (see .app-toast in style.css).
function showToast(message, type) {
    type = type || "info";

    var icons = {
        success: "bi-check-circle",
        danger: "bi-exclamation-circle",
        info: "bi-info-circle"
    };

    // .text() keeps the message safe (no HTML is injected)
    var $toast = $('<div class="app-toast" role="status"></div>')
        .addClass("app-toast--" + type)
        .append($('<i class="bi" aria-hidden="true"></i>').addClass(icons[type] || icons.info))
        .append($("<span></span>").text(message));

    $("#toast-stack").append($toast);

    // Next frame: add the class, so the CSS transition plays from the hidden state
    requestAnimationFrame(function () {
        requestAnimationFrame(function () {
            $toast.addClass("is-shown");
        });
    });

    // Leave the same way it came in, then remove it
    setTimeout(function () {
        $toast.removeClass("is-shown");
        setTimeout(function () { $toast.remove(); }, 400);
    }, 4000);
}
