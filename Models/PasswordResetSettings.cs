namespace PharmaDesk.Models;

// Rules for the forgot-password code. Defaults are the ones in CLAUDE.md.
// They can be changed in appsettings.json under "PasswordReset"
// (for example set OtpValidMinutes to 1 to test expiry quickly).
public class PasswordResetSettings
{
    public int OtpValidMinutes { get; set; } = 10;
    public int MaxAttempts { get; set; } = 5;
    public int MinSecondsBetweenRequests { get; set; } = 60;
}
