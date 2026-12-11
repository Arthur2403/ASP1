using System.Security.Claims;
using Microsoft.AspNetCore.Identity;

app.MapGet("/signin-google-callback", async (
    SignInManager<IdentityUser> signInManager,
    UserManager<IdentityUser> userManager) =>
{
    var info = await signInManager.GetExternalLoginInfoAsync();
    if (info == null)
    {
        return Results.Redirect("/login?error=true");
    }

    var email = info.Principal.FindFirstValue(ClaimTypes.Email);
    if (string.IsNullOrWhiteSpace(email))
    {
        return Results.Redirect("/login?error=true");
    }

    var user = await userManager.FindByEmailAsync(email);
    if (user == null)
    {
        user = new IdentityUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true
        };

        var createResult = await userManager.CreateAsync(user);
        if (!createResult.Succeeded)
        {
            return Results.Redirect("/login?error=true");
        }
    }

    var existingLogins = await userManager.GetLoginsAsync(user);
    var hasGoogleLogin = existingLogins.Any(l =>
        l.LoginProvider == info.LoginProvider &&
        l.ProviderKey == info.ProviderKey);

    if (!hasGoogleLogin)
    {
        var addLoginResult = await userManager.AddLoginAsync(user, info);
        if (!addLoginResult.Succeeded)
        {
            return Results.Redirect("/login?error=true");
        }
    }

    await signInManager.SignInAsync(user, isPersistent: false);

    return Results.Redirect("/dashboard");
});
