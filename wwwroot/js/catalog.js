// Catalog page: search and category filter without reloading the page (AJAX).
$(function () {
    var $grid = $("#medicineGrid");
    var $search = $("#searchBox");
    var $category = $("#categoryFilter");
    var timer = null;
    var latestRequest = 0;

    // Ask the server for the cards that match the filters, then swap the grid
    function loadMedicines() {
        var requestNumber = ++latestRequest;
        $grid.addClass("is-loading");

        $.get($grid.data("search-url"), { q: $search.val(), categoryId: $category.val() })
            .done(function (html) {
                // Ignore an old answer if a newer search was already sent
                if (requestNumber === latestRequest) {
                    $grid.html(html);
                }
            })
            .fail(function () {
                showToast("Could not load medicines. Please try again.", "danger");
            })
            .always(function () {
                if (requestNumber === latestRequest) {
                    $grid.removeClass("is-loading");
                }
            });
    }

    // Wait a moment after the last key press, so we do not search on every letter
    $search.on("input", function () {
        clearTimeout(timer);
        timer = setTimeout(loadMedicines, 300);
    });

    $category.on("change", loadMedicines);

    // The "Clear search" button in the empty state (the grid is replaced, so use a delegated handler)
    $grid.on("click", "#clearFilters", function () {
        $search.val("");
        $category.val("");
        loadMedicines();
    });

    // ----- Live updates (SignalR) -----
    // When the admin adds, edits or removes a medicine, or stock changes, the server pushes a
    // tiny message (id + what happened). We then reload the grid with the CURRENT search and
    // category, so the visitor keeps their filters. Guests get this too: the hub is public.
    if (typeof signalR !== "undefined") {
        var liveTimer = null;

        var catalogHub = new signalR.HubConnectionBuilder()
            .withUrl("/hubs/catalog")
            .withAutomaticReconnect()
            .build();

        catalogHub.on("catalogChanged", function () {
            // Wait a moment so several quick changes cause only one reload
            clearTimeout(liveTimer);
            liveTimer = setTimeout(loadMedicines, 300);
        });

        // After a lost connection comes back, catch up
        catalogHub.onreconnected(loadMedicines);

        catalogHub.start().catch(function () {
            // The catalog still works without live updates
        });
    }
});
