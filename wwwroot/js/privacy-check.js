// Create account: the privacy policy box must be ticked.
// jQuery's validation skips "required" on checkboxes, so we add the rule here.
// (The server checks it again in Register.cshtml.cs.)
$(function () {
    var $box = $("#Input_AcceptPrivacy");
    if ($box.length === 0 || !$box.rules) return;

    $box.rules("add", {
        required: true,
        messages: { required: $box.data("val-required") }
    });
});
