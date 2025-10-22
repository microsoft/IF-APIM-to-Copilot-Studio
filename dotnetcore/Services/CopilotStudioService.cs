using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;

namespace CopilotStudioChat.Services;

public class CopilotStudioService
{
    private readonly HttpClient _httpClient;
    private readonly string _apimEndpoint;
    private string? _conversationId;
    private readonly string _userId;
    private readonly string _userName;
    private readonly string? _accessToken;

    public CopilotStudioService(string apimEndpoint, string userId, string userName, string? accessToken = null)
    {
        _apimEndpoint = apimEndpoint;
        _userId = userId;
        _userName = userName;
        _accessToken = accessToken;
        _httpClient = new HttpClient();

        // Set default headers
        if (!string.IsNullOrEmpty(_accessToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _accessToken);
        }
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<bool> StartConversationAsync()
    {
        try
        {
            // Start conversation through APIM
            // Send empty JSON object with proper Content-Type header
            var content = new StringContent("{}", Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(
                $"{_apimEndpoint}/v3/directline/conversations",
                content);

            if (!response.IsSuccessStatusCode)
            {
                Console.WriteLine($"✗ Failed to start conversation: {response.StatusCode}");
                return false;
            }

            var message = await response.Content.ReadAsStringAsync();
            var conversationData = JsonSerializer.Deserialize<JsonElement>(message);

            _conversationId = conversationData.GetProperty("conversationId").GetString();
            Console.WriteLine("✓ Connected to Copilot Studio via APIM");

            // Send the initial join event with SSO information
            if (!string.IsNullOrEmpty(_accessToken))
            {
                var joinEvent = new
                {
                    type = "event",
                    name = "webchat/join",
                    from = new { id = _userId, name = _userName },
                    value = new
                    {
                        userId = _userId,
                        userName = _userName,
                        language = "en-US"
                    }
                };

                var joinJson = JsonSerializer.Serialize(joinEvent);
                var joinContent = new StringContent(joinJson, Encoding.UTF8, "application/json");

                await _httpClient.PostAsync(
                    $"{_apimEndpoint}/v3/directline/conversations/{_conversationId}/activities",
                    joinContent);

                Console.WriteLine("✓ SSO credentials sent to Copilot Studio");
            }

            return true;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to connect to Copilot Studio: {ex.Message}");
            return false;
        }
    }

    public async Task<bool> SendMessageAsync(string message)
    {
        if (string.IsNullOrEmpty(_conversationId))
        {
            Console.WriteLine("✗ Not connected to Copilot Studio");
            return false;
        }

        try
        {
            var activity = new
            {
                type = "message",
                from = new { id = _userId, name = _userName },
                text = message,
                channelData = new
                {
                    oauthAccessToken = _accessToken
                }
            };

            var json = JsonSerializer.Serialize(activity);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            var response = await _httpClient.PostAsync(
                $"{_apimEndpoint}/v3/directline/conversations/{_conversationId}/activities",
                content);

            return response.IsSuccessStatusCode;
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to send message: {ex.Message}");
            return false;
        }
    }

    public async Task<List<string>> GetResponsesAsync(string? watermark = null)
    {
        var responses = new List<string>();

        if (string.IsNullOrEmpty(_conversationId))
        {
            return responses;
        }

        try
        {
            var url = $"{_apimEndpoint}/v3/directline/conversations/{_conversationId}/activities";
            if (!string.IsNullOrEmpty(watermark))
            {
                url += $"?watermark={watermark}";
            }

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                return responses;
            }

            var content = await response.Content.ReadAsStringAsync();
            var activitySet = JsonSerializer.Deserialize<JsonElement>(content);

            if (activitySet.TryGetProperty("activities", out var activities))
            {
                foreach (var activity in activities.EnumerateArray())
                {
                    // Only process messages from the bot (not from the user)
                    if (activity.TryGetProperty("from", out var from) &&
                        from.TryGetProperty("id", out var fromId) &&
                        fromId.GetString() != _userId &&
                        activity.TryGetProperty("text", out var text))
                    {
                        var messageText = text.GetString();
                        if (!string.IsNullOrEmpty(messageText))
                        {
                            responses.Add(messageText);
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to get responses: {ex.Message}");
        }

        return responses;
    }

    public async Task<(List<string> Messages, string? Watermark)> GetResponsesWithWatermarkAsync(string? watermark = null)
    {
        var messages = new List<string>();

        if (string.IsNullOrEmpty(_conversationId))
        {
            return (messages, watermark);
        }

        try
        {
            var url = $"{_apimEndpoint}/v3/directline/conversations/{_conversationId}/activities";
            if (!string.IsNullOrEmpty(watermark))
            {
                url += $"?watermark={watermark}";
            }

            var response = await _httpClient.GetAsync(url);

            if (!response.IsSuccessStatusCode)
            {
                return (messages, watermark);
            }

            var content = await response.Content.ReadAsStringAsync();
            var activitySet = JsonSerializer.Deserialize<JsonElement>(content);

            string? newWatermark = watermark;
            if (activitySet.TryGetProperty("watermark", out var watermarkProperty))
            {
                newWatermark = watermarkProperty.GetString();
            }

            if (activitySet.TryGetProperty("activities", out var activities))
            {
                foreach (var activity in activities.EnumerateArray())
                {
                    // Only process messages from the bot (not from the user)
                    if (activity.TryGetProperty("from", out var from) &&
                        from.TryGetProperty("id", out var fromId) &&
                        fromId.GetString() != _userId &&
                        activity.TryGetProperty("text", out var text))
                    {
                        var messageText = text.GetString();
                        if (!string.IsNullOrEmpty(messageText))
                        {
                            messages.Add(messageText);
                        }
                    }
                }
            }

            return (messages, newWatermark);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to get responses: {ex.Message}");
            return (messages, watermark);
        }
    }

    public void Dispose()
    {
        _httpClient?.Dispose();
    }
}
