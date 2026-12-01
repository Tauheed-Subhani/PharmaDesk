namespace PharmaDesk.Services;

// The answer to "is this code correct?"
public class VerifyCodeResult
{
    public bool Success { get; private set; }
    public string? Error { get; private set; }

    // Only set on success: the one-time token that ResetPasswordAsync needs
    public string? ResetToken { get; private set; }

    public static VerifyCodeResult Ok(string resetToken) => new VerifyCodeResult { Success = true, ResetToken = resetToken };
    public static VerifyCodeResult Fail(string error) => new VerifyCodeResult { Success = false, Error = error };
}

public interface IPasswordResetService
{
    // Sends a 6-digit code if the account exists. The result is the SAME whether it exists or not.
    // It only fails when this email asked for a code less than a minute ago.
    Task<ServiceResult> RequestCodeAsync(string email);

    // Checks the code. On success returns the Identity reset token.
    Task<VerifyCodeResult> VerifyCodeAsync(string email, string code);

    // How long a code is valid, for the message shown to the user
    int OtpValidMinutes { get; }
}
