export const environment = {
  production: false,
  azure: {
    // Azure Entra ID (formerly Azure AD) configuration
    clientId: 'YOUR_CLIENT_ID', // Replace with your Azure app registration client ID
    authority: 'https://login.microsoftonline.com/YOUR_TENANT_ID', // Replace with your tenant ID
    redirectUri: 'http://localhost:4200',
  },
  copilotStudio: {
    // Direct Line secret from Copilot Studio
    directLineSecret: 'YOUR_DIRECT_LINE_SECRET', // Replace with your Direct Line secret
  }
};
