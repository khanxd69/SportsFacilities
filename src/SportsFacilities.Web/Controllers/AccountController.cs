using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SportsFacilities.Web.Constants;
using SportsFacilities.Web.Data;
using SportsFacilities.Web.Data.Entities;
using SportsFacilities.Web.Models.Account;
using SportsFacilities.Web.Services;

namespace SportsFacilities.Web.Controllers;

public class AccountController(
    ApplicationDbContext db,
    IPasswordHasher<User> userPasswordHasher,
    IPasswordHasher<AdminAccount> adminPasswordHasher,
    IEmailSender emailSender,
    IWebHostEnvironment environment,
    AuditService audit) : Controller
{
    // Dev-Docs architecture-checkpoint.md §6D — public entry point, routes to a customer
    // category before showing the matching registration form.
    public IActionResult Register() => View();

    [HttpGet]
    public IActionResult RegisterStudent(CustomerCategory category)
    {
        if (category is not (CustomerCategory.CpoSailor or CustomerCategory.Officer))
        {
            return RedirectToAction(nameof(Register));
        }
        return View(new RegisterStudentViewModel { Category = category });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterStudent(RegisterStudentViewModel model)
    {
        if (model.Category is not (CustomerCategory.CpoSailor or CustomerCategory.Officer))
        {
            return RedirectToAction(nameof(Register));
        }

        if (await db.Users.AnyAsync(u => u.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var password = CredentialGenerator.GeneratePassword();
        var user = new User
        {
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Category = model.Category,
            PNumber = model.PNumber,
            Designation = model.Designation,
            PasswordHash = string.Empty
        };
        user.PasswordHash = userPasswordHasher.HashPassword(user, password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        await emailSender.SendAsync(user.Email, "Your Sports Facilities login credentials",
            $"Hello {user.FullName},\n\nYour account has been created.\nEmail: {user.Email}\nPassword: {password}\n\nPlease log in and keep these credentials safe.");

        TempData["RegisteredEmail"] = user.Email;
        if (environment.IsDevelopment())
        {
            TempData["DevPassword"] = password;
        }
        return RedirectToAction(nameof(RegistrationConfirmation));
    }

    [HttpGet]
    public IActionResult RegisterCivilian() => View(new RegisterCivilianViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegisterCivilian(RegisterCivilianViewModel model)
    {
        if (await db.Users.AnyAsync(u => u.Email == model.Email))
        {
            ModelState.AddModelError(nameof(model.Email), "An account with this email already exists.");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var password = CredentialGenerator.GeneratePassword();
        var user = new User
        {
            FullName = model.FullName,
            Email = model.Email,
            PhoneNumber = model.PhoneNumber,
            Category = CustomerCategory.Civilian,
            PasswordHash = string.Empty
        };
        user.PasswordHash = userPasswordHasher.HashPassword(user, password);

        db.Users.Add(user);
        await db.SaveChangesAsync();

        await emailSender.SendAsync(user.Email, "Your Sports Facilities login credentials",
            $"Hello {user.FullName},\n\nYour account has been created.\nEmail: {user.Email}\nPassword: {password}\n\nPlease log in and keep these credentials safe.");

        TempData["RegisteredEmail"] = user.Email;
        if (environment.IsDevelopment())
        {
            TempData["DevPassword"] = password;
        }
        return RedirectToAction(nameof(RegistrationConfirmation));
    }

    [HttpGet]
    public IActionResult RegistrationConfirmation()
    {
        if (TempData["RegisteredEmail"] is not string email)
        {
            return RedirectToAction(nameof(Register));
        }
        ViewBag.Email = email;
        ViewBag.DevPassword = TempData["DevPassword"] as string;
        return View();
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        return View(new LoginViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewBag.ReturnUrl = returnUrl;
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
        var result = user is null
            ? PasswordVerificationResult.Failed
            : userPasswordHasher.VerifyHashedPassword(user, user.PasswordHash, model.Password);

        if (user is null || result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
            return View(model);
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, user.Id.ToString()),
            new(ClaimTypes.Name, user.FullName),
            new(ClaimTypes.Email, user.Email),
            new("AccountType", "Customer"),
            new("Category", user.Category.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            return LocalRedirect(returnUrl);
        }

        return RedirectToAction("Index", "Dashboard");
    }

    [HttpGet]
    public IActionResult AdminLogin(AdminRole selectedTab = AdminRole.SoSports)
    {
        return View(new AdminLoginViewModel { SelectedTab = selectedTab });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AdminLogin(AdminLoginViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var admin = await db.AdminAccounts.FirstOrDefaultAsync(a => a.Email == model.Email);
        var result = admin is null
            ? PasswordVerificationResult.Failed
            : adminPasswordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.Password);

        if (admin is null || result == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(string.Empty, "Incorrect email or password.");
            return View(model);
        }

        // Authorization always uses admin.Role from the database — model.SelectedTab is
        // display-only and is never consulted here (Dev-Docs §35: backend must independently
        // verify the stored role on every request, regardless of which UI tab was used).
        await SignInAdminAsync(admin);

        // Chief accounts (and the seeded Head of Sports account) start with a temp
        // credential and must change it on first login (§36). RequirePasswordChangeFilter
        // (Filters/RequirePasswordChangeFilter.cs) enforces this on every later request too —
        // not just this initial redirect — by reading the MustChangePassword claim set below.
        if (admin.MustChangePassword)
        {
            return RedirectToAction(nameof(ChangePassword));
        }
        return RedirectToRoleHome(admin.Role);
    }

    // Signs the admin cookie in (or refreshes it) with the current MustChangePassword state.
    // Used at login, and again right after a password change so the cookie's claim reflects
    // the new state immediately — otherwise the old "must change" claim would linger for the
    // rest of the browser session even though the DB row is already fixed.
    private async Task SignInAdminAsync(AdminAccount admin)
    {
        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, admin.Id.ToString()),
            new(ClaimTypes.Name, admin.FullName),
            new(ClaimTypes.Email, admin.Email),
            new("AccountType", "Admin"),
            new(ClaimTypes.Role, admin.Role.ToString()),
            new("MustChangePassword", admin.MustChangePassword.ToString())
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
    }

    // Centralized role→dashboard redirect (Dev-Docs bug fix: AdminLogin/ChangePassword used to
    // always send every admin to Home regardless of role). AdminRole is a closed enum owned by
    // this codebase, so the switch is exhaustive without a fallback arm hiding a real bug.
    private IActionResult RedirectToRoleHome(AdminRole role) => role switch
    {
        AdminRole.SoSports => RedirectToAction("Index", "SoSports"),
        AdminRole.Chief => RedirectToAction("Index", "Chief"),
        AdminRole.Staff => RedirectToAction("Index", "Staff"),
        _ => throw new ArgumentOutOfRangeException(nameof(role), role, "Unknown admin role.")
    };

    [HttpGet]
    [Authorize(Policy = AuthPolicies.Admin)]
    public IActionResult ChangePassword()
    {
        var role = Enum.Parse<AdminRole>(User.FindFirstValue(ClaimTypes.Role)!);
        ViewData["AdminRole"] = role;
        return View(new ChangePasswordViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = AuthPolicies.Admin)]
    public async Task<IActionResult> ChangePassword(ChangePasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var adminId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var admin = await db.AdminAccounts.FindAsync(adminId);
        if (admin is null)
        {
            return NotFound();
        }

        if (adminPasswordHasher.VerifyHashedPassword(admin, admin.PasswordHash, model.CurrentPassword) == PasswordVerificationResult.Failed)
        {
            ModelState.AddModelError(nameof(model.CurrentPassword), "Current password is incorrect.");
            return View(model);
        }

        admin.PasswordHash = adminPasswordHasher.HashPassword(admin, model.NewPassword);
        admin.MustChangePassword = false;
        await db.SaveChangesAsync();
        await audit.LogAsync(User, "PasswordChanged", "AdminAccount", admin.Id);

        // Re-sign-in so the MustChangePassword claim updates immediately — without this the
        // cookie would still carry "true" and RequirePasswordChangeFilter would keep bouncing
        // the user back here even though the DB row (and their new password) is already fine.
        await SignInAdminAsync(admin);

        TempData["PasswordChanged"] = true;
        return RedirectToRoleHome(admin.Role);
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpGet]
    public IActionResult ForgotPassword() => View(new ForgotPasswordViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public IActionResult ForgotPassword(ForgotPasswordViewModel model)
    {
        // UI shell only for Phase 4 — no reset-token flow yet. Always shows the same
        // confirmation regardless of whether the email exists, so this never confirms or
        // denies account existence to an anonymous caller.
        if (!ModelState.IsValid)
        {
            return View(model);
        }
        return View("ForgotPasswordConfirmation");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Index", "Home");
    }
}
