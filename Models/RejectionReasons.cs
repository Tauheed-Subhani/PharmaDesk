namespace PharmaDesk.Models;

// The fixed list of reasons a pharmacist can pick when rejecting.
// "Other" needs a written explanation.
public static class RejectionReasons
{
    public const string Other = "Other";

    public static readonly string[] All =
    {
        "Prescription unclear or unreadable",
        "Prescription expired",
        "Medicines do not match the prescription",
        "Doctor details or signature missing",
        "Suspected invalid prescription",
        Other
    };
}
