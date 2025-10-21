# Copilot Studio Chat App (React)

A React application that integrates Azure Entra ID authentication with Copilot Studio webchat via Direct Line channel.

## Features

- Azure Entra ID (formerly Azure AD) authentication using MSAL
- Copilot Studio webchat integration via Direct Line
- Single page application (no routing)
- Clean, modern UI with Microsoft design patterns
- Built with React 18 and Vite for fast development

## Prerequisites

Before running this application, you need:

1. **Azure Entra ID App Registration**
   - An Azure subscription
   - A registered application in Azure Entra ID
   - Client ID and Tenant ID from your app registration

2. **Copilot Studio Bot**
   - A Copilot Studio bot
   - Direct Line channel configured
   - Direct Line secret key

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
     - URI: `http://localhost:5173`
5. After registration, note down:
   - **Application (client) ID**
   - **Directory (tenant) ID**

### 2. Copilot Studio Configuration

1. Go to [Copilot Studio](https://copilotstudio.microsoft.com)
2. Open your copilot
3. Go to **Channels** > **Direct Line**
4. Enable Direct Line channel
5. Copy one of the **Secret keys**

### 3. Application Configuration

Update the configuration file: `src/config.ts`

```typescript
export const config = {
  azure: {
    clientId: 'YOUR_CLIENT_ID',        // From Azure App Registration
    authority: 'https://login.microsoftonline.com/YOUR_TENANT_ID',
    redirectUri: 'http://localhost:5173', // Vite default port
  },
  copilotStudio: {
    directLineSecret: 'YOUR_DIRECT_LINE_SECRET',  // From Copilot Studio
  }
};
```

Replace:
- `YOUR_CLIENT_ID` with your Azure app's client ID
- `YOUR_TENANT_ID` with your Azure tenant ID
- `YOUR_DIRECT_LINE_SECRET` with your Copilot Studio Direct Line secret

## Installation

Install dependencies using Yarn:

```bash
yarn install
```

Or using npm:

```bash
npm install
```

## Running the Application

Start the development server:

```bash
yarn dev
```

Or using npm:

```bash
npm run dev
```

Navigate to `http://localhost:5173/` in your browser.

## Usage

1. Click **"Sign in with Microsoft"** to authenticate
2. Sign in with your Azure AD credentials
3. After successful authentication, the webchat interface will load
4. Start chatting with your Copilot Studio bot

## Project Structure

```
src/
├── components/
│   ├── Header.tsx          # Header with auth buttons
│   ├── Header.css          # Header styles
│   ├── WebChat.tsx         # WebChat integration component
│   └── WebChat.css         # WebChat styles
├── authConfig.ts           # MSAL configuration
├── config.ts               # Environment configuration
├── App.tsx                 # Main app component
├── App.css                 # App styles
├── main.tsx                # Application entry point with MSAL provider
└── index.css               # Global styles
```

## Key Dependencies

- **react**: React library
- **@azure/msal-react**: Microsoft Authentication Library for React
- **@azure/msal-browser**: MSAL browser authentication
- **vite**: Next-generation frontend tooling
- **Bot Framework WebChat**: Loaded from CDN

## Troubleshooting

### Authentication Issues

- Verify your client ID and tenant ID are correct
- Ensure redirect URI matches exactly in Azure portal (`http://localhost:5173`)
- Check that the app registration has appropriate API permissions

### WebChat Issues

- Verify Direct Line secret is correct and active
- Check browser console for connection errors
- Ensure your Copilot Studio bot is published

### CORS Errors

- Direct Line should not have CORS issues as it's designed for web apps
- If you encounter CORS errors, check your bot configuration

## Building for Production

To build the project for production:

```bash
yarn build
```

Or:

```bash
npm run build
```

The build artifacts will be stored in the `dist/` directory.

**Important for Production:**

1. Create a production configuration file or use environment variables
2. Update Azure app registration with production redirect URI
3. Use production Direct Line secrets
4. Never commit secrets to version control
5. Consider using environment variables with `.env` files (see Vite documentation)

### Environment Variables (Optional)

You can use Vite's environment variables for better configuration management:

Create a `.env.local` file:

```
VITE_AZURE_CLIENT_ID=your_client_id
VITE_AZURE_TENANT_ID=your_tenant_id
VITE_DIRECT_LINE_SECRET=your_secret
```

Then update `src/config.ts` to use these:

```typescript
export const config = {
  azure: {
    clientId: import.meta.env.VITE_AZURE_CLIENT_ID || 'YOUR_CLIENT_ID',
    authority: `https://login.microsoftonline.com/${import.meta.env.VITE_AZURE_TENANT_ID || 'YOUR_TENANT_ID'}`,
    redirectUri: window.location.origin,
  },
  copilotStudio: {
    directLineSecret: import.meta.env.VITE_DIRECT_LINE_SECRET || 'YOUR_DIRECT_LINE_SECRET',
  }
};
```

## Additional Resources

- [Azure Entra ID Documentation](https://docs.microsoft.com/azure/active-directory/)
- [MSAL React Documentation](https://github.com/AzureAD/microsoft-authentication-library-for-js/tree/dev/lib/msal-react)
- [Copilot Studio Documentation](https://docs.microsoft.com/power-virtual-agents/)
- [Bot Framework WebChat](https://github.com/microsoft/BotFramework-WebChat)
- [Vite Documentation](https://vitejs.dev/)
- [React Documentation](https://react.dev/)

## License

This project was generated using Vite with React TypeScript template.
