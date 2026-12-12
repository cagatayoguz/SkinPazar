using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SkinPazar.Web.Data;
using SkinPazar.Web.Models;

namespace SkinPazar.Web.Services;

public sealed class AccountService(MarketDbContext db, UserManager<AppUser> users, SignInManager<AppUser> signIn)
{
    public Task<SignInResult> LoginAsync(LoginForm form) =>
        signIn.PasswordSignInAsync(form.Email.Trim(), form.Password, isPersistent: false, lockoutOnFailure: true);

    public Task LogoutAsync() => signIn.SignOutAsync();

    // Yönetici hesabı pasifleştirdiğinde kilit bitişi çok ileri bir tarihe ayarlanır.
    public Task<bool> IsDeactivatedAsync(string email)
    {
        var normalized = users.NormalizeEmail(email.Trim());
        var limit = DateTimeOffset.UtcNow.AddYears(100);
        return db.Users.AnyAsync(u => u.NormalizedEmail == normalized && u.LockoutEnd > limit);
    }

    public async Task<IReadOnlyList<string>> RegisterAsync(RegisterForm form)
    {
        await using var transaction = await db.Database.BeginTransactionAsync();
        var email = form.Email.Trim();
        var user = new AppUser { Email = email, UserName = email, DisplayName = form.DisplayName.Trim() };

        try
        {
            var result = await users.CreateAsync(user, form.Password);
            if (!result.Succeeded)
                return Errors(result);

            result = await users.AddToRoleAsync(user, Roles.Member);
            if (!result.Succeeded)
                return Errors(result);

            await transaction.CommitAsync();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "UserNameIndex" })
        {
            return ["Bu e-posta adresi zaten kullanılıyor."];
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return [];
    }

    public Task<decimal> GetBalanceAsync(string userId) =>
        db.Wallets.Where(w => w.UserId == userId).Select(w => w.Balance).SingleAsync();

    public async Task<RewardStatus> GetRewardStatusAsync(string userId) =>
        (await db.Database.SqlQuery<RewardStatus>($"""
            SELECT EXISTS (SELECT 1 FROM skin_pazar.gunluk_oduller
                           WHERE user_id = {userId} AND reward_date = skin_pazar.yerel_bugun()) AS "ClaimedToday",
                   skin_pazar.odul_serisi({userId}) AS "Streak"
            """).ToListAsync()).Single();

    private static string[] Errors(IdentityResult result) => result.Errors.Select(error => error.Description).ToArray();
}

public sealed class TurkishIdentityErrors : IdentityErrorDescriber
{
    public override IdentityError DuplicateEmail(string email) => Error(nameof(DuplicateEmail), "Bu e-posta adresi zaten kullanılıyor.");
    public override IdentityError DuplicateUserName(string userName) => Error(nameof(DuplicateUserName), "Bu e-posta adresi zaten kullanılıyor.");
    public override IdentityError InvalidUserName(string? userName) => Error(nameof(InvalidUserName), "Bu e-posta adresi ile kayıt yapılamıyor.");
    public override IdentityError InvalidEmail(string? email) => Error(nameof(InvalidEmail), "Geçerli bir e-posta adresi girin.");
    public override IdentityError PasswordTooShort(int length) => Error(nameof(PasswordTooShort), $"Parola en az {length} karakter olmalı.");
    public override IdentityError PasswordRequiresNonAlphanumeric() => Error(nameof(PasswordRequiresNonAlphanumeric), "Parola en az bir özel karakter içermeli.");
    public override IdentityError PasswordRequiresDigit() => Error(nameof(PasswordRequiresDigit), "Parola en az bir rakam içermeli.");
    public override IdentityError PasswordRequiresLower() => Error(nameof(PasswordRequiresLower), "Parola en az bir küçük harf içermeli.");
    public override IdentityError PasswordRequiresUpper() => Error(nameof(PasswordRequiresUpper), "Parola en az bir büyük harf içermeli.");

    private static IdentityError Error(string code, string message) => new() { Code = code, Description = message };
}
