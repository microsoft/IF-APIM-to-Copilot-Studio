# Copilot Studio Chat App (WPF)

A Windows Presentation Foundation (WPF) application that integrates Azure Entra ID authentication with Copilot Studio webchat via Azure API Management (APIM) and Direct Line channel. This app uses **Windows Integrated Authentication** to automatically authenticate the current Windows user and pass their credentials to the chat bot for Single Sign-On (SSO).

## Features

- Windows Integrated Authentication (automatic SSO with current Windows user)
- Azure Entra ID token acquisition using MSAL
- Secure access through Azure API Management (APIM)
- Copilot Studio webchat integration with SSO support
- WebView2 for seamless browser-based chat experience
- Token-based authentication passed to bot for SSO scenarios
- Single window application with clean UI
- Built with .NET 8.0 and WPF

## Prerequisites

Before running this application, you need:

1. **Windows OS**
   - This is a WPF application and requires Windows to run
   - Windows 10 version 1803 or later (for WebView2)

2. **Azure Entra ID App Registration**
   - An Azure subscription
   - A registered application in Azure Entra ID
   - Client ID and Tenant ID from your app registration
   - Configured as a **Public client application**
   - API scope exposed: `api://YOUR_CLIENT_ID/access_as_user`

3. **Azure API Management (APIM)**
   - An APIM instance configured with Copilot Studio API
   - APIM endpoint URL (e.g., `https://your-apim.azure-api.net/bot`)
   - APIM policies configured for JWT validation
   - **📘 See [APIM-SETUP.md](../APIM-SETUP.md) for setup instructions**

4. **Copilot Studio Bot**
   - A Copilot Studio bot with Direct Line channel enabled
   - Authentication configured with Azure AD for SSO
   - **📘 See [COPILOT-SETUP.md](../COPILOT-SETUP.md) for setup instructions**

5. **.NET 8.0 SDK**
   - Download from [dotnet.microsoft.com](https://dotnet.microsoft.com/download)

6. **WebView2 Runtime**
   - Usually pre-installed on Windows 10/11
   - Download from [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)

## How Windows SSO Works

This application demonstrates a complete SSO flow:

1. **Windows User Detection**: Detects the current Windows user using `WindowsIdentity.GetCurrent()`
2. **Token Acquisition**: Uses MSAL to acquire an Azure AD token for the Windows user
3. **Silent Authentication**: Attempts silent token acquisition first (no UI)
4. **Interactive Fallback**: Falls back to interactive login if silent auth fails
5. **APIM Gateway**: Sends the token to APIM which validates the JWT
6. **Token Passing**: APIM passes the token to Copilot Studio via Direct Line
7. **Bot SSO**: Bot receives the token and identifies the user without additional login

## Setup Instructions

### 1. Azure Entra ID Configuration

1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to **Azure Active Directory** > **App registrations**
3. Click **New registration**
4. Configure your app:
   - **Name**: Choose a name for your app (e.g., "Copilot Chat Desktop App")
   - **Supported account types**: Select appropriate option
   - **Redirect URI**:
     - Platform: **Public client/native (mobile & desktop)**
     - URI: `http://localhost` or `ms-appx-web://microsoft.aad.brokerplugin/{clientId}` (MSAL will handle this)
5. After registration:
   - Note down the **Application (client) ID**
   - Note down the **Directory (tenant) ID**
6. Go to **Authentication**:
   - Under "Advanced settings", set **Allow public client flows** to **Yes**
   - This enables Windows Integrated Authentication
7. Go to **API permissions**:
   - Ensure `User.Read` permission is granted
   - Add any additional permissions your bot requires

### 2. APIM and Copilot Studio Configuration

Follow the setup guides to configure:
- **APIM**: See [APIM-SETUP.md](../APIM-SETUP.md) for complete APIM configuration
- **Copilot Studio**: See [COPILOT-SETUP.md](../COPILOT-SETUP.md) for bot authentication setup and SSO configuration

### 3. Application Configuration

Update the configuration file: `appsettings.json`

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_CLIENT_ID",
    "Scopes": [ "api://YOUR_CLIENT_ID/access_as_user" ]
  },
  "Apim": {
    "Endpoint": "https://YOUR_APIM_NAME.azure-api.net/bot"
  }
}
```

Replace:
- `YOUR_TENANT_ID` with your Azure tenant ID
- `YOUR_CLIENT_ID` with your Azure app's client ID
- `YOUR_APIM_NAME` with your APIM instance name

**Note**: Direct Line secret is no longer stored in the app - it's securely stored in APIM.

**Security Note**: For production, consider encrypting the appsettings.json or using secure configuration methods.

## Building the Application

### Using .NET CLI

```bash
dotnet build
```

### Using Visual Studio

1. Open `CopilotChatApp.csproj` or the solution file
2. Build the solution (Ctrl+Shift+B)

## Running the Application

### Using .NET CLI

```bash
dotnet run
```

### Using Visual Studio

1. Open the project in Visual Studio
2. Press F5 to run with debugging or Ctrl+F5 to run without debugging

### From the Executable

After building, run:
```bash
.\bin\Debug\net8.0-windows\CopilotChatApp.exe
```

## Usage Flow

1. **Application Starts**: The app detects your current Windows user
2. **Automatic Authentication**:
   - First attempts silent authentication using cached credentials
   - If needed, opens a browser window for interactive login
   - You may be asked to sign in with your Microsoft account
3. **Token Acquisition**: Acquires an Azure AD access token
4. **Chat Initialization**: Loads the Copilot Studio webchat with your credentials
5. **SSO to Bot**: The bot receives your token and can identify you automatically
6. **Start Chatting**: Begin your conversation with the bot

## Project Structure

```
CopilotChatApp/
├── Services/
│   ├── AuthenticationService.cs    # Windows SSO and token acquisition
│   └── ConfigurationService.cs     # App settings management
├── Assets/
│   └── webchat.html                # WebChat HTML with token injection
├── App.xaml                        # Application definition
├── App.xaml.cs                     # Application code-behind
├── MainWindow.xaml                 # Main window UI
├── MainWindow.xaml.cs              # Main window logic
├── appsettings.json                # Configuration file
└── CopilotChatApp.csproj           # Project file
```

## Key Components

### AuthenticationService
- Detects current Windows user
- Acquires Azure AD tokens using MSAL
- Implements silent and interactive authentication
- Manages token lifecycle

### MainWindow
- Hosts WebView2 control
- Initializes authentication
- Loads webchat with user context
- Displays user information

### webchat.html
- Bot Framework WebChat integration
- Receives user token from WPF app
- Sends authentication context to bot
- Handles chat UI

## Key Dependencies

- **Microsoft.Identity.Client (MSAL)**: Azure AD authentication
- **Microsoft.Web.WebView2**: Chromium-based browser control
- **Newtonsoft.Json**: JSON configuration parsing
- **Bot Framework WebChat**: Loaded from CDN in HTML

## Troubleshooting

### Authentication Issues

**Problem**: "Authentication failed" or no login prompt appears

**Solutions**:
- Ensure **Allow public client flows** is set to **Yes** in Azure AD app registration
- Verify client ID and tenant ID are correct
- Check that you're logged into Windows with a Microsoft account or domain account
- Try clearing MSAL cache: Delete files in `%LocalAppData%\.IdentityService`

### WebView2 Issues

**Problem**: WebView2 control doesn't display

**Solutions**:
- Install WebView2 Runtime from [Microsoft Edge WebView2](https://developer.microsoft.com/microsoft-edge/webview2/)
- Update Windows to latest version
- Check antivirus/firewall settings

### WebChat Connection Issues

**Problem**: Chat doesn't load or shows connection errors

**Solutions**:
- Verify APIM endpoint is correct and accessible
- Check that APIM policies are properly configured (see [APIM-SETUP.md](../APIM-SETUP.md))
- Verify Direct Line secret is correctly stored in APIM Named Values
- Check internet connectivity
- Ensure the bot is published in Copilot Studio
- Check browser console in WebView2 (if you add DevTools)
- Verify JWT token is being acquired and sent to APIM

### APIM Connection Issues

**Problem**: Cannot connect to APIM or authentication fails

**Solutions**:
- Check that APIM instance is running and accessible
- Verify APIM endpoint URL is correct in appsettings.json
- Ensure JWT validation policy in APIM is configured correctly
- Check APIM logs for request failures
- Verify token audience matches your Client ID
- Ensure the application has the correct scopes configured

### Token Expiration

**Problem**: Authentication works initially but fails after some time

**Solutions**:
- Click the "Refresh" button to re-acquire tokens
- The app automatically refreshes expired tokens on next action
- Check token lifetime settings in Azure AD

## Advanced Configuration

### Adding DevTools for Debugging

Add to `MainWindow_Loaded` after `EnsureCoreWebView2Async()`:

```csharp
WebChatView.CoreWebView2.Settings.AreDevToolsEnabled = true;
```

Press F12 in the app to open DevTools.

### Custom Token Scopes

Modify `appsettings.json` to request additional scopes:

```json
"Scopes": [ "User.Read", "Mail.Read", "Calendars.Read" ]
```

### Passing Additional User Data to Bot

Modify `webchat.html` to send more user information:

```javascript
dispatch({
    type: 'WEB_CHAT/SEND_EVENT',
    payload: {
        name: 'webchat/join',
        value: {
            userId: userId,
            userName: userName,
            accessToken: accessToken,
            email: userEmail,  // Add custom properties
            department: userDepartment
        }
    }
});
```

## Security Best Practices

1. **Never commit secrets**: Don't commit `appsettings.json` with real credentials
2. **Use encryption**: Consider encrypting the configuration file
3. **Token storage**: MSAL handles secure token caching automatically
4. **HTTPS only**: Ensure all bot communications use HTTPS
5. **Token validation**: Configure your bot to validate incoming tokens
6. **Minimize scopes**: Only request necessary Azure AD scopes
7. **Regular updates**: Keep MSAL and WebView2 packages updated

## Production Deployment

For production deployment:

1. **Sign the executable**: Use code signing certificate
2. **Create installer**: Use tools like WiX or Inno Setup
3. **Configuration management**:
   - Use Azure Key Vault for secrets
   - Or encrypt appsettings.json with DPAPI
4. **Update mechanism**: Implement auto-update functionality
5. **Logging**: Add comprehensive logging for troubleshooting
6. **Error handling**: Implement robust error handling and reporting

## Additional Resources

- [Azure Entra ID Documentation](https://docs.microsoft.com/azure/active-directory/)
- [MSAL.NET Documentation](https://github.com/AzureAD/microsoft-authentication-library-for-dotnet)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)
- [Bot Framework WebChat](https://github.com/microsoft/BotFramework-WebChat)
- [WebView2 Documentation](https://docs.microsoft.com/microsoft-edge/webview2/)
- [WPF Documentation](https://docs.microsoft.com/dotnet/desktop/wpf/)

## License

This project uses .NET and WPF frameworks.
