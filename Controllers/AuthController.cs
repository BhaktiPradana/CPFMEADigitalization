using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Data.SqlClient;
using System.Security.Claims;
using Dapper;
using CpPfmeaDigitalization.Models;
using CpPfmeaDigitalization.Models.ViewModels;

namespace CpPfmeaDigitalization.Controllers
{
    public class AuthController : Controller
    {
        private readonly IConfiguration _config;
        public AuthController(IConfiguration config) => _config = config;
        private IDbConnection Connection => new SqlConnection(_config.GetConnectionString("DefaultConnection"));
        public IActionResult Register() => View();

        [HttpPost]
        public IActionResult Register(RegisterViewModel model)
        {
            if (model.Password != model.ConfirmPassword)
            {
                ModelState.AddModelError("", "Password tidak cocok.");
                return View(model);
            }
            using (var db = Connection)
            {
                var hash = BCrypt.Net.BCrypt.HashPassword(model.Password);
                string sql = "INSERT INTO Users (BadgeNumber, FullName, Email, PasswordHash) VALUES (@BadgeNumber, @FullName, @Email, @hash)";
                db.Execute(sql, new { model.BadgeNumber, model.FullName, model.Email, hash });
            }
            return RedirectToAction("Login");
        }
        public IActionResult Login() => View();
        [HttpPost]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            using (var db = Connection)
            {
                var user = db.QuerySingleOrDefault<User>("SELECT * FROM Users WHERE BadgeNumber = @BadgeNumber", new { model.BadgeNumber });
                if (user != null && BCrypt.Net.BCrypt.Verify(model.Password, user.PasswordHash))
                {
                    var claims = new List<Claim> {
                        new Claim(ClaimTypes.Name, user.FullName),
                        new Claim("BadgeNumber", user.BadgeNumber)
                    };
                    var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
                    await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));
                    return RedirectToAction("Index", "Pfmea");
                }
            }
            ModelState.AddModelError("", "Badge Number atau Password salah.");
            return View();
        }
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Pfmea");
        }
    }
}
