
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.MVC.Models;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;

namespace RaceDay.MVC.Controllers
{
    // Only logged-in Participants can access these pages
    [Authorize(Roles = "Participant")]
    public class ParticipantController : Controller
    {
        private readonly IHttpClientFactory _clientFactory;

        public ParticipantController(
            IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }

        // Display the Participant Dashboard
        [HttpGet]
        public IActionResult Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            ViewBag.ParticipantId = userId;

            return View();
        }

        // Retrieve the API authentication cookie
        private string? GetApiCookie()
        {
            return HttpContext.Session.GetString(
                "ApiAuthCookie");
        }

        // Send an authenticated request to RaceDay.API
        private async Task<HttpResponseMessage> SendApiRequest(
            HttpClient client,
            HttpMethod method,
            string url,
            object? data = null)
        {
            using var request = new HttpRequestMessage(
                method, url);

            request.Headers.TryAddWithoutValidation(
                "Cookie",
                GetApiCookie());

            if (data != null)
            {
                request.Content = JsonContent.Create(data);
            }

            return await client.SendAsync(request);
        }

        // GET: /Participant/Events
        [HttpGet]
        public async Task<IActionResult> Events()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    "api/events");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load racing events.";

                    return View(
                        new List<RaceEventViewModel>());
                }

                var events = await response.Content
                    .ReadFromJsonAsync<
                        List<RaceEventViewModel>>();

                return View(
                    events ?? new List<RaceEventViewModel>());
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(
                    new List<RaceEventViewModel>());
            }
        }

        // GET: /Participant/Details/2
        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            if (id <= 0)
                return NotFound();

            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var eventResponse =
                    await SendApiRequest(
                        client,
                        HttpMethod.Get,
                        $"api/events/{id}");

                if (eventResponse.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (eventResponse.StatusCode ==
                    HttpStatusCode.NotFound)
                {
                    return NotFound(
                        "The selected event was not found.");
                }

                if (!eventResponse.IsSuccessStatusCode)
                {
                    TempData["Error"] =
                        "Unable to load event details.";

                    return RedirectToAction(nameof(Events));
                }

                var raceEvent = await eventResponse.Content
                    .ReadFromJsonAsync<EventDetailsViewModel>();

                if (raceEvent == null)
                    return NotFound();

                using var categoryResponse =
                    await SendApiRequest(
                        client,
                        HttpMethod.Get,
                        $"api/categories/event/{id}");

                if (categoryResponse.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (!categoryResponse.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load race categories.";

                    return View(raceEvent);
                }

                var categories = await categoryResponse.Content
                    .ReadFromJsonAsync<
                        List<RaceCategoryViewModel>>();

                raceEvent.Categories =
                    categories ?? new List<RaceCategoryViewModel>();

                return View(raceEvent);
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Cannot connect to RaceDay API.";

                return RedirectToAction(nameof(Events));
            }
        }

        // POST: /Participant/EnterRace
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EnterRace(
            int raceEventId,
            int raceCategoryId)
        {
            if (raceEventId <= 0 ||
                raceCategoryId <= 0)
            {
                TempData["Error"] =
                    "Please select a valid race category.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = raceEventId });
            }

            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response =
                    await SendApiRequest(
                        client,
                        HttpMethod.Post,
                        "api/enrolments",
                        new
                        {
                            RaceEventId = raceEventId,
                            RaceCategoryId = raceCategoryId
                        });

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (response.StatusCode ==
                    HttpStatusCode.Conflict)
                {
                    TempData["Error"] =
                        "You are already enrolled in this race.";
                }
                else if (response.StatusCode ==
                    HttpStatusCode.BadRequest)
                {
                    TempData["Error"] =
                        "Invalid category selected.";
                }
                else if (response.IsSuccessStatusCode)
                {
                    TempData["Success"] =
                        "You have successfully entered the race!";
                }
                else
                {
                    TempData["Error"] =
                        "Unable to enter this race.";
                }

                return RedirectToAction(
                    nameof(Details),
                    new { id = raceEventId });
            }
            catch (HttpRequestException)
            {
                TempData["Error"] =
                    "Cannot connect to RaceDay API.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = raceEventId });
            }
        }

        // GET: /Participant/MyEnrolments
        // Display races entered by the logged-in Participant
        [HttpGet]
        public async Task<IActionResult> MyEnrolments()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                // Retrieve the Participant's enrolments
                using var response =
                    await SendApiRequest(
                        client,
                        HttpMethod.Get,
                        "api/enrolments/my");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load your enrolments.";

                    return View(
                        new List<MyEnrolmentViewModel>());
                }

                var enrolments = await response.Content
                    .ReadFromJsonAsync<
                        List<MyEnrolmentViewModel>>()
                    ?? new List<MyEnrolmentViewModel>();

                // Retrieve event and category details
                foreach (var enrolment in enrolments)
                {
                    using var eventResponse =
                        await SendApiRequest(
                            client,
                            HttpMethod.Get,
                            $"api/events/{enrolment.RaceEventId}");

                    if (eventResponse.StatusCode ==
                        HttpStatusCode.Unauthorized)
                    {
                        HttpContext.Session.Remove(
                            "ApiAuthCookie");

                        return RedirectToAction(
                            "Login", "Account");
                    }

                    if (eventResponse.IsSuccessStatusCode)
                    {
                        var raceEvent = await eventResponse.Content
                            .ReadFromJsonAsync<
                                RaceEventViewModel>();

                        if (raceEvent != null)
                        {
                            enrolment.EventName = raceEvent.Name;
                            enrolment.EventDate = raceEvent.EventDate;
                            enrolment.Location = raceEvent.Location;
                        }
                    }

                    using var categoryResponse =
                        await SendApiRequest(
                            client,
                            HttpMethod.Get,
                            $"api/categories/{enrolment.RaceCategoryId}");

                    if (categoryResponse.StatusCode ==
                        HttpStatusCode.Unauthorized)
                    {
                        HttpContext.Session.Remove(
                            "ApiAuthCookie");

                        return RedirectToAction(
                            "Login", "Account");
                    }

                    if (categoryResponse.IsSuccessStatusCode)
                    {
                        var category = await categoryResponse.Content
                            .ReadFromJsonAsync<
                                RaceCategoryViewModel>();

                        if (category != null)
                        {
                            enrolment.CategoryName = category.Name;
                        }
                    }
                }

                return View(enrolments);
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(
                    new List<MyEnrolmentViewModel>());
            }
        }

        // GET: /Participant/MyResults
        // Display results belonging to the logged-in Participant
        [HttpGet]
        public async Task<IActionResult> MyResults()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                // Retrieve the Participant's race results
                using var response =
                    await SendApiRequest(
                        client,
                        HttpMethod.Get,
                        "api/results/my");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load your race results.";

                    return View(
                        new List<MyRaceResultViewModel>());
                }

                var results = await response.Content
                    .ReadFromJsonAsync<
                        List<MyRaceResultViewModel>>()
                    ?? new List<MyRaceResultViewModel>();

                // Load readable event and category information
                foreach (var result in results)
                {
                    using var eventResponse =
                        await SendApiRequest(
                            client,
                            HttpMethod.Get,
                            $"api/events/{result.RaceEventId}");

                    if (eventResponse.StatusCode ==
                        HttpStatusCode.Unauthorized)
                    {
                        HttpContext.Session.Remove(
                            "ApiAuthCookie");

                        return RedirectToAction(
                            "Login", "Account");
                    }

                    if (eventResponse.IsSuccessStatusCode)
                    {
                        var raceEvent = await eventResponse.Content
                            .ReadFromJsonAsync<
                                RaceEventViewModel>();

                        if (raceEvent != null)
                        {
                            result.EventName = raceEvent.Name;
                            result.EventDate = raceEvent.EventDate;
                        }
                    }

                    using var categoryResponse =
                        await SendApiRequest(
                            client,
                            HttpMethod.Get,
                            $"api/categories/{result.RaceCategoryId}");

                    if (categoryResponse.StatusCode ==
                        HttpStatusCode.Unauthorized)
                    {
                        HttpContext.Session.Remove(
                            "ApiAuthCookie");

                        return RedirectToAction(
                            "Login", "Account");
                    }

                    if (categoryResponse.IsSuccessStatusCode)
                    {
                        var category = await categoryResponse.Content
                            .ReadFromJsonAsync<
                                RaceCategoryViewModel>();

                        if (category != null)
                        {
                            result.CategoryName = category.Name;
                        }
                    }
                }

                return View(results);
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(
                    new List<MyRaceResultViewModel>());
            }
        }


        // GET: /Participant/EditProfile
        // Load the Participant's existing information.
        [HttpGet]
        public async Task<IActionResult> EditProfile()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    "api/auth/me");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToAction("Login", "Account");

                if (!response.IsSuccessStatusCode)
                {
                    TempData["Error"] = "Unable to load your profile.";
                    return RedirectToAction(nameof(MyProfile));
                }

                var profile = await response.Content
                    .ReadFromJsonAsync<MyProfileViewModel>();

                if (profile == null)
                    return RedirectToAction(nameof(MyProfile));

                return View(new EditProfileViewModel
                {
                    FullName = profile.FullName,
                    Email = profile.Email
                });
            }
            catch (HttpRequestException)
            {
                TempData["Error"] = "Cannot connect to RaceDay API.";
                return RedirectToAction(nameof(MyProfile));
            }
        }

        // POST: /Participant/EditProfile
        // Save the Participant's updated information.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditProfile(
            EditProfileViewModel model)
        {
            if (!ModelState.IsValid)
                return View(model);

            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Put,
                    "api/auth/me",
                    new
                    {
                        model.FullName,
                        model.Email
                    });

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return RedirectToAction("Login", "Account");

                if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    ModelState.AddModelError(
                        nameof(model.Email),
                        "This email address is already registered.");

                    return View(model);
                }

                if (!response.IsSuccessStatusCode)
                {
                    ModelState.AddModelError(
                        "",
                        "Unable to update your profile.");

                    return View(model);
                }

                TempData["Success"] =
                    "Your profile has been updated successfully!";

                return RedirectToAction(nameof(MyProfile));
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Cannot connect to RaceDay API.");

                return View(model);
            }
        }


        // GET: /Participant/MyProfile
        // Display the logged-in Participant's account information
        [HttpGet]
        public async Task<IActionResult> MyProfile()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return RedirectToAction("Login", "Account");

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response =
                    await SendApiRequest(
                        client,
                        HttpMethod.Get,
                        "api/auth/me");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    HttpContext.Session.Remove(
                        "ApiAuthCookie");

                    return RedirectToAction("Login", "Account");
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load your profile.";

                    return View(new MyProfileViewModel());
                }

                var profile = await response.Content
                    .ReadFromJsonAsync<MyProfileViewModel>();

                if (profile == null)
                {
                    ViewBag.ErrorMessage =
                        "Your profile information is unavailable.";

                    return View(new MyProfileViewModel());
                }

                return View(profile);
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(new MyProfileViewModel());
            }
        }
    }

    // Event data returned by RaceDay.API
    public class RaceEventViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = "";

        public string Description { get; set; } = "";

        public DateTime EventDate { get; set; }

        public string Location { get; set; } = "";

        public decimal DistanceKm { get; set; }

        public string EventType { get; set; } = "";
    }
}
