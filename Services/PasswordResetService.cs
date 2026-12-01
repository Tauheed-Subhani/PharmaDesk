using System.Collections.Concurrent;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PharmaDesk.Models;
using PharmaDesk.Repositories.Interfaces;

namespace PharmaDesk.Services;

// Forgot password with a 6-digit code (OTP) on top of ASP.NET Core Identity.
//
// Rules (from CLAUDE.md):
//  - the answer is always "if the account exists, we sent a code" (nobody can find out who has an account)
//  - the code comes from RandomNumberGenerator and only a HASH of it is stored
//  - valid for 10 minutes, at most 5 wrong tries, one request per minute per email
//  - asking for a new code cancels the older ones
//  - on success Identity creates a reset token, and ResetPasswordAsync uses it (normal password rules apply)
public class PasswordResetService : IPasswordResetService
{
    // The same message for every kind of failure, so it never reveals anything
    private const string WrongCodeMessage = "That code is not correct, or it has expired. Check it and try again, or ask for a new code.";

    // When each email last asked for a code. Static, so it is shared by all requests.
    // It is filled for EVERY email, also unknown ones, so a "please wait" message never gives anything away.
    private static readonly ConcurrentDictionary<string, DateTime> LastRequests = new();

    private readonly UserManager<IdentityUser> _users;
    private readonly IPasswordResetOtpRepository _otps;
    private readonly IEmailService _emailService;
    private readonly PasswordResetSettings _settings;

    public PasswordResetService(
        UserManager<IdentityUser> users,
        IPasswordResetOtpRepository otps,
        IEmailService emailService,
        IOptions<PasswordResetSettings> settings)
    {
        _users = users;
        _otps = otps;
        _emailService = emailService;
        _settings = settings.Value;
    }

    public int OtpValidMinutes => _settings.OtpValidMinutes;

    // ==================== Step 1: ask for a code ====================

    public async Task<ServiceResult> RequestCodeAsync(string email)
    {
        var key = email.Trim().ToLowerInvariant();
        var now = DateTime.UtcNow;

        // One request per minute per email (the same rule for every email)
        if (LastRequests.TryGetValue(key, out var last) &&
            (now - last).TotalSeconds < _settings.MinSecondsBetweenRequests)
        {
            return ServiceResult.Fail("Please wait a minute before asking for another code.");
        }
        LastRequests[key] = now;
        ForgetOldRequests(now);

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user == null)
        {
            // Unknown email: do nothing, but the caller shows the same message as for a real one
            return ServiceResult.Ok();
        }

        // Cancel every older code of this user
        foreach (var old in await _otps.GetUnusedForUserAsync(user.Id))
        {
            old.UsedAt = now;
        }

        // A new random 6-digit code (RandomNumberGenerator is safe for secrets, Random is not)
        var code = RandomNumberGenerator.GetInt32(0, 1_000_000).ToString("D6");

        await _otps.AddAsync(new PasswordResetOtp
        {
            UserId = user.Id,
            OtpHash = HashCode(code),   // only the hash is saved
            ExpiresAt = now.AddMinutes(_settings.OtpValidMinutes),
            Attempts = 0
        });
        await _otps.SaveAsync();

        // The email never throws: if sending fails it is logged and the request goes on
        await _emailService.SendAsync(
            user.Email!,
            "Your PharmaDesk password reset code",
            "<p>Your PharmaDesk code is:</p>" +
            "<p style=\"font-size:24px;letter-spacing:4px\"><strong>" + code + "</strong></p>" +
            "<p>It is valid for " + _settings.OtpValidMinutes + (_settings.OtpValidMinutes == 1 ? " minute. " : " minutes. ") +
            "If you did not ask for it, you can ignore this email.</p>");

        return ServiceResult.Ok();
    }

    // ==================== Step 2: check the code ====================

    public async Task<VerifyCodeResult> VerifyCodeAsync(string email, string code)
    {
        code = (code ?? string.Empty).Trim();
        if (code.Length != 6 || !code.All(char.IsDigit))
            return VerifyCodeResult.Fail(WrongCodeMessage);

        var user = await _users.FindByEmailAsync(email.Trim());
        if (user == null)
            return VerifyCodeResult.Fail(WrongCodeMessage);

        // The newest code that is still open (older ones were cancelled)
        var otp = (await _otps.GetUnusedForUserAsync(user.Id)).FirstOrDefault();
        if (otp == null)
            return VerifyCodeResult.Fail(WrongCodeMessage);

        // Expired?
        if (otp.ExpiresAt < DateTime.UtcNow)
            return VerifyCodeResult.Fail(WrongCodeMessage);

        // Locked after too many wrong tries: even the right code is refused now
        if (otp.Attempts >= _settings.MaxAttempts)
            return VerifyCodeResult.Fail(WrongCodeMessage);

        // Wrong code: count it
        if (!CodeMatches(code, otp.OtpHash))
        {
            otp.Attempts++;
            await _otps.SaveAsync();
            return VerifyCodeResult.Fail(WrongCodeMessage);
        }

        // Right code: it can only be used once
        otp.UsedAt = DateTime.UtcNow;
        await _otps.SaveAsync();

        var token = await _users.GeneratePasswordResetTokenAsync(user);
        return VerifyCodeResult.Ok(token);
    }

    // ==================== Hashing ====================

    // Turns the code into "salt.hash". The salt is random, so two equal codes never look equal.
    // PBKDF2 is slow on purpose, which makes guessing a 6-digit code from the database much harder.
    private static string HashCode(string code)
    {
        var salt = RandomNumberGenerator.GetBytes(16);
        var hash = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(code), salt, 100_000, HashAlgorithmName.SHA256, 32);
        return Convert.ToBase64String(salt) + "." + Convert.ToBase64String(hash);
    }

    private static bool CodeMatches(string code, string stored)
    {
        var parts = stored.Split('.');
        if (parts.Length != 2) return false;

        var salt = Convert.FromBase64String(parts[0]);
        var expected = Convert.FromBase64String(parts[1]);
        var actual = Rfc2898DeriveBytes.Pbkdf2(Encoding.UTF8.GetBytes(code), salt, 100_000, HashAlgorithmName.SHA256, 32);

        // Compares in constant time (does not stop at the first different byte)
        return CryptographicOperations.FixedTimeEquals(expected, actual);
    }

    // Keeps the dictionary small: forget emails that asked more than an hour ago
    private static void ForgetOldRequests(DateTime now)
    {
        foreach (var item in LastRequests)
        {
            if ((now - item.Value).TotalHours > 1)
                LastRequests.TryRemove(item.Key, out _);
        }
    }
}
