using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using LoginApp.Models;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;

namespace LoginApp.Controllers
{
	public class AccountController : Controller
	{
		private static List<User> _users = new List<User>
		{
			new User
			{
				Id = 1,
				FullName = "Admin User",
				Email = "admin@example.com",
				PasswordHash = HashPassword("admin123") ?? string.Empty,
				CreatedAt = DateTime.UtcNow,
				IsActive = true
			}
		};

		[HttpGet]
		public IActionResult Login(string returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Login(LoginViewModel model, string returnUrl = null)
		{
			ViewData["ReturnUrl"] = returnUrl;

			if (ModelState.IsValid)
			{
				var user = _users.FirstOrDefault(u => u.Email == model.Email && u.IsActive);

				if (user != null && VerifyPassword(model.Password, user.PasswordHash))
				{
					// Update last login time
					user.LastLoginAt = DateTime.UtcNow;

					var claims = new List<Claim>
					{
						new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
						new Claim(ClaimTypes.Name, user.FullName),
						new Claim(ClaimTypes.Email, user.Email)
					};

					var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
					var authProperties = new AuthenticationProperties
					{
						IsPersistent = model.RememberMe,
						ExpiresUtc = model.RememberMe ? DateTimeOffset.UtcNow.AddDays(30) : DateTimeOffset.UtcNow.AddHours(12)
					};

					await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
						new ClaimsPrincipal(claimsIdentity), authProperties);

					if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
					{
						return Redirect(returnUrl);
					}
					else
					{
						return RedirectToAction("Index", "Home");
					}
				}
				else
				{
					ModelState.AddModelError(string.Empty, "Invalid login attempt.");
					return View(model);
				}
			}

			return View(model);
		}

		[HttpGet]
		public IActionResult Register()
		{
			return View();
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Register(RegisterViewModel model)
		{
			if (ModelState.IsValid)
			{
				if (_users.Any(u => u.Email == model.Email))
				{
					ModelState.AddModelError("Email", "Email already exists.");
					return View(model);
				}

				var user = new User
				{
					Id = _users.Count + 1,
					FullName = model.FullName,
					Email = model.Email,
					PasswordHash = HashPassword(model.Password) ?? string.Empty,
					CreatedAt = DateTime.UtcNow,
					IsActive = true
				};

				_users.Add(user);

				// Auto-login after registration
				var claims = new List<Claim>
				{
					new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
					new Claim(ClaimTypes.Name, user.FullName),
					new Claim(ClaimTypes.Email, user.Email)
				};

				var claimsIdentity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
				var authProperties = new AuthenticationProperties
				{
					IsPersistent = true,
					ExpiresUtc = DateTimeOffset.UtcNow.AddDays(30)
				};

				await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
					new ClaimsPrincipal(claimsIdentity), authProperties);

				return RedirectToAction("Index", "Home");
			}

			return View(model);
		}

		[HttpPost]
		[ValidateAntiForgeryToken]
		public async Task<IActionResult> Logout()
		{
			await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
			return RedirectToAction("Index", "Home");
		}

		private static string HashPassword(string password)
		{
			using var sha256 = SHA256.Create();
			var hashedBytes = sha256.ComputeHash(Encoding.UTF8.GetBytes(password));
			return Convert.ToBase64String(hashedBytes);
		}

		private static bool VerifyPassword(string password, string hash)
		{
			return HashPassword(password) == hash;
		}
	}
}