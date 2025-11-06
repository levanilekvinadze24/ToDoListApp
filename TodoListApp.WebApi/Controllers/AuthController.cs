using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using TodoListApp.WebApi.Identity;
using TodoListApp.WebApi.Models.Auth;
using TodoListApp.WebApi.Services;

namespace TodoListApp.WebApi.Controllers
{
    [ApiController]
    [Route("api/auth")]
    [Authorize] // default: require auth unless allowed
    public sealed class AuthController : ControllerBase
    {
        private readonly SignInManager<ApplicationUser> signInManager;
        private readonly UserManager<ApplicationUser> userManager;
        private readonly ITokenService tokens;
        private readonly IConfiguration cfg;

        public AuthController(
            SignInManager<ApplicationUser> signInManager,
            UserManager<ApplicationUser> userManager,
            ITokenService tokens,
            IConfiguration cfg)
        {
            this.signInManager = signInManager;
            this.userManager = userManager;
            this.tokens = tokens;
            this.cfg = cfg;
        }

        // ---------- Register ----------
        [HttpPost("register")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<ActionResult<AuthResponse>> Register([FromBody] RegisterRequest req)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (!this.ModelState.IsValid)
            {
                return this.ValidationProblem(ModelState);
            }

            if (string.IsNullOrWhiteSpace(req.UserName))
            {
                req.UserName = req.Email;
            }

            if (await this.userManager.FindByEmailAsync(req.Email) is not null)
            {
                return this.Conflict("Email is already registered.");
            }

            if (await this.userManager.FindByNameAsync(req.UserName) is not null)
            {
                return this.Conflict("UserName is already taken.");
            }

            var user = new ApplicationUser
            {
                UserName = req.UserName,
                Email = req.Email,
                EmailConfirmed = true, // dev convenience
            };

            var create = await this.userManager.CreateAsync(user, req.Password);
            if (!create.Succeeded)
            {
                var errors = string.Join("; ", create.Errors.Select(e => $"{e.Code}: {e.Description}"));
                return this.BadRequest(errors);
            }

            var roles = await this.userManager.GetRolesAsync(user);
            var jwt = this.tokens.CreateToken(user, roles);
            return this.Ok(new AuthResponse(jwt, this.GetAccessTokenExpiryUtc(), user.Id, user.UserName!, user.Email));
        }

        // ---------- Login ----------
        [HttpPost("login")]
        [AllowAnonymous]
        [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status401Unauthorized)]
        public async Task<ActionResult<AuthResponse>> Login([FromBody] LoginRequest req)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (string.IsNullOrWhiteSpace(req.userNameOrEmail) || string.IsNullOrWhiteSpace(req.password))
            {
                return this.BadRequest("UserNameOrEmail and Password are required.");
            }

            var user = await this.userManager.FindByNameAsync(req.userNameOrEmail)
                       ?? await this.userManager.FindByEmailAsync(req.userNameOrEmail);

            if (user is null)
            {
                return this.Unauthorized();
            }

            var signIn = await this.signInManager.CheckPasswordSignInAsync(user, req.password, lockoutOnFailure: false);
            if (!signIn.Succeeded)
            {
                return this.Unauthorized();
            }

            var roles = await this.userManager.GetRolesAsync(user);
            var jwt = this.tokens.CreateToken(user, roles);
            return this.Ok(new AuthResponse(jwt, this.GetAccessTokenExpiryUtc(), user.Id, user.UserName!, user.Email));
        }

        // ---------- Me ----------
        [HttpGet("me")]
        public async Task<ActionResult<object>> Me()
        {
            var userId = this.User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrWhiteSpace(userId))
            {
                return this.Unauthorized();
            }

            var user = await this.userManager.FindByIdAsync(userId);
            if (user is null)
            {
                return this.Unauthorized();
            }

            return this.Ok(new { userId = user.Id, userName = user.UserName, email = user.Email });
        }

        // ---------- Forgot password (US29, request reset token) ----------
        // In dev we return { status, token } so the UI can navigate to reset form directly.
        [HttpPost("forgot-password")]
        [AllowAnonymous]
        public async Task<ActionResult<object>> ForgotPassword([FromBody] ForgotPasswordRequest req)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (!this.ModelState.IsValid)
            {
                return this.ValidationProblem(this.ModelState);
            }

            var user = await this.userManager.FindByEmailAsync(req.Email);
            if (user is null)
            {
                return this.Ok(new { status = "sent" }); // don't reveal user existence
            }

            var token = await this.userManager.GeneratePasswordResetTokenAsync(user);

            // In production you would email a link like:
            // $"{req.RedirectUrl}?email={Uri.EscapeDataString(req.Email)}&token={Uri.EscapeDataString(token)}"
            return this.Ok(new { status = "sent", token });
        }

        // ---------- Reset password (US29, apply new password) ----------
        [HttpPost("reset-password")]
        [AllowAnonymous]
        public async Task<ActionResult<object>> ResetPassword([FromBody] ResetPasswordRequest req)
        {
            ArgumentNullException.ThrowIfNull(req);

            if (!this.ModelState.IsValid)
            {
                return this.ValidationProblem(this.ModelState);
            }

            var user = await this.userManager.FindByEmailAsync(req.Email);
            if (user is null)
            {
                return this.BadRequest("Invalid user.");
            }

            var result = await this.userManager.ResetPasswordAsync(user, req.Token, req.NewPassword);
            if (!result.Succeeded)
            {
                var errors = string.Join("; ", result.Errors.Select(e => $"{e.Code}: {e.Description}"));
                return this.BadRequest(errors);
            }

            return this.Ok(new { status = "ok" });
        }

        private DateTime GetAccessTokenExpiryUtc()
        {
            var minutes = this.cfg.GetValue<int?>("Jwt:AccessTokenMinutes") ?? 120;
            return DateTime.UtcNow.AddMinutes(minutes);
        }
    }
}
