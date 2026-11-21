
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using RaceDay.MVC.Models;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;

namespace RaceDay.MVC.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _clientFactory;

        public AccountController(IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }

        // Display registration page
        [HttpGet]
        public IActionResult Register()
        {
            return View(new RegisterViewModel());
        }

        // Register a new user through RaceDay.API
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(
            RegisterViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (model.Role != "Organiser" &&
                model.Role != "Participant")
            {
                ModelState.AddModelError(
                    nameof(model.Role),
                    "Invalid role selected.");

                return View(model);
            }

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                var response = await client.PostAsJsonAsync(
                    "api/auth/register",
                    new
                    {
                        model.FullName,
                        model.Email,
                        model.Password,
                        model.Role
                    });

                if (response.IsSuccessStatusCode)
                {
                    TempData["Success"] =
                        "Registration successful! Please log in.";

                    return RedirectToAction(nameof(Login));
                }

                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    ModelState.AddModelError(
                        nameof(model.Email),
                        "This email is already registered.");
                }
                else
                {
                    ModelState.AddModelError(
                        "",
                        "Registration failed. Check your details.");
                }
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Cannot connect to RaceDay API.");
            }

            return View(model);
        }

        // Display login page
        [HttpGet]
        public IActionResult Login()
        {
            return View(new LoginViewModel());
        }

        // Log in through RaceDay.API
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(
            LoginViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                // Send login details to the API
                var response = await client.PostAsJsonAsync(
                    "api/auth/login",
                    new
                    {
                        model.Email,
                        model.Password
                    });

                if (!response.IsSuccessStatusCode)
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid email or password.");

                    return View(model);
                }

                var loginResult = await response.Content
                    .ReadFromJsonAsync<LoginResponse>();

                if (loginResult == null ||
                    loginResult.UserId <= 0 ||
                    (loginResult.Role != "Organiser" &&
                     loginResult.Role != "Participant"))
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid login response.");

                    return View(model);
                }


                // Retrieve the authentication cookie issued by RaceDay.API
                var apiCookie = response.Headers
                    .TryGetValues("Set-Cookie", out var cookies)
                    ? cookies.FirstOrDefault(c =>
                        c.StartsWith(
                            "RaceDay.Auth=",
                            StringComparison.OrdinalIgnoreCase))
                    : null;


                if (string.IsNullOrWhiteSpace(apiCookie))
                {
                    ModelState.AddModelError(
                        "",
                        "The API did not return an authentication cookie.");

                    return View(model);
                }

                // Store only the cookie name and value
                var cookiePair = apiCookie.Split(';')[0];

                // Save the API cookie for future API requests
                HttpContext.Session.SetString(
                    "ApiAuthCookie",
                    cookiePair);

                // Create MVC authentication claims
                var claims = new List<Claim>
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        loginResult.UserId.ToString()),

                    new Claim(
                        ClaimTypes.Role,
                        loginResult.Role)
                };

                var identity = new ClaimsIdentity(
                    claims,
                    "RaceDayCookie");

                var principal = new ClaimsPrincipal(identity);

                // Sign in to the MVC application
                await HttpContext.SignInAsync(
                    "RaceDayCookie",
                    principal,
                    new AuthenticationProperties
                    {
                        IsPersistent = false,
                        ExpiresUtc =
                            DateTimeOffset.UtcNow.AddMinutes(30)
                    });

                // Store user information in the MVC session
                HttpContext.Session.SetInt32(
                    "UserId",
                    loginResult.UserId);

                HttpContext.Session.SetString(
                    "Role",
                    loginResult.Role);

                // Redirect according to the user's role
                if (loginResult.Role == "Organiser")
                {
                    return RedirectToAction(
                        "Index",
                        "Organiser");
                }

                return RedirectToAction(
                    "Index",
                    "Participant");
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Cannot connect to RaceDay API.");

                return View(model);
            }
        }

        // Log out of MVC and clear saved API credentials
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync("RaceDayCookie");

            HttpContext.Session.Clear();

            TempData["Success"] =
                "You have logged out successfully.";

            return RedirectToAction(nameof(Login));
        }

        // Login response from RaceDay.API
        public class LoginResponse
        {
            public int UserId { get; set; }

            public string Role { get; set; } = "";
        }
    }
}
