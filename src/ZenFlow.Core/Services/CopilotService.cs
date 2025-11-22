using System;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Diagnostics;
using System.IO;

namespace ZenFlow.Core.Services;

public class CopilotService
{
    private const string ClientId = "Iv1.b507a08c87ecfe98"; // VS Code Client ID
    private const string TokenUrl = "https://github.com/login/oauth/access_token";
    private const string DeviceCodeUrl = "https://github.com/login/device/code";
    private const string CopilotTokenUrl = "https://api.github.com/copilot_internal/v2/token";
    private const string ChatUrl = "https://api.githubcopilot.com/chat/completions";
    private const string UserAgent = "ZenFlow/1.0";

    private string? _accessToken;
    private string? _copilotToken;
    private readonly HttpClient _httpClient;
    private const string TokenFile = "copilot_token.json";

    public bool IsLoggedIn => !string.IsNullOrEmpty(_accessToken);

    public CopilotService()
    {
        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.UserAgent.ParseAdd(UserAgent);
        LoadToken();
    }

    private void LoadToken()
    {
        try
        {
            if (File.Exists(TokenFile))
            {
                var json = File.ReadAllText(TokenFile);
                using var doc = JsonDocument.Parse(json);
                if (doc.RootElement.TryGetProperty("access_token", out var tokenElement))
                {
                    _accessToken = tokenElement.GetString();
                }
            }
        }
        catch { /* Ignore errors */ }
    }

    private void SaveToken(string token)
    {
        try
        {
            var json = JsonSerializer.Serialize(new { access_token = token });
            File.WriteAllText(TokenFile, json);
            _accessToken = token;
        }
        catch { /* Ignore errors */ }
    }

    public async Task<string> StartDeviceFlowAsync(Action<string, string> displayCodeCallback)
    {
        try
        {
            // 1. Request device code
            var request = new HttpRequestMessage(HttpMethod.Post, DeviceCodeUrl);
            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
            var content = new StringContent(JsonSerializer.Serialize(new { client_id = ClientId, scope = "read:user" }), Encoding.UTF8, "application/json");
            request.Content = content;

            var response = await _httpClient.SendAsync(request);
            response.EnsureSuccessStatusCode();
            
            var respJson = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(respJson);
            var root = doc.RootElement;

            var deviceCode = root.GetProperty("device_code").GetString();
            var userCode = root.GetProperty("user_code").GetString();
            var verificationUri = root.GetProperty("verification_uri").GetString();
            var interval = root.GetProperty("interval").GetInt32();
            var expiresIn = root.GetProperty("expires_in").GetInt32();

            displayCodeCallback(userCode!, verificationUri!);

            // Open Browser
            try
            {
                Process.Start(new ProcessStartInfo(verificationUri!) { UseShellExecute = true });
            }
            catch { /* Ignore */ }

            // 2. Poll
            var startTime = DateTime.Now;
            while ((DateTime.Now - startTime).TotalSeconds < expiresIn)
            {
                await Task.Delay(interval * 1000 + 500); // Wait interval + buffer

                var pollRequest = new HttpRequestMessage(HttpMethod.Post, TokenUrl);
                pollRequest.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
                var pollContent = new StringContent(JsonSerializer.Serialize(new 
                { 
                    client_id = ClientId, 
                    device_code = deviceCode, 
                    grant_type = "urn:ietf:params:oauth:grant-type:device_code" 
                }), Encoding.UTF8, "application/json");
                pollRequest.Content = pollContent;

                var pollResponse = await _httpClient.SendAsync(pollRequest);
                var pollJson = await pollResponse.Content.ReadAsStringAsync();
                
                using var pollDoc = JsonDocument.Parse(pollJson);
                if (pollDoc.RootElement.TryGetProperty("access_token", out var tokenElem))
                {
                    var token = tokenElem.GetString();
                    SaveToken(token!);
                    return token!;
                }
                
                if (pollDoc.RootElement.TryGetProperty("error", out var errorElem))
                {
                    var error = errorElem.GetString();
                    if (error != "authorization_pending" && error != "slow_down")
                    {
                        return null!;
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"Auth Error: {ex.Message}");
        }
        return null!;
    }

    private async Task<string?> GetCopilotTokenAsync()
    {
        if (string.IsNullOrEmpty(_accessToken)) return null;

        var request = new HttpRequestMessage(HttpMethod.Get, CopilotTokenUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("token", _accessToken);
        
        var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode) return null;

        var json = await response.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.TryGetProperty("token", out var tokenElem))
        {
            return tokenElem.GetString();
        }
        return null;
    }

    public async Task<string> GenerateJokeAsync(string contextWord)
    {
        var prompt = $"Erzähle einen sehr kurzen, harmlosen, lustigen Witz oder ein motivierendes Zitat passend zum Thema '{contextWord}' (Atmen/Entspannung). Maximal 1 Satz. Auf Deutsch.";
        return await SendRequestAsync(prompt, "Du bist ein hilfreicher Assistent, der kurze Witze erzählt.");
    }

    public async Task<string> SendChatAsync(string userMessage)
    {
        var systemPrompt = "Du bist ZenBot, ein entspannter, freundlicher Begleiter für Atemübungen. " +
                           "Antworte kurz, weise und motivierend. Maximal 2 Sätze. Nutze Kaomojis wie ( ◕ ᴗ ◕ ). " +
                           "WICHTIG: Wenn der Nutzer die Atem-Zeiten ändern will (z.B. 'länger einatmen', '5 sekunden halten'), " +
                           "dann antworte mit dem neuen Muster am Ende deiner Nachricht im Format: [PATTERN: Inhale,Hold1,Exhale,Hold2]. " +
                           "Beispiel: 'Verstanden! [PATTERN: 5,2,5,2]'. Standard ist 4,0,4,0.";
        return await SendRequestAsync(userMessage, systemPrompt);
    }

    private async Task<string> SendRequestAsync(string prompt, string systemPrompt)
    {
        if (string.IsNullOrEmpty(_accessToken)) return "Please login to Copilot.";

        if (string.IsNullOrEmpty(_copilotToken))
        {
            _copilotToken = await GetCopilotTokenAsync();
            if (string.IsNullOrEmpty(_copilotToken)) return "Failed to connect to Copilot.";
        }

        try
        {
            var payload = new
            {
                messages = new[]
                {
                    new { role = "system", content = systemPrompt },
                    new { role = "user", content = prompt }
                },
                model = "gpt-3.5-turbo",
                temperature = 0.7,
                max_tokens = 100
            };

            var request = new HttpRequestMessage(HttpMethod.Post, ChatUrl);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _copilotToken);
            request.Headers.Add("Editor-Version", "vscode/1.85.1");
            request.Content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");

            var response = await _httpClient.SendAsync(request);
            
            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                _copilotToken = null; // Retry once
                return "Token expired. Try again.";
            }

            if (!response.IsSuccessStatusCode) return "Copilot is thinking...";

            var json = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(json);
            var content = doc.RootElement
                .GetProperty("choices")[0]
                .GetProperty("message")
                .GetProperty("content")
                .GetString();

            return content?.Trim() ?? "No answer found.";
        }
        catch
        {
            return "Silence is golden.";
        }
    }
}
