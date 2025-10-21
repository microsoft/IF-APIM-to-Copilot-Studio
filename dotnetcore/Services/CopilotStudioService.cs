using Microsoft.Bot.Connector.DirectLine;

namespace CopilotStudioChat.Services;

public class CopilotStudioService
{
    private readonly DirectLineClient _client;
    private readonly string _directLineSecret;
    private Conversation? _conversation;
    private readonly string _userId;
    private readonly string _userName;
    private readonly string? _accessToken;

    public CopilotStudioService(string directLineSecret, string userId, string userName, string? accessToken = null)
    {
        _directLineSecret = directLineSecret;
        _userId = userId;
        _userName = userName;
        _accessToken = accessToken;
        _client = new DirectLineClient(_directLineSecret);
    }

    public async Task<bool> StartConversationAsync()
    {
        try
        {
            _conversation = await _client.Conversations.StartConversationAsync();
            Console.WriteLine("✓ Connected to Copilot Studio");

            // Send the initial join event with SSO information
            if (!string.IsNullOrEmpty(_accessToken))
            {
                var activity = new Activity
                {
                    Type = "event",
                    Name = "webchat/join",
                    From = new ChannelAccount(_userId, _userName),
                    Value = new
                    {
                        userId = _userId,
                        userName = _userName,
                        accessToken = _accessToken
                    }
                };

                await _client.Conversations.PostActivityAsync(_conversation.ConversationId, activity);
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
        if (_conversation == null)
        {
            Console.WriteLine("✗ Not connected to Copilot Studio");
            return false;
        }

        try
        {
            var activity = new Activity
            {
                Type = "message",
                From = new ChannelAccount(_userId, _userName),
                Text = message
            };

            await _client.Conversations.PostActivityAsync(_conversation.ConversationId, activity);
            return true;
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

        if (_conversation == null)
        {
            return responses;
        }

        try
        {
            var activitySet = await _client.Conversations.GetActivitiesAsync(_conversation.ConversationId, watermark);

            foreach (var activity in activitySet.Activities)
            {
                // Only process messages from the bot (not from the user)
                if (activity.From?.Id != _userId && !string.IsNullOrEmpty(activity.Text))
                {
                    responses.Add(activity.Text);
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

        if (_conversation == null)
        {
            return (messages, watermark);
        }

        try
        {
            var activitySet = await _client.Conversations.GetActivitiesAsync(_conversation.ConversationId, watermark);

            foreach (var activity in activitySet.Activities)
            {
                // Only process messages from the bot (not from the user)
                if (activity.From?.Id != _userId && !string.IsNullOrEmpty(activity.Text))
                {
                    messages.Add(activity.Text);
                }
            }

            return (messages, activitySet.Watermark);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"✗ Failed to get responses: {ex.Message}");
            return (messages, watermark);
        }
    }
}
