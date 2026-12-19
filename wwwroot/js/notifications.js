// Live notifications for logged-in users (SignalR).
// - a new notification: the bell count goes up, the item is added and a toast appears
// - "queueChanged": the pharmacist and staff queues reload themselves
// The page works without this file: the bell is also filled when the page loads.
// Needs jQuery, toast.js, cart.js (for antiForgeryToken) and the SignalR script.
$(function () {
    var $bell = $("#notificationBell");

    // No bell means the visitor is not logged in. No SignalR means the script did not load.
    if ($bell.length === 0 || typeof signalR === "undefined") {
        return;
    }

    var $list = $("#notifList");

    function setCount(count) {
        $("#bellCount").text(count).toggleClass("d-none", count === 0);
    }

    // Reload the latest 5 and the count from the server
    function refreshBell() {
        $.get("/Notifications/Latest").done(function (html, status, xhr) {
            $list.html(html);
            setCount(parseInt(xhr.getResponseHeader("X-Unread-Count") || "0", 10));
        });
    }

    // Put a new notification at the top of the list
    function addToBell(n) {
        $list.find(".notif-empty").remove();

        var $item = $('<li class="notif-item notif-item--unread"></li>').attr("data-id", n.id);
        var $link = $('<a class="notif-link"></a>')
            .attr("href", n.link || "#")
            .attr("data-id", n.id)
            .append($('<span class="notif-text"></span>').text(n.message))   // .text(): no HTML can sneak in
            .append($('<span class="notif-time"></span>').text("just now"));
        $item.append($link);
        $list.prepend($item);

        // The bell only shows the latest 5
        $list.find(".notif-item").slice(5).remove();

        setCount(n.unreadCount);
    }

    // Clicking a notification marks it as read, then opens its page
    $list.on("click", ".notif-link", function (event) {
        event.preventDefault();

        var $link = $(this);
        var href = $link.attr("href");
        var go = function () {
            if (href && href !== "#") {
                window.location.href = href;
            }
        };

        $.post("/Notifications/MarkRead", { id: $link.data("id"), __RequestVerificationToken: antiForgeryToken() })
            .done(function (result) {
                $link.closest("li").removeClass("notif-item--unread");
                setCount(result.unreadCount);
            })
            .always(go);
    });

    $("#markAllRead").on("click", function () {
        $.post("/Notifications/MarkAllRead", { __RequestVerificationToken: antiForgeryToken() })
            .done(function () {
                $list.find(".notif-item").removeClass("notif-item--unread");
                setCount(0);
            });
    });

    // Areas that reload themselves when a queue changes (they carry data-live-url)
    var refreshTimer = null;
    function refreshLiveAreas() {
        clearTimeout(refreshTimer);
        // Wait a moment, so several quick changes cause only one reload
        refreshTimer = setTimeout(function () {
            $("[data-live-url]").each(function () {
                var $area = $(this);
                $.get($area.data("live-url")).done(function (html) {
                    // Remember which rows were already on screen
                    var oldIds = $area.find("[data-id]").map(function () { return $(this).data("id"); }).get();

                    $area.html(html);

                    // Rows that were there before should not slide in again; only new rows do
                    $area.find("[data-id]").each(function () {
                        if (oldIds.indexOf($(this).data("id")) !== -1) $(this).addClass("is-old");
                    });
                });
            });
        }, 300);
    }

    var connection = new signalR.HubConnectionBuilder()
        .withUrl("/hubs/notifications")
        .withAutomaticReconnect()
        .build();

    // The bell icon swings for a moment when something new arrives
    function ringBell() {
        var icon = $bell.find(".bi-bell")[0];
        if (!icon || !icon.animate || window.matchMedia("(prefers-reduced-motion: reduce)").matches) return;
        icon.animate([
            { transform: "rotate(0)" }, { transform: "rotate(16deg)" }, { transform: "rotate(-12deg)" },
            { transform: "rotate(8deg)" }, { transform: "rotate(-4deg)" }, { transform: "rotate(0)" }
        ], { duration: 700, easing: "ease-in-out" });
    }

    // On a customer's order page: when THIS order changes, reload the top part of the page
    // (status, timeline). The timeline then draws itself again up to the new step.
    function refreshOrderPage(n) {
        var $live = $("#orderLive");
        if ($live.length === 0 || !n.link) return;
        if (n.link !== "/Orders/Details/" + $live.data("order-id")) return;

        $.get(window.location.href).done(function (html) {
            var $newLive = $("<div>").html(html).find("#orderLive");
            if ($newLive.length) $live.replaceWith($newLive);
        });
    }

    connection.on("notificationReceived", function (n) {
        addToBell(n);
        ringBell();
        showToast(n.message, "info");
        refreshOrderPage(n);
    });

    connection.on("queueChanged", refreshLiveAreas);

    // After a lost connection comes back, catch up with anything missed
    connection.onreconnected(function () {
        refreshBell();
        refreshLiveAreas();
    });

    connection.start().catch(function () {
        // The page still works. The bell is filled from the database when a page loads.
    });
});
