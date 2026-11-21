
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RaceDay.MVC.Models;
using System.Globalization;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;

namespace RaceDay.MVC.Controllers
{
    // Only Organisers can access this controller.
    [Authorize(Roles = "Organiser")]
    public class OrganiserController : Controller
    {
        private readonly IHttpClientFactory _clientFactory;

        public OrganiserController(
            IHttpClientFactory clientFactory)
        {
            _clientFactory = clientFactory;
        }

        // GET: /Organiser
        // Display the Organiser Dashboard.
        [HttpGet]
        public IActionResult Index()
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            ViewBag.OrganiserId = userId;

            return View();
        }

        // Retrieve the API authentication cookie.
        private string? GetApiCookie()
        {
            return HttpContext.Session.GetString(
                "ApiAuthCookie");
        }

        // Redirect to login if the API session expires.
        private IActionResult ApiLoginExpired()
        {
            HttpContext.Session.Remove("ApiAuthCookie");

            return RedirectToAction(
                "Login",
                "Account");
        }

        // Send an authenticated request to RaceDay.API.
        private async Task<HttpResponseMessage> SendApiRequest(
            HttpClient client,
            HttpMethod method,
            string url,
            object? data = null)
        {
            using var request = new HttpRequestMessage(
                method,
                url);

            var apiCookie = GetApiCookie();

            if (!string.IsNullOrWhiteSpace(apiCookie))
            {
                request.Headers.TryAddWithoutValidation(
                    "Cookie",
                    apiCookie);
            }

            if (data != null)
            {
                request.Content = JsonContent.Create(data);
            }

            return await client.SendAsync(request);
        }

        // Check whether an event belongs to this Organiser.
        private bool OwnsEvent(
            OrganiserEventViewModel raceEvent)
        {
            var userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            return int.TryParse(userId, out int organiserId)
                && raceEvent.OrganiserId == organiserId;
        }

        // =====================================================
        // EVENT MANAGEMENT
        // =====================================================

        // GET: /Organiser/Events
        [HttpGet]
        public async Task<IActionResult> Events()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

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
                    return ApiLoginExpired();
                }

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load racing events.";

                    return View(
                        new List<OrganiserEventViewModel>());
                }

                var events = await response.Content
                    .ReadFromJsonAsync<
                        List<OrganiserEventViewModel>>();

                return View(
                    events ?? new List<OrganiserEventViewModel>());
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(
                    new List<OrganiserEventViewModel>());
            }
        }

        // GET: /Organiser/CreateEvent
        [HttpGet]
        public IActionResult CreateEvent()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

            return View(new CreateEventViewModel
            {
                EventDate = DateTime.Today.AddDays(1)
            });
        }

        // POST: /Organiser/CreateEvent
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateEvent(
            CreateEventViewModel model)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.EventDate <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.EventDate),
                    "Event date must be in the future.");

                return View(model);
            }

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            var eventData = new
            {
                Name = model.Name,
                Description = model.Description,
                EventDate = model.EventDate,
                Location = model.Location,
                DistanceKm = model.DistanceKm,
                EventType = model.EventType
            };

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Post,
                    "api/events",
                    eventData);

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    return ApiLoginExpired();
                }

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Racing event created successfully!";

                    return RedirectToAction(
                        nameof(Events));
                }

                if (response.StatusCode ==
                    HttpStatusCode.BadRequest)
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid event details. Check the " +
                        "date, distance and event type.");
                }
                else if (response.StatusCode ==
                         HttpStatusCode.Forbidden)
                {
                    ModelState.AddModelError(
                        "",
                        "You do not have permission to create events.");
                }
                else
                {
                    ModelState.AddModelError(
                        "",
                        "Unable to create the racing event.");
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

        // GET: /Organiser/EditEvent/5
        [HttpGet]
        public async Task<IActionResult> EditEvent(int id)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/events/{id}");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    return ApiLoginExpired();
                }

                if (response.StatusCode ==
                    HttpStatusCode.NotFound)
                {
                    return NotFound();
                }

                if (!response.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load the event.";

                    return RedirectToAction(
                        nameof(Events));
                }

                var raceEvent = await response.Content
                    .ReadFromJsonAsync<
                        OrganiserEventViewModel>();

                if (raceEvent == null)
                {
                    return NotFound();
                }

                if (!OwnsEvent(raceEvent))
                {
                    return Forbid();
                }

                var model = new EditEventViewModel
                {
                    Id = raceEvent.Id,
                    Name = raceEvent.Name,
                    Description = raceEvent.Description,
                    EventDate = raceEvent.EventDate,
                    Location = raceEvent.Location,
                    DistanceKm = raceEvent.DistanceKm,
                    EventType = raceEvent.EventType
                };

                return View(model);
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";

                return RedirectToAction(
                    nameof(Events));
            }
        }

        // POST: /Organiser/EditEvent/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditEvent(
            int id,
            EditEventViewModel model)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

            if (id != model.Id)
            {
                return BadRequest();
            }

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            if (model.EventDate <= DateTime.Now)
            {
                ModelState.AddModelError(
                    nameof(model.EventDate),
                    "Event date must be in the future.");

                return View(model);
            }

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            var eventData = new
            {
                Name = model.Name,
                Description = model.Description,
                EventDate = model.EventDate,
                Location = model.Location,
                DistanceKm = model.DistanceKm,
                EventType = model.EventType
            };

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Put,
                    $"api/events/{id}",
                    eventData);

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    return ApiLoginExpired();
                }

                if (response.StatusCode ==
                    HttpStatusCode.Forbidden)
                {
                    return Forbid();
                }

                if (response.StatusCode ==
                    HttpStatusCode.NotFound)
                {
                    return NotFound();
                }

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Racing event updated successfully!";

                    return RedirectToAction(
                        nameof(Events));
                }

                if (response.StatusCode ==
                    HttpStatusCode.BadRequest)
                {
                    ModelState.AddModelError(
                        "",
                        "Invalid event details. Check the " +
                        "date, distance and event type.");
                }
                else
                {
                    ModelState.AddModelError(
                        "",
                        "Unable to update the racing event.");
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

        // POST: /Organiser/DeleteEvent/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteEvent(int id)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
            {
                return ApiLoginExpired();
            }

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Delete,
                    $"api/events/{id}");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                {
                    return ApiLoginExpired();
                }

                if (response.StatusCode ==
                    HttpStatusCode.Forbidden)
                {
                    return Forbid();
                }

                if (response.StatusCode ==
                    HttpStatusCode.NotFound)
                {
                    TempData["ErrorMessage"] =
                        "Racing event not found.";
                }
                else if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Racing event deleted successfully!";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        "Unable to delete the event. " +
                        "It may have existing enrolments.";
                }
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";
            }

            return RedirectToAction(
                nameof(Events));
        }


        // POST: /Organiser/UploadEventBanner
        // Send an event banner from MVC to RaceDay.API.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> UploadEventBanner(
            int eventId, IFormFile image)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (eventId <= 0)
                return BadRequest();

            if (image == null || image.Length == 0)
            {
                TempData["ErrorMessage"] =
                    "Please select an image.";

                return RedirectToAction(nameof(Events));
            }

            if (image.Length > 5 * 1024 * 1024)
            {
                TempData["ErrorMessage"] =
                    "The image must be smaller than 5 MB.";

                return RedirectToAction(nameof(Events));
            }

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var form = new MultipartFormDataContent();

                using var stream = image.OpenReadStream();

                using var imageContent =
                    new StreamContent(stream);

                imageContent.Headers.ContentType =
                    new System.Net.Http.Headers.MediaTypeHeaderValue(
                        image.ContentType);

                form.Add(
                    imageContent,
                    "image",
                    image.FileName);

                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    $"api/events/{eventId}/banner");

                request.Content = form;

                // Forward the Organiser's API login cookie.
                request.Headers.TryAddWithoutValidation(
                    "Cookie",
                    GetApiCookie());

                using var response =
                    await client.SendAsync(request);

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode ==
                    HttpStatusCode.Forbidden)
                    return Forbid();

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Event banner uploaded successfully!";
                }

                else
                {
                    string apiError = await response.Content.ReadAsStringAsync();

                    TempData["ErrorMessage"] =
                        $"Upload failed ({(int)response.StatusCode}): {apiError}";
                }

            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";
            }

            return RedirectToAction(nameof(Events));
        }


        // GET: /Organiser/EventBanner/1002
        // Retrieve an event banner through RaceDay.API.
        [HttpGet]
        public async Task<IActionResult> EventBanner(int id)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return Unauthorized();

            if (id <= 0)
                return BadRequest();

            var client = _clientFactory.CreateClient(
                "RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/events/{id}/banner");

                if (response.StatusCode ==
                    HttpStatusCode.Unauthorized)
                    return Unauthorized();

                if (response.StatusCode ==
                    HttpStatusCode.NotFound)
                    return NotFound();

                if (!response.IsSuccessStatusCode)
                    return StatusCode(502);

                // Read the image bytes returned by the API.
                var imageBytes = await response.Content
                    .ReadAsByteArrayAsync();

                var contentType = response.Content.Headers
                    .ContentType?.MediaType ?? "image/jpeg";

                // Send the image to the browser.
                return File(imageBytes, contentType);
            }
            catch (HttpRequestException)
            {
                return StatusCode(502);
            }
        }



        // =====================================================
        // RACE CATEGORY MANAGEMENT
        // =====================================================

        // GET: /Organiser/RaceCategories
        [HttpGet]
        public async Task<IActionResult> RaceCategories()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client, HttpMethod.Get, "api/events");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage = "Unable to load your events.";
                    return View(new List<OrganiserEventViewModel>());
                }

                var events = await response.Content.ReadFromJsonAsync<
                    List<OrganiserEventViewModel>>() ?? new();

                return View(events.Where(OwnsEvent).ToList());
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage = "Cannot connect to RaceDay API.";
                return View(new List<OrganiserEventViewModel>());
            }
        }

        // GET: /Organiser/EventCategories?eventId=5
        [HttpGet]
        public async Task<IActionResult> EventCategories(int eventId)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var eventResponse = await SendApiRequest(
                    client, HttpMethod.Get, $"api/events/{eventId}");

                if (eventResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (eventResponse.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (!eventResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Unable to load the event.";
                    return RedirectToAction(nameof(RaceCategories));
                }

                var raceEvent = await eventResponse.Content.ReadFromJsonAsync<
                    OrganiserEventViewModel>();

                if (raceEvent == null)
                    return NotFound();

                if (!OwnsEvent(raceEvent))
                    return Forbid();

                using var categoryResponse = await SendApiRequest(
                    client, HttpMethod.Get, $"api/categories/event/{eventId}");

                if (categoryResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!categoryResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Unable to load categories.";
                    return RedirectToAction(nameof(RaceCategories));
                }

                var categories = await categoryResponse.Content.ReadFromJsonAsync<
                    List<OrganiserCategoryViewModel>>() ?? new();

                return View(new EventCategoriesViewModel
                {
                    RaceEventId = raceEvent.Id,
                    EventName = raceEvent.Name,
                    Categories = categories,
                    NewCategory = new CategoryFormViewModel
                    {
                        RaceEventId = raceEvent.Id
                    }
                });
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] = "Cannot connect to RaceDay API.";
                return RedirectToAction(nameof(RaceCategories));
            }
        }

        // POST: /Organiser/CreateCategory
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateCategory(
            CategoryFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] = "Enter a valid category name.";

                return RedirectToAction(nameof(EventCategories),
                    new { eventId = model.RaceEventId });
            }

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Post,
                    "api/categories",
                    new { model.RaceEventId, model.Name });

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                TempData[
                    response.IsSuccessStatusCode
                        ? "SuccessMessage"
                        : "ErrorMessage"
                ] = response.IsSuccessStatusCode
                    ? "Category created successfully!"
                    : response.StatusCode == HttpStatusCode.Conflict
                        ? "A category with that name already exists."
                        : "Unable to create category. Check the name and event.";
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] = "Cannot connect to RaceDay API.";
            }

            return RedirectToAction(nameof(EventCategories),
                new { eventId = model.RaceEventId });
        }

        // GET: /Organiser/EditCategory/5
        [HttpGet]
        public async Task<IActionResult> EditCategory(int id)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client, HttpMethod.Get, $"api/categories/{id}");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (!response.IsSuccessStatusCode)
                    return RedirectToAction(nameof(RaceCategories));

                var category = await response.Content.ReadFromJsonAsync<
                    OrganiserCategoryViewModel>();

                if (category == null)
                    return NotFound();

                // Verify ownership before showing the edit form.
                using var eventResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/events/{category.RaceEventId}");

                if (eventResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!eventResponse.IsSuccessStatusCode)
                    return NotFound();

                var raceEvent = await eventResponse.Content.ReadFromJsonAsync<
                    OrganiserEventViewModel>();

                if (raceEvent == null)
                    return NotFound();

                if (!OwnsEvent(raceEvent))
                    return Forbid();

                return View(new CategoryFormViewModel
                {
                    Id = category.Id,
                    RaceEventId = category.RaceEventId,
                    Name = category.Name
                });
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] = "Cannot connect to RaceDay API.";
                return RedirectToAction(nameof(RaceCategories));
            }
        }

        // POST: /Organiser/EditCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> EditCategory(
            int id,
            CategoryFormViewModel model)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (id != model.Id)
                return BadRequest();

            if (!ModelState.IsValid)
                return View(model);

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Put,
                    $"api/categories/{id}",
                    new { model.RaceEventId, model.Name });

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (response.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Category updated successfully!";

                    return RedirectToAction(nameof(EventCategories),
                        new { eventId = model.RaceEventId });
                }

                ModelState.AddModelError(
                    "",
                    response.StatusCode == HttpStatusCode.Conflict
                        ? "A category with that name already exists."
                        : "Unable to update category.");
            }
            catch (HttpRequestException)
            {
                ModelState.AddModelError(
                    "",
                    "Cannot connect to RaceDay API.");
            }

            return View(model);
        }

        // POST: /Organiser/DeleteCategory/5
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DeleteCategory(
            int id,
            int eventId)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Delete,
                    $"api/categories/{id}");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                TempData[
                    response.IsSuccessStatusCode
                        ? "SuccessMessage"
                        : "ErrorMessage"
                ] = response.IsSuccessStatusCode
                    ? "Category deleted successfully!"
                    : response.StatusCode == HttpStatusCode.Conflict
                        ? "Cannot delete a category that has enrolments."
                        : "Unable to delete category.";
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] = "Cannot connect to RaceDay API.";
            }

            return RedirectToAction(
                nameof(EventCategories),
                new { eventId });
        }

        // =====================================================
        // ORGANISER ENROLMENTS
        // =====================================================

        // GET: /Organiser/OrganiserEnrolments
        [HttpGet]
        public async Task<IActionResult> OrganiserEnrolments()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client, HttpMethod.Get, "api/events");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage = "Unable to load your events.";
                    return View(new List<OrganiserEventViewModel>());
                }

                var events = await response.Content.ReadFromJsonAsync<
                    List<OrganiserEventViewModel>>() ?? new();

                return View(events.Where(OwnsEvent).ToList());
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage = "Cannot connect to RaceDay API.";
                return View(new List<OrganiserEventViewModel>());
            }
        }

        // GET: /Organiser/EventEnrolments?eventId=1002
        [HttpGet]
        public async Task<IActionResult> EventEnrolments(int eventId)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (eventId <= 0)
                return BadRequest();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                // Verify that the Organiser owns this event.
                using var eventResponse = await SendApiRequest(
                    client, HttpMethod.Get, $"api/events/{eventId}");

                if (eventResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (eventResponse.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (!eventResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Unable to load the event.";
                    return RedirectToAction(nameof(OrganiserEnrolments));
                }

                var raceEvent = await eventResponse.Content.ReadFromJsonAsync<
                    OrganiserEventViewModel>();

                if (raceEvent == null)
                    return NotFound();

                if (!OwnsEvent(raceEvent))
                    return Forbid();

                // Load enrolments.
                using var enrolmentResponse = await SendApiRequest(
                    client, HttpMethod.Get,
                    $"api/enrolments/event/{eventId}");

                if (enrolmentResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (enrolmentResponse.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (!enrolmentResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] = "Unable to load enrolments.";
                    return RedirectToAction(nameof(OrganiserEnrolments));
                }

                var enrolments = await enrolmentResponse.Content.ReadFromJsonAsync<
                    List<OrganiserEnrolmentViewModel>>() ?? new();

                // Load category names.
                using var categoryResponse = await SendApiRequest(
                    client, HttpMethod.Get,
                    $"api/categories/event/{eventId}");

                if (categoryResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!categoryResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load race categories.";

                    return RedirectToAction(nameof(OrganiserEnrolments));
                }

                var categories = await categoryResponse.Content.ReadFromJsonAsync<
                    List<OrganiserCategoryViewModel>>() ?? new();

                var categoryNames = categories.ToDictionary(
                    c => c.Id,
                    c => c.Name);

                foreach (var enrolment in enrolments)
                {
                    enrolment.CategoryName = categoryNames.TryGetValue(
                        enrolment.RaceCategoryId,
                        out var categoryName)
                        ? categoryName
                        : "Unknown category";
                }

                return View(new EventEnrolmentsViewModel
                {
                    RaceEventId = raceEvent.Id,
                    EventName = raceEvent.Name,
                    Enrolments = enrolments
                        .OrderByDescending(e => e.EnrolledAt)
                        .ToList()
                });
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";

                return RedirectToAction(nameof(OrganiserEnrolments));
            }
        }

        // =====================================================
        // ORGANISER RACE RESULTS - NEW
        // =====================================================

        // GET: /Organiser/OrganiserResults
        // Display only events owned by the logged-in Organiser.
        [HttpGet]
        public async Task<IActionResult> OrganiserResults()
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    "api/events");

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!response.IsSuccessStatusCode)
                {
                    ViewBag.ErrorMessage =
                        "Unable to load your racing events.";

                    return View(
                        new List<OrganiserEventViewModel>());
                }

                var events = await response.Content.ReadFromJsonAsync<
                    List<OrganiserEventViewModel>>() ?? new();

                return View(events.Where(OwnsEvent).ToList());
            }
            catch (HttpRequestException)
            {
                ViewBag.ErrorMessage =
                    "Cannot connect to RaceDay API.";

                return View(
                    new List<OrganiserEventViewModel>());
            }
        }

        // GET: /Organiser/EventResults?eventId=1002
        // Display results and eligible enrolments for an event.
        [HttpGet]
        public async Task<IActionResult> EventResults(int eventId)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (eventId <= 0)
                return BadRequest();

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                // Step 1: Load the event.
                using var eventResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/events/{eventId}");

                if (eventResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (eventResponse.StatusCode == HttpStatusCode.NotFound)
                    return NotFound();

                if (!eventResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load the selected event.";

                    return RedirectToAction(nameof(OrganiserResults));
                }

                var raceEvent = await eventResponse.Content.ReadFromJsonAsync<
                    OrganiserEventViewModel>();

                if (raceEvent == null)
                    return NotFound();

                // Prevent access to another Organiser's event.
                if (!OwnsEvent(raceEvent))
                    return Forbid();

                // Step 2: Load existing race results.
                using var resultsResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/results/event/{eventId}");

                if (resultsResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (resultsResponse.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (!resultsResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load race results.";

                    return RedirectToAction(nameof(OrganiserResults));
                }

                var results = await resultsResponse.Content.ReadFromJsonAsync<
                    List<OrganiserResultViewModel>>() ?? new();

                // Step 3: Load the registered participants.
                using var enrolmentsResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/enrolments/event/{eventId}");

                if (enrolmentsResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (enrolmentsResponse.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (!enrolmentsResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load registered participants.";

                    return RedirectToAction(nameof(OrganiserResults));
                }

                var enrolments = await enrolmentsResponse.Content.ReadFromJsonAsync<
                    List<OrganiserEnrolmentViewModel>>() ?? new();

                // Step 4: Load category names.
                using var categoriesResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/categories/event/{eventId}");

                if (categoriesResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (!categoriesResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to load race categories.";

                    return RedirectToAction(nameof(OrganiserResults));
                }

                var categories = await categoriesResponse.Content.ReadFromJsonAsync<
                    List<OrganiserCategoryViewModel>>() ?? new();

                var categoryNames = categories.ToDictionary(
                    c => c.Id,
                    c => c.Name);

                foreach (var result in results)
                {
                    result.CategoryName = categoryNames.TryGetValue(
                        result.RaceCategoryId,
                        out var name)
                        ? name
                        : "Unknown category";
                }

                foreach (var enrolment in enrolments)
                {
                    enrolment.CategoryName = categoryNames.TryGetValue(
                        enrolment.RaceCategoryId,
                        out var name)
                        ? name
                        : "Unknown category";
                }

                // Step 5: Exclude participants who already have results.
                var completedEnrolmentIds = results
                    .Select(r => r.EnrolmentId)
                    .ToHashSet();

                var eligibleEnrolments = enrolments
                    .Where(e => !completedEnrolmentIds.Contains(e.Id))
                    .OrderBy(e => e.ParticipantId)
                    .ToList();

                // Step 6: Prepare the page.
                var model = new EventResultsViewModel
                {
                    RaceEventId = raceEvent.Id,
                    EventName = raceEvent.Name,

                    Results = results
                        .OrderBy(r => r.Position)
                        .ToList(),

                    Enrolments = eligibleEnrolments,

                    NewResult = new CreateResultViewModel
                    {
                        RaceEventId = raceEvent.Id
                    }
                };

                return View(model);
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";

                return RedirectToAction(nameof(OrganiserResults));
            }
        }

        // POST: /Organiser/CreateResult
        // Save a participant's finishing time and position.
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateResult(
            CreateResultViewModel model)
        {
            if (string.IsNullOrWhiteSpace(GetApiCookie()))
                return ApiLoginExpired();

            if (model.RaceEventId <= 0)
                return BadRequest();

            // Validate the submitted form.
            if (!ModelState.IsValid)
            {
                TempData["ErrorMessage"] =
                    "Enter a valid participant, finishing time and position.";

                return RedirectToAction(
                    nameof(EventResults),
                    new { eventId = model.RaceEventId });
            }

            // Convert the time text into a C# TimeSpan.
            // Example: 01:35:20 = 1 hour, 35 minutes, 20 seconds.
            if (!TimeSpan.TryParseExact(
                    model.FinishTime,
                    @"hh\:mm\:ss",
                    CultureInfo.InvariantCulture,
                    out var finishTime) ||
                finishTime <= TimeSpan.Zero)
            {
                TempData["ErrorMessage"] =
                    "Enter a positive finishing time in HH:mm:ss format.";

                return RedirectToAction(
                    nameof(EventResults),
                    new { eventId = model.RaceEventId });
            }

            var client = _clientFactory.CreateClient("RaceDayAPI");

            try
            {
                // Check the enrolment belongs to the selected event.
                using var enrolmentResponse = await SendApiRequest(
                    client,
                    HttpMethod.Get,
                    $"api/enrolments/{model.EnrolmentId}");

                if (enrolmentResponse.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (enrolmentResponse.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (enrolmentResponse.StatusCode == HttpStatusCode.NotFound)
                {
                    TempData["ErrorMessage"] =
                        "The selected enrolment was not found.";

                    return RedirectToAction(
                        nameof(EventResults),
                        new { eventId = model.RaceEventId });
                }

                if (!enrolmentResponse.IsSuccessStatusCode)
                {
                    TempData["ErrorMessage"] =
                        "Unable to verify the selected enrolment.";

                    return RedirectToAction(
                        nameof(EventResults),
                        new { eventId = model.RaceEventId });
                }

                var enrolment = await enrolmentResponse.Content
                    .ReadFromJsonAsync<OrganiserEnrolmentViewModel>();

                if (enrolment == null ||
                    enrolment.RaceEventId != model.RaceEventId)
                {
                    TempData["ErrorMessage"] =
                        "The enrolment does not belong to this event.";

                    return RedirectToAction(
                        nameof(EventResults),
                        new { eventId = model.RaceEventId });
                }

                // Send the result to RaceDay.API.
                var resultData = new
                {
                    EnrolmentId = model.EnrolmentId,
                    FinishTime = finishTime,
                    Position = model.Position
                };

                using var response = await SendApiRequest(
                    client,
                    HttpMethod.Post,
                    "api/results",
                    resultData);

                if (response.StatusCode == HttpStatusCode.Unauthorized)
                    return ApiLoginExpired();

                if (response.StatusCode == HttpStatusCode.Forbidden)
                    return Forbid();

                if (response.IsSuccessStatusCode)
                {
                    TempData["SuccessMessage"] =
                        "Race result recorded successfully!";
                }
                else if (response.StatusCode == HttpStatusCode.Conflict)
                {
                    TempData["ErrorMessage"] =
                        "A result already exists for this participant, " +
                        "or the finishing position is already taken.";
                }
                else if (response.StatusCode == HttpStatusCode.BadRequest)
                {
                    TempData["ErrorMessage"] =
                        "Invalid finishing time or position.";
                }
                else if (response.StatusCode == HttpStatusCode.NotFound)
                {
                    TempData["ErrorMessage"] =
                        "The selected enrolment no longer exists.";
                }
                else
                {
                    TempData["ErrorMessage"] =
                        "Unable to record the race result.";
                }
            }
            catch (HttpRequestException)
            {
                TempData["ErrorMessage"] =
                    "Cannot connect to RaceDay API.";
            }

            return RedirectToAction(
                nameof(EventResults),
                new { eventId = model.RaceEventId });
        }
    }
}
