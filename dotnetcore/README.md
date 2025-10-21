# Copilot Studio Chat - .NET Core Console Application

This is a .NET Core console application that demonstrates how to integrate with Microsoft Copilot Studio using Azure AD authentication and Single Sign-On (SSO).

## Features

- **Azure AD Authentication**: Users authenticate with Azure AD using MSAL (Microsoft Authentication Library)
- **Single Sign-On (SSO)**: Azure access tokens are passed to Copilot Studio for seamless authentication
- **Interactive Chat Loop**: Continuous conversation with Copilot Studio until user types "exit"
- **Context Preservation**: Conversation context is maintained throughout the session
- **Automatic Token Refresh**: Access tokens are automatically refreshed when expired

## Prerequisites

- [.NET 8.0 SDK](https://dotnet.microsoft.com/download) or later
- An Azure AD application registration
- A Copilot Studio bot with Direct Line channel configured

## Setup Instructions

### 1. Azure AD Application Registration

1. Go to the [Azure Portal](https://portal.azure.com/)
2. Navigate to **Azure Active Directory** > **App registrations** > **New registration**
3. Configure your application:
   - **Name**: Copilot Studio Chat Console
   - **Supported account types**: Choose based on your needs
   - **Redirect URI**: Select "Public client/native (mobile & desktop)" and use `http://localhost`
4. After registration, note down:
   - **Application (client) ID**
   - **Directory (tenant) ID**
5. Under **API permissions**, add:
   - Microsoft Graph > Delegated permissions > `User.Read`
6. Grant admin consent for the permissions

### 2. Copilot Studio Configuration

1. Open your Copilot Studio bot
2. Go to **Settings** > **Channels**
3. Add or configure the **Direct Line** channel
4. Copy the **Secret key** (Direct Line Secret)

### 3. Application Configuration

1. Open `appsettings.json` in the project directory
2. Replace the placeholder values:

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_CLIENT_ID",
    "Scopes": [ "User.Read" ]
  },
  "CopilotStudio": {
    "DirectLineSecret": "YOUR_DIRECT_LINE_SECRET"
  }
}
```

- **TenantId**: Your Azure AD tenant ID
- **ClientId**: Your Azure AD application (client) ID
- **DirectLineSecret**: Your Copilot Studio Direct Line secret key

## Building and Running

### Build the Application

```bash
dotnet build
```

### Run the Application

```bash
dotnet run
```

## Usage

1. When you run the application, it will:
   - Prompt you to authenticate with Azure AD (a browser window will open)
   - Connect to Copilot Studio with your credentials for SSO
   - Start an interactive chat session

2. Type your messages and press Enter to send them to Copilot Studio
3. The bot's responses will appear in the console
4. Type `exit` to quit the application

### Example Session

```
===========================================
  Copilot Studio Chat - Console Demo
===========================================

Step 1: Azure Authentication
-------------------------------------------
✓ Authenticated as user@example.com

Step 2: Connect to Copilot Studio
-------------------------------------------
✓ Connected to Copilot Studio
✓ SSO credentials sent to Copilot Studio

Step 3: Chat
-------------------------------------------
You can now chat with Copilot Studio!
Type 'exit' to quit.

You: Hello
Bot: Hi! How can I help you today?

You: What can you do?
Bot: I can assist you with various tasks...

You: exit

Goodbye!
```

## Project Structure

```
dotnetcore/
├── Program.cs                          # Main application entry point
├── appsettings.json                    # Configuration file
├── Services/
│   ├── AuthenticationService.cs        # Azure AD authentication logic
│   └── CopilotStudioService.cs        # Copilot Studio integration
├── CopilotStudioChat.csproj           # Project file
└── README.md                           # This file
```

## Key Components

### AuthenticationService

Handles Azure AD authentication using MSAL:
- Interactive and silent token acquisition
- Automatic token refresh
- User information retrieval

### CopilotStudioService

Manages communication with Copilot Studio:
- Direct Line connection
- Message sending and receiving
- SSO token passing via `webchat/join` event
- Watermark-based message polling

### Program

Main application flow:
- Configuration loading and validation
- Azure authentication
- Copilot Studio connection
- Interactive chat loop

## How SSO Works

1. User authenticates with Azure AD via MSAL
2. An access token is obtained from Azure AD
3. The access token is passed to Copilot Studio in the initial `webchat/join` event
4. Copilot Studio uses this token to authenticate the user without requiring re-authentication
5. The token is automatically refreshed when it expires (every ~5 minutes check)

## Troubleshooting

### Authentication Issues

- **Error: "Please configure your Azure AD Client ID"**
  - Ensure you've updated `appsettings.json` with your actual Client ID

- **Browser doesn't open for authentication**
  - MSAL will attempt to open the default browser
  - Make sure you have a browser installed and configured

### Connection Issues

- **Error: "Failed to connect to Copilot Studio"**
  - Verify your Direct Line Secret is correct
  - Ensure the Direct Line channel is enabled in Copilot Studio
  - Check your internet connection

### No Bot Responses

- The application uses a polling mechanism with exponential backoff
- If responses are slow, increase the retry delay in `Program.cs`
- Check your Copilot Studio bot is published and working

## Dependencies

- **Microsoft.Identity.Client** (4.77.1) - MSAL for authentication
- **Microsoft.Bot.Connector.DirectLine** (3.0.2) - Direct Line client
- **Microsoft.Extensions.Configuration** (9.0.10) - Configuration management
- **Microsoft.Extensions.Configuration.Json** (9.0.10) - JSON configuration support
- **Microsoft.Extensions.Configuration.Binder** (9.0.10) - Configuration binding

## License

This sample is provided as-is for demonstration purposes.

## Additional Resources

- [Microsoft Authentication Library (MSAL)](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)
- [Bot Framework Direct Line API](https://docs.microsoft.com/azure/bot-service/rest-api/bot-framework-rest-direct-line-3-0-concepts)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)
