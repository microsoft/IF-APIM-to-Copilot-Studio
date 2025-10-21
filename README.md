# Copilot Studio Integration Demos

A comprehensive collection of demo applications showcasing how to integrate **Microsoft Copilot Studio** with various application platforms and frameworks. Each demo implements Azure Entra ID (formerly Azure AD) authentication and establishes a connection to Copilot Studio using the Direct Line channel.

## Overview

This repository contains **five complete demo applications**, each built with a different technology stack, demonstrating best practices for integrating conversational AI into your applications:

- **Angular** - Modern web application using Angular framework
- **React** - Single-page application built with React and Vite
- **ASP.NET Core MVC** - Server-side web application with MVC pattern
- **WPF** - Windows desktop application with integrated authentication
- **dotnetcore** - Console application for terminal-based chatbot interaction

All applications share common functionality:
- User authentication via Azure Entra ID
- Copilot Studio chatbot integration via Direct Line
- Secure credential handling and token management
- Single Sign-On (SSO) capabilities where applicable

## Demo Applications

### 1. Angular Application (`/angular`)

**Single-page web application built with Angular**

- **Framework**: Angular 19
- **Authentication**: MSAL Angular (@azure/msal-angular)
- **UI**: Modern, responsive design
- **Port**: http://localhost:4200

A clean, modern web application demonstrating how to integrate Copilot Studio into Angular applications. Features Azure Entra ID authentication with MSAL and seamless webchat integration.

[View Angular README →](./angular/README.md)

### 2. React Application (`/react`)

**Single-page web application built with React**

- **Framework**: React 18 + Vite
- **Authentication**: MSAL React (@azure/msal-react)
- **UI**: Clean, component-based architecture
- **Port**: http://localhost:5173

A React-based implementation showcasing Copilot Studio integration with modern React patterns, hooks, and TypeScript. Built with Vite for fast development experience.

[View React README →](./react/README.md)

### 3. ASP.NET Core MVC Application (`/mvc`)

**Server-side web application with MVC pattern**

- **Framework**: ASP.NET Core 8.0 MVC
- **Authentication**: Microsoft.Identity.Web (OpenID Connect)
- **UI**: Bootstrap-based responsive design
- **Port**: https://localhost:7xxx (HTTPS)

A traditional server-side MVC application demonstrating enterprise-grade authentication and Copilot Studio integration. Features session management and server-side configuration handling.

[View MVC README →](./mvc/README.md)

### 4. WPF Desktop Application (`/wpf`)

**Windows desktop application with integrated authentication**

- **Framework**: WPF (.NET 8.0)
- **Authentication**: MSAL.NET with Windows Integrated Auth
- **UI**: WebView2-embedded chat interface
- **Platform**: Windows 10+ (version 1803 or later)

A Windows desktop application featuring **automatic Single Sign-On** using Windows Integrated Authentication. The app automatically authenticates the current Windows user and passes their credentials to Copilot Studio.

**Special Features**:
- Windows Integrated Authentication (automatic SSO)
- Token-based authentication passed to bot
- WebView2 for seamless browser-based chat experience
- Native Windows application experience

[View WPF README →](./wpf/README.md)

### 5. .NET Core Console Application (`/dotnetcore`)

**Command-line chatbot interface**

- **Framework**: .NET Core 8.0 Console
- **Authentication**: MSAL.NET with device code flow
- **Interface**: Terminal/console-based chat
- **Platform**: Cross-platform (Windows, macOS, Linux)

A console application that brings Copilot Studio to the terminal. Features interactive authentication, continuous chat loop, and SSO token passing. Type messages and receive responses directly in your terminal. Type `exit` to quit.

**Special Features**:
- Interactive command-line chat experience
- Automatic token refresh
- Context preservation across conversation
- Cross-platform compatibility

[View .NET Core Console README →](./dotnetcore/README.md)

## Architecture & Common Patterns

All demo applications follow these architectural patterns:

### Authentication Flow

1. **User Authentication**: User authenticates with Azure Entra ID
2. **Token Acquisition**: Application obtains access token via MSAL
3. **Copilot Connection**: Application connects to Copilot Studio via Direct Line
4. **SSO (where applicable)**: Access token passed to Copilot Studio for seamless authentication

### Technology Stack

| Component | Technology |
|-----------|------------|
| **Authentication** | Azure Entra ID (formerly Azure AD) |
| **Auth Library** | MSAL (Microsoft Authentication Library) |
| **Bot Integration** | Bot Framework Direct Line API |
| **Chatbot Platform** | Microsoft Copilot Studio |
| **Token Management** | Silent token refresh with fallback |

### Direct Line Integration

All applications use the **Direct Line channel** to communicate with Copilot Studio:

- **Connection Method**: Secret-based Direct Line authentication
- **Message Format**: Bot Framework Activity protocol
- **User Context**: User ID and name passed with each message
- **SSO Token**: Access token passed via `webchat/join` event (WPF, Console)

## Prerequisites

Before running any of these applications, you'll need:

### 1. Azure Entra ID App Registration

- An **Azure subscription**
- A **registered application** in Azure Entra ID
- **Client ID** and **Tenant ID** from your app registration
- Appropriate **redirect URIs** configured for your chosen platform:
  - Angular SPA: `http://localhost:4200`
  - React SPA: `http://localhost:5173`
  - MVC Web: `https://localhost:7xxx/signin-oidc`
  - WPF Desktop: Public client/native
  - Console: Public client/native

### 2. Microsoft Copilot Studio Bot

- A **Copilot Studio** bot (create at [copilotstudio.microsoft.com](https://copilotstudio.microsoft.com))
- **Direct Line channel** enabled
- **Direct Line secret key**

### 3. Development Tools

Depending on which demo you want to run:

- **Node.js** (v18+) - for Angular and React apps
- **.NET 8.0 SDK** - for MVC, WPF, and Console apps
- **Visual Studio** or **VS Code** - recommended IDEs
- **Windows 10+** - required for WPF app only

## Quick Start

### Common Setup Steps

1. **Clone this repository**
   ```bash
   git clone <repository-url>
   cd apim-copilot-studio
   ```

2. **Register an Azure Entra ID application**
   - Go to [Azure Portal](https://portal.azure.com)
   - Navigate to **Azure Active Directory** > **App registrations** > **New registration**
   - Configure redirect URIs based on which demo you're running
   - Note your **Client ID** and **Tenant ID**

3. **Configure Copilot Studio**
   - Go to [Copilot Studio](https://copilotstudio.microsoft.com)
   - Create or open your bot
   - Navigate to **Channels** > **Direct Line**
   - Enable the channel and copy a **Secret key**

4. **Choose a demo and configure it**
   - Navigate to the desired demo folder
   - Update configuration files with your Azure and Copilot Studio credentials
   - Follow the specific README for that demo

### Running Individual Demos

#### Angular
```bash
cd angular
npm install
# Update src/environments/environment.ts with your credentials
npm start
```

#### React
```bash
cd react
npm install
# Update src/config.ts with your credentials
npm run dev
```

#### ASP.NET Core MVC
```bash
cd mvc
# Update appsettings.json with your credentials
dotnet run
```

#### WPF Desktop
```bash
cd wpf
# Update appsettings.json with your credentials
dotnet run
```

#### .NET Core Console
```bash
cd dotnetcore
# Update appsettings.json with your credentials
dotnet run
```

## Configuration

Each application requires similar configuration values. Here's what you'll need to provide:

### Azure Entra ID Configuration

```json
{
  "ClientId": "YOUR_APPLICATION_CLIENT_ID",
  "TenantId": "YOUR_TENANT_ID",
  "Authority": "https://login.microsoftonline.com/YOUR_TENANT_ID"
}
```

### Copilot Studio Configuration

```json
{
  "DirectLineSecret": "YOUR_DIRECT_LINE_SECRET"
}
```

**Important**: Never commit your actual credentials to source control. Use environment variables or Azure Key Vault for production deployments.

## Project Structure

```
apim-copilot-studio/
├── README.md                    # This file
├── .gitignore                   # Git ignore rules
├── angular/                     # Angular demo application
│   ├── src/
│   ├── package.json
│   └── README.md
├── react/                       # React demo application
│   ├── src/
│   ├── package.json
│   └── README.md
├── mvc/                         # ASP.NET Core MVC demo
│   ├── Controllers/
│   ├── Views/
│   ├── appsettings.json
│   └── README.md
├── wpf/                         # WPF desktop demo
│   ├── Services/
│   ├── Assets/
│   ├── appsettings.json
│   └── README.md
└── dotnetcore/                  # Console application demo
    ├── Services/
    ├── Program.cs
    ├── appsettings.json
    └── README.md
```

## Features Comparison

| Feature | Angular | React | MVC | WPF | Console |
|---------|---------|-------|-----|-----|---------|
| **Platform** | Web | Web | Web | Desktop | Terminal |
| **Authentication** | MSAL Browser | MSAL Browser | MSAL Web | MSAL Desktop | MSAL Desktop |
| **UI Type** | SPA | SPA | Server-rendered | Native Windows | CLI |
| **SSO Token Passing** | ✓ | ✓ | ✓ | ✓ | ✓ |
| **Windows Integrated Auth** | ✗ | ✗ | ✗ | ✓ | ✗ |
| **Cross-Platform** | ✓ | ✓ | ✓ | ✗ (Windows only) | ✓ |
| **Offline Capable** | Limited | Limited | ✗ | ✓ | ✓ |
| **Development Server** | ✓ | ✓ | ✓ | ✗ | ✗ |

## Security Considerations

- **Never commit credentials**: Use `.gitignore` to exclude configuration files with secrets
- **Use HTTPS in production**: All web apps should use HTTPS in production
- **Token storage**: MSAL handles secure token caching automatically
- **Secret management**: Use Azure Key Vault for production deployments
- **CORS configuration**: Configure Copilot Studio's allowed origins properly
- **Token refresh**: All apps implement automatic token refresh

## Troubleshooting

### Common Issues

**Authentication fails**
- Verify your Client ID and Tenant ID are correct
- Check that redirect URIs match exactly in Azure portal
- Ensure the app registration has required API permissions

**Copilot Studio doesn't respond**
- Verify the Direct Line secret is correct and not expired
- Check that the Direct Line channel is enabled in Copilot Studio
- Ensure your bot is published in Copilot Studio

**CORS errors (web apps)**
- Direct Line handles CORS automatically
- Ensure you're not mixing HTTP/HTTPS incorrectly

**Build errors**
- Make sure you have the correct SDK/Node.js version installed
- Run `npm install` or `dotnet restore` to install dependencies
- Check individual project READMEs for specific requirements

## Additional Resources

### Microsoft Documentation

- [Microsoft Copilot Studio](https://docs.microsoft.com/power-virtual-agents/)
- [Azure Entra ID](https://docs.microsoft.com/azure/active-directory/)
- [MSAL Overview](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)
- [Bot Framework Direct Line API](https://docs.microsoft.com/azure/bot-service/rest-api/bot-framework-rest-direct-line-3-0-concepts)

### Related Technologies

- [Angular](https://angular.io/)
- [React](https://react.dev/)
- [ASP.NET Core](https://docs.microsoft.com/aspnet/core/)
- [WPF](https://docs.microsoft.com/dotnet/desktop/wpf/)
- [.NET](https://dotnet.microsoft.com/)

## Contributing

This repository contains demonstration applications for educational purposes. Each application is self-contained and can be used as a starting point for your own Copilot Studio integration.

## License

This sample code is provided as-is for demonstration purposes.

## Support

For issues specific to:
- **Azure Entra ID**: Check [Azure AD documentation](https://docs.microsoft.com/azure/active-directory/)
- **Copilot Studio**: Visit [Copilot Studio community](https://powerusers.microsoft.com/t5/Microsoft-Copilot-Studio/ct-p/PVACommunity)
- **MSAL**: See [MSAL documentation](https://docs.microsoft.com/azure/active-directory/develop/msal-overview)

## Getting Help

Each demo application has its own detailed README with specific setup instructions, troubleshooting tips, and example usage. Please refer to the individual README files for detailed information:

- [Angular README](./angular/README.md)
- [React README](./react/README.md)
- [MVC README](./mvc/README.md)
- [WPF README](./wpf/README.md)
- [.NET Core Console README](./dotnetcore/README.md)

---

**Happy coding!** Choose the demo that best fits your technology stack and start building intelligent conversational experiences with Microsoft Copilot Studio.
