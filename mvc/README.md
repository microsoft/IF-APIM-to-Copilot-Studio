# Copilot Studio Chat App (.NET MVC)

An ASP.NET Core MVC application that integrates Azure Entra ID authentication with Copilot Studio webchat via Azure API Management (APIM) and Direct Line channel.

## Features

- Azure Entra ID (formerly Azure AD) authentication using Microsoft.Identity.Web
- Secure access through Azure API Management (APIM)
- Copilot Studio webchat integration with SSO support
- Single page application (no complex routing)
- Clean, modern UI with Bootstrap
- Built with ASP.NET Core 8.0 MVC

## Prerequisites

Before running this application, you need:

1. **Azure Entra ID App Registration**
   - An Azure subscription
   - A registered application in Azure Entra ID
   - Client ID and Tenant ID from your app registration
   - API scope exposed: `api://YOUR_CLIENT_ID/access_as_user`

2. **Azure API Management (APIM)**
   - An APIM instance configured with Copilot Studio API
   - APIM endpoint URL (e.g., `https://your-apim.azure-api.net/bot`)
   - APIM policies configured for JWT validation
   - **📘 See [APIM-SETUP.md](../APIM-SETUP.md) for setup instructions**

3. **Copilot Studio Bot**
   - A Copilot Studio bot with Direct Line channel enabled
   - Authentication configured with Azure AD for SSO
   - **📘 See [COPILOT-SETUP.md](../COPILOT-SETUP.md) for setup instructions**

4. **.NET 8.0 SDK**
   - Download from [dotnet.microsoft.com](https://dotnet.microsoft.com/download)

## Setup Instructions

> For the demo, you may need to update the ports in `Properties/launchSettings.json` for HTTP and HTTPS. Whichever ports you have set there, use those in the steps below.

### 1. Azure Entra ID Configuration

1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to **Azure Active Directory** > **App registrations**
3. Click **New registration**
4. Configure your app:
   - **Name**: Choose a name for your app
   - **Supported account types**: Select appropriate option
   - **Redirect URI**:
     - Platform: Web
     - URI: `https://localhost:7xxx/signin-oidc` (replace xxx with your port)
     - Also add: `http://localhost:5xxx/signin-oidc` (for HTTP during development)
5. After registration, note down:
   - **Application (client) ID**
   - **Directory (tenant) ID**

### 2. APIM and Copilot Studio Configuration

Follow the setup guides to configure:
- **APIM**: See [APIM-SETUP.md](../APIM-SETUP.md) for complete APIM configuration
- **Copilot Studio**: See [COPILOT-SETUP.md](../COPILOT-SETUP.md) for bot authentication setup

### 3. Application Configuration

Update the configuration file: `appsettings.json`

```json
{
  "AzureAd": {
    "Instance": "https://login.microsoftonline.com/",
    "TenantId": "YOUR_TENANT_ID",
    "ClientId": "YOUR_CLIENT_ID",
    "CallbackPath": "/signin-oidc",
    "Scopes": "api://YOUR_CLIENT_ID/access_as_user"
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

**Important for Production:**
- Never commit secrets to version control
- Use Azure Key Vault or User Secrets for sensitive data
- Update redirect URIs to match your production domain

### Using User Secrets (Recommended for Development)

Instead of modifying `appsettings.json`, use .NET User Secrets:

```bash
dotnet user-secrets init
dotnet user-secrets set "AzureAd:TenantId" "YOUR_TENANT_ID"
dotnet user-secrets set "AzureAd:ClientId" "YOUR_CLIENT_ID"
dotnet user-secrets set "AzureAd:Scopes" "api://YOUR_CLIENT_ID/access_as_user"
dotnet user-secrets set "Apim:Endpoint" "https://YOUR_APIM_NAME.azure-api.net/bot"
```

## Running the Application

### Using .NET CLI

```bash
dotnet run
```

### Using Visual Studio

1. Open `CopilotChatApp.csproj` or `CopilotChatApp.sln`
2. Press F5 to run with debugging

The application will open at `https://localhost:7xxx` or `http://localhost:5xxx` (port numbers may vary).

## Usage

1. Navigate to the application URL
2. You'll be automatically redirected to Microsoft login page
3. Sign in with your Azure AD credentials
4. After successful authentication, you'll see the chat interface
5. Start chatting with your Copilot Studio bot

## Project Structure

```
CopilotChatApp/
├── Controllers/
│   └── HomeController.cs       # Main controller with authentication
├── Views/
│   ├── Home/
│   │   └── Index.cshtml         # Main chat view
│   └── Shared/
│       ├── _Layout.cshtml       # Layout with WebChat CDN
│       └── _LoginPartial.cshtml # Login/logout UI
├── Models/
│   └── ErrorViewModel.cs       # Error model
├── wwwroot/                    # Static files
├── Program.cs                  # App configuration and middleware
├── appsettings.json            # Configuration file
└── CopilotChatApp.csproj       # Project file
```

## Key Dependencies

- **Microsoft.Identity.Web**: Microsoft Authentication Library for .NET
- **Microsoft.Identity.Web.UI**: UI components for authentication
- **ASP.NET Core MVC**: Web framework
- **Bot Framework WebChat**: Loaded from CDN

## Troubleshooting

### Authentication Issues

- Verify your client ID and tenant ID are correct
- Ensure redirect URIs match exactly in Azure portal
  - For HTTPS: `https://localhost:7xxx/signin-oidc`
  - For HTTP: `http://localhost:5xxx/signin-oidc`
- Check that the app registration has appropriate API permissions

### Port Issues

If you see port conflicts:
1. Check `Properties/launchSettings.json` for configured ports
2. Update Azure AD redirect URIs to match the actual ports

### WebChat Issues

- Verify APIM endpoint is correct and accessible
- Check that APIM policies are properly configured (see [APIM-SETUP.md](../APIM-SETUP.md))
- Verify Direct Line secret is correctly stored in APIM Named Values
- Check browser console for connection errors
- Ensure your Copilot Studio bot is published
- Verify JWT token is being acquired and sent to APIM

### APIM Connection Issues

- Check that APIM instance is running and accessible
- Verify APIM endpoint URL is correct in appsettings.json
- Ensure JWT validation policy in APIM is configured correctly
- Check APIM logs for request failures
- Verify token audience matches your Client ID
- Ensure the application has the correct scopes configured

### HTTPS Certificate Issues

For development, trust the .NET development certificate:
```bash
dotnet dev-certs https --trust
```

## Building for Production

To build the project for production:

```bash
dotnet publish -c Release
```

The build artifacts will be in the `bin/Release/net8.0/publish/` directory.

**Production Checklist:**

1. Use Azure Key Vault for secrets
2. Update Azure app registration with production redirect URIs
3. Configure production APIM endpoint
4. Ensure APIM Direct Line secret is configured for production
5. Enable HTTPS
6. Configure proper logging and monitoring
7. Review security settings
8. Verify APIM policies are properly configured for production

## Using Azure Key Vault (Production)

```csharp
// In Program.cs, add:
builder.Configuration.AddAzureKeyVault(
    new Uri($"https://{builder.Configuration["KeyVaultName"]}.vault.azure.net/"),
    new DefaultAzureCredential());
```

Then reference secrets like:
```json
{
  "AzureAd": {
    "TenantId": "@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/TenantId/)",
    "ClientId": "@Microsoft.KeyVault(SecretUri=https://myvault.vault.azure.net/secrets/ClientId/)"
  }
}
```

## Additional Resources

- [Azure Entra ID Documentation](https://docs.microsoft.com/azure/active-directory/)
- [Microsoft.Identity.Web Documentation](https://github.com/AzureAD/microsoft-identity-web)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)
- [Bot Framework WebChat](https://github.com/microsoft/BotFramework-WebChat)
- [ASP.NET Core Documentation](https://docs.microsoft.com/aspnet/core)

## License

This project uses ASP.NET Core MVC template.
