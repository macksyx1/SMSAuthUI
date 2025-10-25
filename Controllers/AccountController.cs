using CarwashWebApp.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text;
using System.Text.Json;

namespace CarwashWebApp.Controllers
{
    public class AccountController : Controller
    {
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly IConfiguration _config;

        public AccountController(IHttpClientFactory httpClientFactory, IConfiguration config)
        {
            _httpClientFactory = httpClientFactory;
            _config = config;
        }

        [HttpGet]
        public IActionResult Login()
        {
            return View();
        }

        [HttpPost]
        public async Task<IActionResult> SendCode(SendCodeRequest request)
        {
            var client = _httpClientFactory.CreateClient();
            var apiUrl = $"{_config["VerifyApi:BaseUrl"]}/send";

            var content = new StringContent(JsonSerializer.Serialize(request.PhoneNumber), Encoding.UTF8, "application/json");
            var response = await client.PostAsync(apiUrl, content);

            if (response.IsSuccessStatusCode)
            {
                TempData["PhoneNumber"] = request.PhoneNumber;
                return RedirectToAction("Verify");
            }

            ViewBag.Error = "Failed to send verification code. Please try again.";
            return View("Login");
        }

        [HttpGet]
        public IActionResult Verify()
        {
            var phone = TempData["PhoneNumber"]?.ToString();
            if (string.IsNullOrEmpty(phone))
                return RedirectToAction("Login");

            TempData.Keep("PhoneNumber");
            return View(new VerifyCodeRequest { PhoneNumber = phone });
        }

        [HttpPost]
        public async Task<IActionResult> Verify(VerifyCodeRequest request)
        {
            var client = _httpClientFactory.CreateClient();
            var apiUrl = $"{_config["VerifyApi:BaseUrl"]}/check";

            var content = new StringContent(JsonSerializer.Serialize(request), Encoding.UTF8, "application/json");
            var response = await client.PostAsync(apiUrl, content);

            if (response.IsSuccessStatusCode)
            {
                var json = await response.Content.ReadAsStringAsync();
                if (json.Contains("approved"))
                {
                    // ✅ Verified successfully
                    return RedirectToAction("Dashboard");
                }
            }

            ViewBag.Error = "Invalid or expired code. Please try again.";
            return View(request);
        }

        [HttpGet]
        public IActionResult Dashboard()
        {
            return View();
        }
    }
}
