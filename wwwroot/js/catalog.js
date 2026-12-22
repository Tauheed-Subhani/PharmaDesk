// Home and Medicines pages: search and category tiles without reloading the page (AJAX).
// The search box is the one in the header (#headerSearch).
$(function () {
    var $grid = $("#medicineGrid");
    var $search = $("#headerSearch");
    var $tiles = $(".js-category-tile");    // the category tiles with pictures
    var $category = $("#categoryFilter");   // a hidden box that holds the chosen category id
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
                    revealIn($grid);   // the new cards fade up one after another (site.js)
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

    // Marks one tile as the chosen one ("" = no category, show all medicines)
    function chooseCategory(categoryId) {
        var chosenName = "";
        $category.val(categoryId);
        $tiles.each(function () {
            var isChosen = String($(this).data("category")) === String(categoryId);
            $(this).toggleClass("is-active", isChosen).attr("aria-pressed", isChosen ? "true" : "false");
            if (isChosen) chosenName = $(this).data("name");
        });

        // The line "Showing Antibiotics - Show all medicines" above the grid
        $("#chosenCategoryName").text(chosenName);
        $("#chosenCategory").toggleClass("d-none", chosenName === "");
    }

    // A link can open the page with a category already chosen
    chooseCategory($category.val());

    // Scrolls down to the medicines, unless they are already on the screen
    function showGrid() {
        var top = $grid[0].getBoundingClientRect().top;
        if (top > window.innerHeight * 0.6 || top < 0) {
            $("#shop")[0].scrollIntoView({ block: "start" });
        }
    }

    // Wait a moment after the last key press, so we do not search on every letter
    $search.on("input", function () {
        clearTimeout(timer);
        timer = setTimeout(function () {
            loadMedicines();
            showGrid();
        }, 300);
    });

    // On this page, Enter in the header search filters here instead of opening the Medicines page
    $search.closest("form").on("submit", function (event) {
        event.preventDefault();
        clearTimeout(timer);
        loadMedicines();
        showGrid();
    });

    $("#showAllMedicines").on("click", function () {
        chooseCategory("");
        loadMedicines();
    });

    // A category tile: choose that category (click again to show all)
    $tiles.on("click", function () {
        var id = $(this).data("category");
        chooseCategory(String($category.val()) === String(id) ? "" : id);
        loadMedicines();
        showGrid();
    });

    // The "Clear search" button in the empty state (the grid is replaced, so use a delegated handler)
    $grid.on("click", "#clearFilters", function () {
        $search.val("");
        chooseCategory("");
        loadMedicines();
    });

    // On a computer, the cursor is already in the search box, so the visitor can just type.
    // (Not on a phone: that would pop the keyboard open and hide the medicines.)
    // (Not on the home page either: it starts with the welcome banner.)
    if ($("#hero").length === 0 && window.matchMedia("(hover: hover) and (pointer: fine)").matches && !$search.val()) {
        $search.trigger("focus");
    }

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
