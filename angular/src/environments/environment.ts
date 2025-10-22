export const environment = {
  production: false,
  azure: {
    // Azure Entra ID (formerly Azure AD) configuration
    clientId: 'YOUR_CLIENT_ID', // Replace with your Azure app registration client ID
    authority: 'https://login.microsoftonline.com/YOUR_TENANT_ID', // Replace with your tenant ID
    redirectUri: 'http://localhost:4200',
    scopes: [
      'api://YOUR_CLIENT_ID/access_as_user', // API scopes for APIM access
      'https://graph.microsoft.com/Sites.ReadWrite.All', // SharePoint sites access
      'https://graph.microsoft.com/Files.ReadWrite.All' // SharePoint files access
    ]
  },
  apim: {
    // Azure API Management endpoint
    endpoint: 'https://YOUR_APIM_NAME.azure-api.net/bot', // Replace with your APIM endpoint
    // Direct Line secret is now stored securely in APIM, not in the app
  }
};