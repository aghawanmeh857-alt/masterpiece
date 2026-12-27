using Azure.Core;
using Microsoft.Extensions.Caching.Memory;
using System.Net.Http.Headers;
using System.Security;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace Masterpice;

public sealed class MurshidSpeech(IConfiguration settings, IMemoryCache cache,
    IHttpClientFactory clients, TokenCredential credential, ILogger<MurshidSpeech> logger)
{
    private readonly SemaphoreSlim gate = new(1);
    private readonly string resource = settings["Murshid:SpeechResourceId"]?.TrimEnd('/') ?? "";
    private const string Cooldown = "murshid:speech:unavailable";

    // Only server-authored phrases are eligible. Never accept client-supplied SSML or text.
    public string? Register(string? user, string phrase)
    {
        if (string.IsNullOrEmpty(user) || phrase.Length is 0 or > 500 || cache.TryGetValue(Cooldown, out _) ||
            !Regex.IsMatch(resource, @"^/subscriptions/[0-9a-f-]{36}/resourceGroups/[a-z0-9._()-]+/providers/Microsoft\.CognitiveServices/accounts/[a-z0-9-]+\z", RegexOptions.IgnoreCase))
            return null;
        var ticket = Guid.NewGuid().ToString("N");
        cache.Set($"speech:{user}:{ticket}", phrase, TimeSpan.FromMinutes(15));
        return ticket;
    }

    public async Task<byte[]?> ReadAsync(string? user, string ticket, CancellationToken stop)
    {
        if (!cache.TryGetValue($"speech:{user}:{ticket}", out string? phrase) || phrase == null) return null;
        var key = "murshid:audio:" + phrase;
        if (cache.TryGetValue(key, out byte[]? audio)) return audio;
        if (cache.TryGetValue(Cooldown, out _) || !await gate.WaitAsync(300, stop)) return null;
        try
        {
            if (cache.TryGetValue(key, out audio)) return audio;
            if (cache.TryGetValue(Cooldown, out _)) return null;
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(stop);
            timeout.CancelAfter(TimeSpan.FromSeconds(5));
            audio = await GenerateAsync(phrase, timeout.Token);
            if (audio != null) cache.Set(key, audio, TimeSpan.FromMinutes(15));
            return audio;
        }
        catch (Exception e) when (e is Azure.Identity.AuthenticationFailedException or Azure.RequestFailedException
            or HttpRequestException or OperationCanceledException or JsonException or InvalidOperationException or KeyNotFoundException)
        {
            if (!stop.IsCancellationRequested)
            {
                logger.LogWarning("Murshid voice unavailable ({Kind}). Using browser speech.", e.GetType().Name);
                cache.Set(Cooldown, true, TimeSpan.FromMinutes(1));
            }
            return null;
        }
        finally { gate.Release(); }
    }

    private async Task<byte[]?> GenerateAsync(string phrase, CancellationToken token)
    {
        using var client = clients.CreateClient("MurshidSpeech");
        var arm = await credential.GetTokenAsync(new TokenRequestContext(["https://management.azure.com/.default"]), token);
        using var check = new HttpRequestMessage(HttpMethod.Get,
            $"https://management.azure.com{resource}?api-version=2025-06-01");
        check.Headers.Authorization = new AuthenticationHeaderValue("Bearer", arm.Token);
        using var metadata = await client.SendAsync(check, token);
        metadata.EnsureSuccessStatusCode();
        var account = await metadata.Content.ReadFromJsonAsync<JsonElement>(token);
        var region = account.GetProperty("location").GetString() ?? "";
        if (!string.Equals(account.GetProperty("id").GetString(), resource, StringComparison.OrdinalIgnoreCase) ||
            account.GetProperty("kind").GetString() != "SpeechServices" ||
            account.GetProperty("sku").GetProperty("name").GetString() != "F0" ||
            !Regex.IsMatch(region, "^[a-z0-9]+$"))
        {
            cache.Set(Cooldown, true, TimeSpan.FromMinutes(5));
            return null;
        }

        var access = await credential.GetTokenAsync(new TokenRequestContext(["https://cognitiveservices.azure.com/.default"]), token);
        using var request = new HttpRequestMessage(HttpMethod.Post,
            $"https://{region}.tts.speech.microsoft.com/cognitiveservices/v1");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", $"aad#{resource}#{access.Token}");
        request.Headers.Add("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        request.Headers.UserAgent.ParseAdd("Saei-Murshid/1.0");
        var ssml = $"<speak version='1.0' xmlns='http://www.w3.org/2001/10/synthesis' xml:lang='ar-JO'><voice name='ar-JO-TaimNeural'>{SecurityElement.Escape(phrase)}</voice></speak>";
        request.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");
        using var response = await client.SendAsync(request, token);
        if ((int)response.StatusCode == 429)
        {
            cache.Set(Cooldown, true, TimeSpan.FromMinutes(5));
            return null;
        }
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadAsByteArrayAsync(token);
    }
}
