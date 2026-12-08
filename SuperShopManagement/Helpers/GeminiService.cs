using System.Text;
using System.Text.Json.Nodes;

namespace SuperShopManagement.Helpers
{
    public class ChatTurn
    {
        public string Role { get; set; } = "user";
        public string Text { get; set; } = string.Empty;
    }

    public class GeminiService
    {
        private readonly HttpClient _http;
        private readonly IConfiguration _config;
        private readonly ILogger<GeminiService> _log;

        public GeminiService(HttpClient http, IConfiguration config, ILogger<GeminiService> log)
        {
            _http = http;
            _config = config;
            _log = log;
        }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(_config["Gemini:ApiKey"]);

        public async Task<string?> AskAsync(string systemText, List<ChatTurn> turns, CancellationToken ct = default)
        {
            var key = _config["Gemini:ApiKey"];
            var model = _config["Gemini:Model"];
            if (string.IsNullOrWhiteSpace(key)) return null;
            if (string.IsNullOrWhiteSpace(model)) model = "gemini-3.5-flash-lite";

            var contents = new JsonArray();
            foreach (var t in turns)
            {
                contents.Add(new JsonObject
                {
                    ["role"] = t.Role == "model" ? "model" : "user",
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = t.Text })
                });
            }

            var body = new JsonObject
            {
                ["systemInstruction"] = new JsonObject
                {
                    ["parts"] = new JsonArray(new JsonObject { ["text"] = systemText })
                },
                ["contents"] = contents,
                ["generationConfig"] = new JsonObject
                {
                    ["temperature"] = 0.3,
                    ["maxOutputTokens"] = 1024
                }
            };

            try
            {
                using var request = new HttpRequestMessage(
                    HttpMethod.Post,
                    "https://generativelanguage.googleapis.com/v1beta/models/" +
                    Uri.EscapeDataString(model) + ":generateContent");
                request.Headers.Add("x-goog-api-key", key);
                request.Content = new StringContent(
                    body.ToJsonString(), Encoding.UTF8, "application/json");

                using var response = await _http.SendAsync(request, ct);
                var json = await response.Content.ReadAsStringAsync(ct);

                if (!response.IsSuccessStatusCode)
                {
                    _log.LogWarning("Gemini error {Status}: {Body}", (int)response.StatusCode,
                        json.Length > 600 ? json[..600] : json);
                    return null;
                }

                var parts = JsonNode.Parse(json)?["candidates"]?[0]?["content"]?["parts"]?.AsArray();
                if (parts == null) return null;

                var answer = new StringBuilder();
                foreach (var part in parts)
                {
                    var text = part?["text"]?.GetValue<string>();
                    if (!string.IsNullOrEmpty(text)) answer.Append(text);
                }

                var result = answer.ToString().Trim();
                return result.Length == 0 ? null : result;
            }
            catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
            {
                _log.LogWarning(ex, "Gemini call failed");
                return null;
            }
        }
    }
}
