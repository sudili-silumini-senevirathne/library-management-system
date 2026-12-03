using LibraryManagementEF.Models;
using LibraryManagementEF.Services;
using Microsoft.AspNetCore.Authentication;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;
using System.Text.Json;
using System.Linq;
using LibraryManagementEF.Data;

namespace LibraryManagementEF.Controllers
{
    public class AccountController : Controller
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly SignInManager<ApplicationUser> _signInManager;
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;
        private readonly ApplicationDbContext _context;

        public AccountController(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager,
            EmailService emailService,
            IConfiguration configuration,
            ApplicationDbContext context)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _configuration = configuration;
            _context = context;
        }

        // ===========================
        // LOGIN
        // ===========================

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (!new EmailAddressAttribute().IsValid(model.Email))
            {
                TempData["ErrorMessage"] = "Please enter a valid real-world email address.";
                return View(model);
            }

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please enter both your email and password.";
                return View(model);
            }

            var result = await _signInManager.PasswordSignInAsync(
                model.Email,
                model.Password,
                model.RememberMe,
                false);

            if (result.Succeeded)
            {
                return RedirectToAction("Index", "Home");
            }

            TempData["ErrorMessage"] = "Invalid email or password.";
            return View(model);
        }

        // ===========================
        // GOOGLE LOGIN
        // ===========================

        [HttpGet]
        public IActionResult GoogleLogin(string? returnUrl = null)
        {
            var redirectUrl = Url.Action(nameof(GoogleResponse), "Account", new { returnUrl });

            var properties = _signInManager.ConfigureExternalAuthenticationProperties(
                "Google",
                redirectUrl);

            // Always show the Google account chooser
            properties.Items["prompt"] = "select_account";

            return Challenge(properties, "Google");
        }

        [HttpGet]
        public async Task<IActionResult> GoogleResponse(string? returnUrl = null)
        {
            var info = await _signInManager.GetExternalLoginInfoAsync();

            if (info == null)
            {
                TempData["ErrorMessage"] = "Google login failed.";
                return RedirectToAction(nameof(Login));
            }

            // Try signing in if the external login is already linked
            var signInResult = await _signInManager.ExternalLoginSignInAsync(
                info.LoginProvider,
                info.ProviderKey,
                isPersistent: false);

            if (signInResult.Succeeded)
            {
                return RedirectToLocal(returnUrl);
            }

            // Get user details from Google
            var email = info.Principal.FindFirstValue(ClaimTypes.Email);
            var fullName = info.Principal.FindFirstValue(ClaimTypes.Name);

            if (string.IsNullOrEmpty(email))
            {
                TempData["ErrorMessage"] = "Google did not return an email address.";
                return RedirectToAction(nameof(Login));
            }

            // Check if user already exists
            var user = await _userManager.FindByEmailAsync(email);

            if (user == null)
            {
                user = new ApplicationUser
                {
                    UserName = email,
                    Email = email,
                    FullName = fullName ?? "Google User",
                    EmailConfirmed = true
                };

                var createResult = await _userManager.CreateAsync(user);

                if (!createResult.Succeeded)
                {
                    TempData["ErrorMessage"] =
                        string.Join(", ", createResult.Errors.Select(e => e.Description));

                    return RedirectToAction(nameof(Login));
                }

                await _userManager.AddToRoleAsync(user, "User");

                await _userManager.AddLoginAsync(user, info);

                // Reuse an Admin-created member with the same email instead of
                // creating a duplicate member row when the user signs in.
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.Email == email);

                if (member == null)
                {
                    member = new Member
                    {
                        Name = fullName ?? "Google User",
                        Email = email,
                        Phone = "",
                        UserId = user.Id
                    };

                    _context.Members.Add(member);
                }
                else
                {
                    member.UserId = user.Id;

                    if (string.IsNullOrWhiteSpace(member.Name))
                        member.Name = fullName ?? "Google User";
                }

                await _context.SaveChangesAsync();
            }
            else
            {
                // Update FullName if empty
                if (string.IsNullOrWhiteSpace(user.FullName))
                {
                    user.FullName = fullName ?? "Google User";
                    await _userManager.UpdateAsync(user);
                }

                // Link Google login if not already linked
                var logins = await _userManager.GetLoginsAsync(user);

                if (!logins.Any(l =>
                    l.LoginProvider == info.LoginProvider &&
                    l.ProviderKey == info.ProviderKey))
                {
                    await _userManager.AddLoginAsync(user, info);
                }

                // Ensure Member exists. Match by UserId first, then email so an
                // Admin-created member record can be linked instead of duplicated.
                var member = await _context.Members
                    .FirstOrDefaultAsync(m =>
                        m.UserId == user.Id || m.Email == email);

                if (member == null)
                {
                    member = new Member
                    {
                        Name = fullName ?? user.FullName ?? "Google User",
                        Email = email,
                        Phone = "",
                        UserId = user.Id
                    };

                    _context.Members.Add(member);
                }
                else if (string.IsNullOrWhiteSpace(member.UserId))
                {
                    member.UserId = user.Id;
                }

                await _context.SaveChangesAsync();
            }

            await _signInManager.SignInAsync(user, isPersistent: false);

            return RedirectToLocal(returnUrl);
        }

        private IActionResult RedirectToLocal(string? returnUrl)
        {
            if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            {
                return Redirect(returnUrl);
            }

            return RedirectToAction("Index", "Home");
        }


        // ===========================
        // REGISTER
        // ===========================

        [HttpGet]
        public IActionResult Register()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (!ModelState.IsValid)
            {
                string errors = string.Join(
                    " ",
                    ModelState.Values
                        .SelectMany(v => v.Errors)
                        .Select(e => e.ErrorMessage));

                TempData["ErrorMessage"] = errors;
                return View(model);
            }

            model.Email = model.Email.Trim();
            model.FullName = model.FullName.Trim();
            model.Phone = model.Phone.Trim();

            var existingUser = await _userManager.FindByEmailAsync(model.Email);

            if (existingUser != null)
            {
                TempData["ErrorMessage"] =
                    "An account with this email address already exists.";

                return View(model);
            }

            bool isRealInbox = await VerifyEmailExistsAsync(model.Email);

            if (!isRealInbox)
            {
                TempData["ErrorMessage"] =
                    "This email account does not appear to exist. Please use a real active inbox.";

                return View(model);
            }

            var user = new ApplicationUser
            {
                UserName = model.Email,
                Email = model.Email,
                FullName = model.FullName
            };

            var result = await _userManager.CreateAsync(user, model.Password);

            if (result.Succeeded)
            {
                await _userManager.AddToRoleAsync(user, "User");

                // If an Admin already created this member, link that row to
                // the new Identity account instead of creating a duplicate.
                var member = await _context.Members
                    .FirstOrDefaultAsync(m => m.Email == model.Email);

                if (member == null)
                {
                    member = new Member
                    {
                        Name = model.FullName,
                        Phone = model.Phone,
                        Email = model.Email,
                        UserId = user.Id
                    };

                    _context.Members.Add(member);
                }
                else
                {
                    member.Name = model.FullName;
                    member.Phone = model.Phone;
                    member.UserId = user.Id;
                }

                await _context.SaveChangesAsync();

                await _signInManager.SignInAsync(user, false);

                return RedirectToAction("Index", "Home");
            }

            TempData["ErrorMessage"] =
                string.Join(" ", result.Errors.Select(e => e.Description));

            return View(model);
        }

        // ===========================
        // FORGOT PASSWORD
        // ===========================

        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Please provide a valid email format.";
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);

            if (user == null)
            {
                TempData["ErrorMessage"] = "This email address is not registered in our system. Please check your spelling or sign up for a new account.";
                return View(model);
            }

            var token = await _userManager.GeneratePasswordResetTokenAsync(user);

            var resetLink = Url.Action(
                "ResetPassword",
                "Account",
                new { token = token, email = model.Email },
                Request.Scheme);

            await _emailService.SendEmailAsync(
                model.Email,
                "Password Reset",
                $@"<h3>Library Management System</h3>
                   <p>Click the link below to reset your password:</p>
                   <a href='{resetLink}'>Reset Password</a>");

            TempData["SuccessMessage"] = "A password reset link has been successfully sent to your email inbox.";
            return View();
        }

        // ===========================
        // RESET PASSWORD
        // ===========================

        [HttpGet]
        public IActionResult ResetPassword(string token, string email)
        {
            ViewBag.Token = token;
            ViewBag.Email = email;
            return View();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = string.Join(" ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
                ViewBag.Token = model.Token;
                ViewBag.Email = model.Email;
                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(model.Email);
            if (user == null)
            {
                return RedirectToAction("Login");
            }

            var result = await _userManager.ResetPasswordAsync(user, model.Token, model.Password);

            if (result.Succeeded)
            {
                TempData["SuccessMessage"] = "Your password has been reset successfully. You can login now.";
                return RedirectToAction("Login");
            }

            TempData["ErrorMessage"] = string.Join(" ", result.Errors.Select(e => e.Description));
            ViewBag.Token = model.Token;
            ViewBag.Email = model.Email;
            return View(model);
        }

        // ===========================
        // LOGOUT
        // ===========================

        public async Task<IActionResult> Logout()
        {
            await _signInManager.SignOutAsync();
            return RedirectToAction(nameof(Login));
        }

        // ==========================================================
        // HELPER METHOD: Live External API Call
        // ==========================================================
        private async Task<bool> VerifyEmailExistsAsync(string email)
        {
            try
            {
                string? apiKey =
                    _configuration["EmailVerificationSettings:ApiKey"];

                // Email verification is a convenience check. If no key is
                // configured, do not block registration.
                if (string.IsNullOrWhiteSpace(apiKey))
                    return true;

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromSeconds(10);

                    string url =
                        "https://email-reputation.abstractapi.com/v1/" +
                        $"?api_key={Uri.EscapeDataString(apiKey)}" +
                        $"&email={Uri.EscapeDataString(email)}";

                    var response = await client.GetAsync(url);
                    if (response.IsSuccessStatusCode)
                    {
                        string jsonString = await response.Content.ReadAsStringAsync();

                        using (JsonDocument doc = JsonDocument.Parse(jsonString))
                        {
                            var root = doc.RootElement;

                            // 1. Block if the formatting is completely broken
                            if (root.TryGetProperty("is_valid_format", out JsonElement formatProp))
                            {
                                if (formatProp.TryGetProperty("value", out JsonElement val) && !val.GetBoolean())
                                {
                                    return false;
                                }
                            }

                            // 2. Block if the user is trying to use a burner/disposable email (e.g., Mailinator, Yopmail)
                            if (root.TryGetProperty("is_disposable_email", out JsonElement disposableProp))
                            {
                                if (disposableProp.TryGetProperty("value", out JsonElement val) && val.GetBoolean())
                                {
                                    return false;
                                }
                            }

                            return true;
                        }
                    }
                    else
                    {
                        return true; // Let them pass if the API limits are exhausted
                    }
                }
            }
            catch (Exception)
            {
                return true;
            }
        }
    }
}