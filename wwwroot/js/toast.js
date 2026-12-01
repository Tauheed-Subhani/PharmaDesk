// Shows a small message in the corner of the screen for 4 seconds.
// type is "success", "danger" or "info". Needs jQuery and #toast-stack in the layout.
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

    setTimeout(function () {
        $toast.fadeOut(200, function () { $(this).remove(); });
    }, 4000);
}
