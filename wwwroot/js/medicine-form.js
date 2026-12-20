// Add / Edit medicine: keeps the preview card on the right in step with the form,
// and shows the chosen picture before it is uploaded.
// This is only a preview. The SERVER still checks every value and the picture file.
$(function () {
    var $form = $("#medicineForm");
    if ($form.length === 0) return;

    // "1650.5" -> "Rs. 1,650.50", the same as MoneyFormat.Rs on the server
    function money(value) {
        var amount = parseFloat(value) || 0;
        var digits = amount % 1 === 0 ? 0 : 2;
        return "Rs. " + amount.toLocaleString("en-US", { minimumFractionDigits: digits, maximumFractionDigits: digits });
    }

    // Text fields: copy what is typed into the card (or a grey hint when empty)
    function copy(field, target, emptyText) {
        $form.find("[data-preview=" + field + "]").on("input change", function () {
            var text = $.trim($(this).val());
            $(target).text(text === "" ? emptyText : text);
        });
    }
    copy("name", "#previewName", "Medicine name");
    copy("strength", "#previewStrength", "Strength and pack");

    $form.find("[data-preview=category]").on("change", function () {
        var chosen = $(this).find("option:selected");
        $("#previewCategory").text(chosen.val() === "" ? "Category" : chosen.text());
    });

    $form.find("[data-preview=price]").on("input", function () {
        $("#previewPrice").text(money($(this).val()));
    });

    $form.find("[data-preview=stock]").on("input", function () {
        var stock = parseInt($(this).val(), 10) || 0;
        $("#previewOut").prop("hidden", stock > 0);
    });

    $form.find("[data-preview=rx]").on("change", function () {
        $("#previewRx").prop("hidden", !this.checked);
    });

    // ----- Picture: drag and drop box and instant preview -----
    var $drop = $("#imageDrop");
    var $file = $("#ImageFile");
    var maxBytes = 2 * 1024 * 1024;

    $file.on("dragenter dragover", function () { $drop.addClass("is-dragging"); });
    $file.on("dragleave drop", function () { $drop.removeClass("is-dragging"); });

    // The picture shown when the page opened, to put back if the choice is cleared
    var $originalImage = $("#previewImage").children(".med-img").first().clone();
    function showOriginalImage() {
        $("#previewImage").children(".med-img").replaceWith($originalImage.clone());
    }

    $file.on("change", function () {
        var file = this.files[0];
        $drop.removeClass("has-file has-error");
        $("#imageError").text("");
        if (!file) {
            showOriginalImage();
            return;
        }

        // Quick checks for the user; the server checks again (type, size and content)
        var okType = /\.(jpe?g|png|webp)$/i.test(file.name);
        if (!okType || file.size > maxBytes) {
            $drop.addClass("has-error");
            $("#imageError").text(okType ? "The picture is larger than 2 MB." : "Choose a JPG, PNG or WebP picture.");
            this.value = "";
            showOriginalImage();
            return;
        }

        $drop.addClass("has-file");
        $("#imageName").text(file.name);

        // Show the picture in the preview card straight away (nothing is uploaded yet)
        var $img = $("<img>", { "class": "med-img", alt: "", src: URL.createObjectURL(file) });
        $("#previewImage").children(".med-img").replaceWith($img);
    });
});
