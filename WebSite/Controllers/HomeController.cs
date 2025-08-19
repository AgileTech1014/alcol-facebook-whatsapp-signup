using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using System.Net.Http;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;
using System.Diagnostics;
using WebSite.Models;

namespace WebSite.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly IConfiguration _config;
        private readonly IHttpClientFactory _http;

        public HomeController(ILogger<HomeController> logger, IConfiguration config, IHttpClientFactory http)
        {
            _logger = logger;
            _config = config;
            _http = http;
        }

        public IActionResult Index()
        {
            return View();
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }

        [HttpPost("/api/access-token")]
        public async Task<IActionResult> ExchangeAccessToken([FromBody] AccessTokenRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.Code))
            {
                return BadRequest(new { error = "Missing OAuth Code" });
            }

            var appId = _config["Facebook:AppId"];
            var appSecret = _config["Facebook:AppSecret"];

            var httpClient = _http.CreateClient();

            var body = new
            {
                client_id = appId,
                client_secret = appSecret,
                code = model.Code,
            };

            var requestJson = JsonSerializer.Serialize(body);
            var content = new StringContent(requestJson, System.Text.Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync("https://graph.facebook.com/v22.0/oauth/access_token", content);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("Token exchange failed: " + json);
                return BadRequest(new { error = "Token exchange failed", details = json });
            }

            Console.WriteLine($"Access Token Exchanged: {json}");

            return Content(json, "application/json");
        }

        [HttpPost("/api/business-info")]
        public async Task<IActionResult> GetBusinessInfo([FromBody] BusinessInfoRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.AccessToken) || string.IsNullOrWhiteSpace(model.WabaId))
            {
                return BadRequest(new { error = "Missing access_token or waba_id" });
            }

            var httpClient = _http.CreateClient();

            var url = $"https://graph.facebook.com/v22.0/{model.WabaId}" +
                    $"?fields=id,name,currency,owner_business_info" +
                    $"&access_token={model.AccessToken}";

            var response = await httpClient.GetAsync(url);

            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("Business Info fetch failed: " + json);
                return BadRequest(new { error = "Failed to fetch business info", details = json });
            }

            Console.WriteLine("Business Info fetched for WABA ID:", model.WabaId);

            return Content(json, "application/json");
        }

        [HttpPost("/api/phone-numbers")]
        public async Task<IActionResult> GetPhoneNumbers([FromBody] PhoneNumbersRequest model)
        {
            if (string.IsNullOrWhiteSpace(model.AccessToken) || string.IsNullOrWhiteSpace(model.WabaId))
            {
                return BadRequest(new { error = "Missing access_token or waba_id" });
            }

            var httpClient = _http.CreateClient();

            var url = $"https://graph.facebook.com/v22.0/{model.WabaId}/phone_numbers" +
                    "?fields=id,cc,country_dial_code,display_phone_number,verified_name,status," +
                    "quality_rating,search_visibility,platform_type,code_verification_status" +
                    $"&access_token={model.AccessToken}";

            var response = await httpClient.GetAsync(url);
            var json = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine("Phone Numbers fetch failed: " + json);
                return BadRequest(new { error = "Failed to fetch phone numbers", details = json });
            }

            Console.WriteLine("Phone Numbers fetched for WABA ID:", model.WabaId);
            
            return Content(json, "application/json");
        }

        public class AccessTokenRequest
        {
            [JsonPropertyName("code")]
            public string Code { get; set; } = string.Empty;
        }

        public class BusinessInfoRequest
        {
            [JsonPropertyName("access_token")]
            public string AccessToken { get; set; } = string.Empty;

            [JsonPropertyName("waba_id")]
            public string WabaId { get; set; } = string.Empty;
        }

        public class PhoneNumbersRequest
        {
            [JsonPropertyName("access_token")]
            public string AccessToken { get; set; } = string.Empty;

            [JsonPropertyName("waba_id")]
            public string WabaId { get; set; } = string.Empty;
        }
    }
}
