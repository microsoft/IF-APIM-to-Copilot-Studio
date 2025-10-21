# Copilot Studio Chat App

An Angular application that integrates Azure Entra ID authentication with Copilot Studio webchat via Azure API Management (APIM) and Direct Line channel.

## Features

- Azure Entra ID (formerly Azure AD) authentication using MSAL
- Secure access through Azure API Management (APIM)
- Copilot Studio webchat integration with SSO support
- Single page application (no routing)
- Clean, modern UI with Microsoft design patterns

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

## Setup Instructions

### 1. Azure Entra ID Configuration

1. Go to [Azure Portal](https://portal.azure.com)
2. Navigate to **Azure Active Directory** > **App registrations**
3. Click **New registration**
4. Configure your app:
   - **Name**: Choose a name for your app
   - **Supported account types**: Select appropriate option
   - **Redirect URI**:
     - Platform: Single-page application (SPA)
     - URI: `http://localhost:4200`
5. After registration, note down:
   - **Application (client) ID**
   - **Directory (tenant) ID**

### 2. APIM and Copilot Studio Configuration

Follow the setup guides to configure:
- **APIM**: See [APIM-SETUP.md](../APIM-SETUP.md) for complete APIM configuration
- **Copilot Studio**: See [COPILOT-SETUP.md](../COPILOT-SETUP.md) for bot authentication setup

### 3. Application Configuration

Update the configuration file: `src/environments/environment.ts`

```typescript
export const environment = {
  production: false,
  azure: {
    clientId: 'YOUR_CLIENT_ID',        // From Azure App Registration
    authority: 'https://login.microsoftonline.com/YOUR_TENANT_ID',
    redirectUri: 'http://localhost:4200',
    scopes: ['api://YOUR_CLIENT_ID/access_as_user']  // API scopes for APIM
  },
  apim: {
    endpoint: 'https://YOUR_APIM_NAME.azure-api.net/bot'  // APIM endpoint
  }
};
```

Replace:
- `YOUR_CLIENT_ID` with your Azure app's client ID
- `YOUR_TENANT_ID` with your Azure tenant ID
- `YOUR_APIM_NAME` with your APIM instance name

**Note**: Direct Line secret is no longer stored in the app - it's securely stored in APIM.

## Installation

Install dependencies using Yarn:

```bash
yarn install
```

## Running the Application

Start the development server:

```bash
yarn start
```

Or using ng:

```bash
ng serve
```

Navigate to `http://localhost:4200/` in your browser.

## Usage

1. Click **"Sign in with Microsoft"** to authenticate
2. Sign in with your Azure AD credentials
3. After successful authentication, the webchat interface will load
4. Start chatting with your Copilot Studio bot

## Project Structure

```
src/
├── app/
│   ├── app.ts              # Main component with auth and chat logic
│   ├── app.html            # Component template
│   ├── app.css             # Component styles
│   └── app.config.ts       # App configuration with MSAL setup
├── environments/
│   └── environment.ts      # Environment configuration
└── main.ts                 # Application bootstrap
```

## Key Dependencies

- **@angular/core**: Angular framework
- **@azure/msal-angular**: Microsoft Authentication Library for Angular
- **@azure/msal-browser**: MSAL browser authentication
- **botframework-webchat**: Bot Framework WebChat component

## Troubleshooting

### Authentication Issues

- Verify your client ID and tenant ID are correct
- Ensure redirect URI matches exactly in Azure portal (`http://localhost:4200`)
- Check that the app registration has appropriate API permissions

### WebChat Issues

- Verify APIM endpoint is correct and accessible
- Check that APIM policies are properly configured (see [APIM-SETUP.md](../APIM-SETUP.md))
- Verify Direct Line secret is correctly stored in APIM Named Values
- Check browser console for connection errors
- Ensure your Copilot Studio bot is published
- Verify JWT token is being sent in Authorization header

### APIM Connection Issues

- Check that APIM instance is running and accessible
- Verify APIM endpoint URL is correct in environment.ts
- Ensure JWT validation policy in APIM is configured correctly
- Check APIM logs for request failures
- Verify token audience matches your Client ID

### CORS Errors

- APIM handles CORS configuration - check APIM CORS policy
- Ensure your origin (http://localhost:4200) is allowed in APIM
- If you encounter CORS errors, check APIM policies and allowed origins

## Building for Production

To build the project for production:

```bash
yarn build
```

Or:

```bash
ng build --configuration production
```

The build artifacts will be stored in the `dist/` directory.

**Important for Production:**

1. Create a production environment file: `src/environments/environment.prod.ts`
2. Update Azure app registration with production redirect URI
3. Use production Direct Line secrets
4. Never commit secrets to version control

## Additional Resources

- [Azure Entra ID Documentation](https://docs.microsoft.com/azure/active-directory/)
- [MSAL Angular Documentation](https://github.com/AzureAD/microsoft-authentication-library-for-js/tree/dev/lib/msal-angular)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)
- [Bot Framework WebChat](https://github.com/microsoft/BotFramework-WebChat)
- [Angular CLI Documentation](https://angular.dev/tools/cli)

## License

This project was generated using [Angular CLI](https://github.com/angular/angular-cli) version 20.3.6.
