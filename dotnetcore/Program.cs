using CopilotStudioChat.Services;
using Microsoft.Extensions.Configuration;

namespace CopilotStudioChat;

class Program
{
    static async Task Main(string[] args)
    {
        Console.WriteLine("===========================================");
        Console.WriteLine("  Copilot Studio Chat - Console Demo");
        Console.WriteLine("===========================================");
        Console.WriteLine();

        // Load configuration
        var configuration = new ConfigurationBuilder()
            .SetBasePath(Directory.GetCurrentDirectory())
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();

        var clientId = configuration["AzureAd:ClientId"];
        var tenantId = configuration["AzureAd:TenantId"];
        var scopes = configuration.GetSection("AzureAd:Scopes").Get<string[]>() ?? new[] { "User.Read" };
        var apimEndpoint = configuration["Apim:Endpoint"];

        // Validate configuration
        if (string.IsNullOrEmpty(clientId) || clientId == "YOUR_CLIENT_ID")
        {
            Console.WriteLine("✗ Error: Please configure your Azure AD Client ID in appsettings.json");
            return;
        }

        if (string.IsNullOrEmpty(tenantId) || tenantId == "YOUR_TENANT_ID")
        {
            Console.WriteLine("✗ Error: Please configure your Azure AD Tenant ID in appsettings.json");
            return;
        }

        if (string.IsNullOrEmpty(apimEndpoint) || apimEndpoint.Contains("YOUR_APIM_NAME"))
        {
            Console.WriteLine("✗ Error: Please configure your APIM Endpoint in appsettings.json");
            return;
        }

        Console.WriteLine("Step 1: Azure Authentication");
        Console.WriteLine("-------------------------------------------");

        // Authenticate with Azure
        var authService = new AuthenticationService(clientId, tenantId, scopes);
        var authResult = await authService.AuthenticateAsync();

        if (authResult == null || !authService.IsAuthenticated())
        {
            Console.WriteLine("✗ Failed to authenticate with Azure");
            return;
        }

        var accessToken = await authService.GetAccessTokenAsync();
        var userId = authService.GetUserId() ?? "user";
        var userName = authService.GetUserDisplayName() ?? "User";

        Console.WriteLine($"✓ Access Token acquired for {userName}");
        Console.WriteLine($"✓ User ID: {userId}");
        Console.WriteLine($"✓ User Display Name: {userName}");
        Console.WriteLine($"✓ Access Token: {accessToken?.Substring(0, 20)}...");
        Console.WriteLine();
        Console.WriteLine("Step 2: Connect to Copilot Studio via APIM");
        Console.WriteLine("-------------------------------------------");

        // Connect to Copilot Studio through APIM
        var copilotService = new CopilotStudioService(apimEndpoint, userId, userName, accessToken);
        var connected = await copilotService.StartConversationAsync();

        if (!connected)
        {
            Console.WriteLine("✗ Failed to connect to Copilot Studio");
            return;
        }

        Console.WriteLine();
        Console.WriteLine("Step 3: Chat");
        Console.WriteLine("-------------------------------------------");
        Console.WriteLine("You can now chat with Copilot Studio!");
        Console.WriteLine("Type 'exit' to quit.");
        Console.WriteLine();

        string? watermark = null;

        // Chat loop
        while (true)
        {
            Console.Write("You: ");
            var userInput = Console.ReadLine();

            if (string.IsNullOrEmpty(userInput))
            {
                continue;
            }

            if (userInput.Trim().Equals("exit", StringComparison.OrdinalIgnoreCase))
            {
                Console.WriteLine();
                Console.WriteLine("Goodbye!");
                break;
            }

            // Send message to Copilot Studio
            var sent = await copilotService.SendMessageAsync(userInput);

            if (!sent)
            {
                continue;
            }

            // Wait a bit for the bot to process
            await Task.Delay(1000);

            // Get responses with retry logic
            var maxRetries = 5;
            var retryDelay = 1000; // Start with 1 second

            for (int retry = 0; retry < maxRetries; retry++)
            {
                var (messages, newWatermark) = await copilotService.GetResponsesWithWatermarkAsync(watermark);

                if (messages.Count > 0)
                {
                    // Only update watermark when we actually receive messages
                    watermark = newWatermark;

                    foreach (var message in messages)
                    {
                        Console.WriteLine($"Bot: {message}");
                    }
                    break;
                }

                // If no messages yet, wait and retry
                if (retry < maxRetries - 1)
                {
                    await Task.Delay(retryDelay);
                    retryDelay = Math.Min(retryDelay * 2, 5000); // Exponential backoff, max 5 seconds
                }
            }

            Console.WriteLine();
        }

        copilotService.Dispose();
    }
}
