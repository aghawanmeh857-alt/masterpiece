using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Masterpice
{
    public class OllamaService
    {
        // Changing the context window between chat and resume analysis reloads the local model.
        public const int ContextSize = 8192;

        private const string Model = "qwen3:4b";
        // Loading the model takes several seconds, so it stays in memory between questions.
        private const string KeepAlive = "30m";

        private static readonly JsonSerializerOptions RequestJsonOptions = new(JsonSerializerDefaults.Web)
        {
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };

        private readonly HttpClient _httpClient;

        public OllamaService(HttpClient httpClient)
        {
            _httpClient = httpClient;
        }

        // Loads the model without asking it anything.
        public async Task WarmAsync(CancellationToken cancellation = default)
        {
            var request = new { model = Model, keep_alive = KeepAlive, options = new { num_ctx = ContextSize } };
            using var response = await _httpClient.PostAsJsonAsync("api/generate", request, RequestJsonOptions, cancellation);
            response.EnsureSuccessStatusCode();
        }

        public async Task<string> AskAsync(string question, object? format = null,
            CancellationToken cancellation = default, string? instructions = null, object? options = null)
        {
            var messages = new List<object>();
            if (instructions != null) messages.Add(new { role = "system", content = instructions });
            messages.Add(new { role = "user", content = question });

            var request = new
            {
                model = Model,
                keep_alive = KeepAlive,
                stream = false,
                think = false,
                format,
                options = options ?? new { num_ctx = ContextSize },
                messages
            };

            using var response = await _httpClient.PostAsJsonAsync("api/chat", request, RequestJsonOptions, cancellation);
            response.EnsureSuccessStatusCode();

            var result = await response.Content.ReadFromJsonAsync<JsonElement>(cancellationToken: cancellation);
            if (result.ValueKind != JsonValueKind.Object || !result.TryGetProperty("message", out var message) ||
                message.ValueKind != JsonValueKind.Object || !message.TryGetProperty("content", out var content) ||
                content.ValueKind != JsonValueKind.String)
                throw new JsonException("Ollama response is missing message content.");

            return content.GetString() ?? "";
        }
    }
}
