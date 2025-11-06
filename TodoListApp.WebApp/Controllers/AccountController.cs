using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApp.Models;
using TodoListApp.WebApp.Services;

namespace TodoListApp.WebApp.Controllers
{
    [AllowAnonymous]
    public sealed class AccountController : Controller
    {
        private readonly IAuthWebApiService auth;

        public AccountController(IAuthWebApiService auth) => this.auth = auth;

        // ---------- Login ----------
        [HttpGet]
        public IActionResult Login(string? returnUrl = null)
        {
            this.ViewBag.ReturnUrl = returnUrl;
            return this.View(new LoginVm { ReturnUrl = returnUrl });
        }

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginVm vm, string? returnUrl = null, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(vm);

            if (!this.ModelState.IsValid)
            {
                return this.View(vm);
            }

            try
            {
                var dto = await this.auth.LoginAsync(vm.UserNameOrEmail, vm.Password, ct);
                if (dto is null)
                {
                    this.ModelState.AddModelError(string.Empty, "Invalid username/email or password.");
                    return this.View(vm);
                }

                var displayName = string.IsNullOrWhiteSpace(dto.UserName) ? (dto.Email ?? dto.UserId) : dto.UserName!;
                var claims = new List<Claim>
                {
                    new (ClaimTypes.NameIdentifier, dto.UserId),
                    new (ClaimTypes.Name, displayName),
                    new (ClaimTypes.Email, dto.Email ?? string.Empty),
                };

                await this.HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                    new AuthenticationProperties { IsPersistent = vm.RememberMe, ExpiresUtc = dto.ExpiresUtc });

                // JWT → HttpOnly cookie used by AuthDelegatingHandler
                this.Response.Cookies.Append(
                    AuthDelegatingHandler.ApiTokenCookieName,
                    dto.AccessToken,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Lax,
                        Expires = dto.ExpiresUtc,
                    });

                var target = returnUrl ?? vm.ReturnUrl;
                return !string.IsNullOrWhiteSpace(target)
                    ? this.Redirect(target)
                    : this.RedirectToAction("Index", "TodoList");
            }
            catch (HttpRequestException ex)
            {
                this.ModelState.AddModelError(string.Empty, $"Login failed: {ex.Message}");
                return this.View(vm);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- Register ----------
        [HttpGet]
        public IActionResult Register() => this.View(new RegisterVm());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterVm vm, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(vm);

            if (!this.ModelState.IsValid || vm.Password != vm.ConfirmPassword)
            {
                if (vm.Password != vm.ConfirmPassword)
                {
                    this.ModelState.AddModelError(nameof(vm.ConfirmPassword), "Passwords do not match.");
                }

                return this.View(vm);
            }

            try
            {
                // IMPORTANT: always send a userName; use email as a safe default
                var userName = vm.Email;
                var dto = await this.auth.RegisterAsync(vm.Email, userName, vm.Password, ct);
                if (dto is null)
                {
                    this.ModelState.AddModelError(string.Empty, "Registration failed.");
                    return this.View(vm);
                }

                var displayName = string.IsNullOrWhiteSpace(dto.UserName) ? (dto.Email ?? dto.UserId) : dto.UserName!;
                var claims = new List<Claim>
                {
                    new (ClaimTypes.NameIdentifier, dto.UserId),
                    new (ClaimTypes.Name, displayName),
                    new (ClaimTypes.Email, dto.Email ?? string.Empty),
                };

                await this.HttpContext.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)),
                    new AuthenticationProperties { ExpiresUtc = dto.ExpiresUtc });

                this.Response.Cookies.Append(
                    AuthDelegatingHandler.ApiTokenCookieName,
                    dto.AccessToken,
                    new CookieOptions
                    {
                        HttpOnly = true,
                        Secure = true,
                        SameSite = SameSiteMode.Lax,
                        Expires = dto.ExpiresUtc,
                    });

                return this.RedirectToAction("Index", "TodoList");
            }
            catch (HttpRequestException ex)
            {
                // Now you'll see the actual server-side reason (duplicate email, etc.)
                this.ModelState.AddModelError(string.Empty, $"Registration failed: {ex.Message}");
                return this.View(vm);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- Logout ----------
        [Authorize]
        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await this.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            this.Response.Cookies.Delete(AuthDelegatingHandler.ApiTokenCookieName);
            return this.RedirectToAction("Login");
        }

        // ---------- Forgot Password (US29) ----------
        [HttpGet]
        public IActionResult ForgotPassword() => this.View(new ForgotPasswordVm());

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ForgotPassword(ForgotPasswordVm vm, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(vm);

            if (!this.ModelState.IsValid)
            {
                return this.View(vm);
            }

            try
            {
                var result = await this.auth.ForgotPasswordAsync(
                    vm.Email,
                    redirectUrl: this.Url.Action("ResetPassword", "Account", null, this.Request.Scheme) ?? string.Empty,
                    ct);

                var status = result.Status;
                var token = result.Token;
                var isSuccess = !string.IsNullOrEmpty(status) &&
                                status.Equals("Success", StringComparison.OrdinalIgnoreCase);

                if (isSuccess && !string.IsNullOrWhiteSpace(token))
                {
                    return this.RedirectToAction(nameof(this.ResetPassword), new { email = vm.Email, token });
                }

                this.TempData["Ok"] = "If that email is registered, a reset link has been sent.";
                return this.RedirectToAction(nameof(this.Login));
            }
            catch (HttpRequestException ex)
            {
                this.ModelState.AddModelError(string.Empty, $"Could not start password reset: {ex.Message}");
                return this.View(vm);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        // ---------- Reset Password (US29) ----------
        [HttpGet]
        public IActionResult ResetPassword(string email, string token)
            => this.View(new ResetPasswordVm { Email = email, Token = token });

        [HttpPost, ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(ResetPasswordVm vm, CancellationToken ct = default)
        {
            ArgumentNullException.ThrowIfNull(vm);

            if (!this.ModelState.IsValid)
            {
                return this.View(vm);
            }

            try
            {
                var ok = await this.auth.ResetPasswordAsync(vm.Email, vm.Token, vm.NewPassword, ct);
                if (ok)
                {
                    this.TempData["Ok"] = "Password has been reset. Please sign in.";
                    return this.RedirectToAction(nameof(this.Login));
                }

                this.ModelState.AddModelError(string.Empty, "Failed to reset password.");
                return this.View(vm);
            }
            catch (HttpRequestException ex)
            {
                this.ModelState.AddModelError(string.Empty, $"Failed to reset password: {ex.Message}");
                return this.View(vm);
            }
            catch (OperationCanceledException)
            {
                throw;
            }
        }

        public IActionResult Login(Uri? returnUrl = null)
        {
            throw new NotImplementedException();
        }

        public async Task<IActionResult> Login(LoginVm vm, Uri? returnUrl = null, CancellationToken ct = default)
        {
            throw new NotImplementedException();
        }
    }
}
