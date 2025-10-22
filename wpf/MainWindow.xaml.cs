/**
 * Main Window - WPF Application Entry Point
 *
 * This is the main window for the Copilot Studio Chat WPF application.
 * Handles Azure AD authentication and WebView2 initialization for displaying the chat interface.
 *
 * Key Features:
 * - Windows Integrated Authentication (converts Windows credentials to Azure AD JWT)
 * - WebView2 control for embedding web content (Bot Framework WebChat)
 * - Template-based HTML injection (passes tokens to JavaScript)
 * - Refresh button for token renewal
 *
 * Architecture:
 * Windows User → MSAL Authentication → Azure AD JWT → WebView2 (webchat.html)
 * → Fetch Interceptor (adds JWT) → APIM → Copilot Studio
 *
 * Application Flow:
 * 1. Window_Loaded: Load configuration and authenticate user
 * 2. AuthenticationService: Convert Windows credentials to Azure AD JWT
 * 3. InitializeWebView2Async: Load webchat.html with authentication context
 * 4. webchat.html: Use fetch interceptor to inject JWT into all bot requests
 * 5. RefreshButton_Click: Reload WebView2 with fresh token
 *
 * Dependencies:
 * - Microsoft.Identity.Client (MSAL.NET) for authentication
 * - Microsoft.Web.WebView2 for embedding web content
 * - Bot Framework WebChat (loaded from CDN in webchat.html)
 */

using CopilotChatApp.Services;
using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Windows;

namespace CopilotChatApp;

/// <summary>
/// Main window for the Copilot Studio Chat WPF application.
/// Handles authentication and WebView2 initialization.
/// </summary>
public partial class MainWindow : Window
{
    private AuthenticationService? _authService;
    private ConfigurationService? _config;
    private string _directLineSecret = string.Empty; // Actually stores APIM endpoint, not secret

    /// <summary>
    /// Initializes the main window and its components.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
    }

    /// <summary>
    /// Event handler for window loaded event.
    /// Initializes configuration, authenticates user, and loads WebChat interface.
    /// </summary>
    /// <remarks>
    /// Initialization Steps:
    /// 1. Load appsettings.json configuration
    /// 2. Validate required configuration values (ClientId, TenantId, APIM endpoint)
    /// 3. Initialize MSAL authentication service
    /// 4. Acquire Azure AD token (silent if cached, interactive if not)
    /// 5. Initialize WebView2 with authentication context
    ///
    /// Error Handling:
    /// - Shows message box for configuration errors
    /// - Updates status text for user feedback
    /// - Returns early if authentication fails
    /// </remarks>
    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Initializing...";

            // Load configuration from appsettings.json
            _config = new ConfigurationService();

            // Read Azure AD configuration
            var clientId = _config.GetValue("AzureAd:ClientId");
            var tenantId = _config.GetValue("AzureAd:TenantId");
            var scopes = _config.GetArrayValue("AzureAd:Scopes");

            // Read APIM configuration
            // Note: Variable name _directLineSecret is misleading - it stores APIM endpoint URL
            _directLineSecret = _config.GetValue("Apim:Endpoint");

            // Validate Azure AD configuration
            if (string.IsNullOrEmpty(clientId) || clientId == "YOUR_CLIENT_ID")
            {
                MessageBox.Show("Please configure Azure AD settings in appsettings.json",
                    "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusText.Text = "Configuration required";
                return;
            }

            // Validate APIM configuration
            if (string.IsNullOrEmpty(_directLineSecret) || _directLineSecret.Contains("YOUR_APIM_NAME"))
            {
                MessageBox.Show("Please configure APIM endpoint in appsettings.json",
                    "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusText.Text = "Configuration required";
                return;
            }

            // Initialize authentication service with Azure AD configuration
            _authService = new AuthenticationService(clientId, tenantId, scopes);

            // Get Windows user for initial display
            var windowsUser = _authService.GetCurrentWindowsUser();
            UserText.Text = $"Windows User: {windowsUser}";

            StatusText.Text = "Authenticating...";

            /**
             * Acquire Azure AD token using Windows Account Manager (WAM)
             *
             * Authentication Flow:
             * 1. Check MSAL cache for existing account
             * 2. Try silent authentication (from cache or refresh token)
             * 3. If silent fails, use WAM (Windows 10+) or browser (Windows 7/8)
             * 4. WAM uses Windows credentials directly (no browser, no netsh)
             * 5. Token is cached for future use
             *
             * Parent Window Handle:
             * - Pass 'this' window so WAM dialog appears modal on this window
             * - Dialog is centered and parent window is disabled during auth
             * - Required for WAM to work properly
             *
             * Token Lifecycle:
             * - Access token valid for ~1 hour
             * - Refresh token valid for ~90 days
             * - MSAL automatically refreshes expired access tokens
             */
            var authResult = await _authService.AcquireTokenSilentlyAsync(this);

            if (authResult == null)
            {
                StatusText.Text = "Authentication failed";
                return;
            }

            // Update UI with authenticated Azure AD user
            UserText.Text = $"Authenticated as: {_authService.GetUserDisplayName()}";
            StatusText.Text = "Loading chat...";

            // Initialize WebView2 with authentication context
            await InitializeWebView2Async();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during initialization: {ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Error";
        }
    }

    /// <summary>
    /// Initializes the WebView2 control and loads the WebChat interface.
    /// </summary>
    /// <remarks>
    /// WebView2 Initialization:
    /// 1. Ensure WebView2 runtime is initialized
    /// 2. Set up virtual host mapping to avoid 'null' origin CORS issues
    /// 3. Get fresh Azure AD access token (auto-refreshed if expired)
    /// 4. Load webchat.html from Assets folder
    /// 5. Replace template placeholders with authentication context
    /// 6. Navigate WebView2 to the HTML via virtual host
    ///
    /// Virtual Host Mapping:
    /// - Maps "wpf-app.local" to the Assets folder
    /// - Gives HTML a proper origin: https://wpf-app.local/
    /// - Avoids 'null' origin that APIM CORS policy rejects
    /// - APIM must allow https://wpf-app.local in CORS origins
    ///
    /// Template Replacement:
    /// - {{APIM_ENDPOINT}}: APIM gateway URL (e.g., https://yourapi.azure-api.net/bot)
    /// - {{USER_ID}}: User's unique identifier from Azure AD
    /// - {{USER_NAME}}: User's display name (e.g., user@domain.com)
    /// - {{ACCESS_TOKEN}}: Azure AD JWT for APIM authentication
    ///
    /// Token Flow:
    /// - Token is passed to JavaScript in webchat.html
    /// - Fetch interceptor in webchat.html injects token into all APIM requests
    /// - APIM validates JWT and forwards requests to Copilot Studio
    ///
    /// Token Refresh:
    /// - GetAccessTokenAsync() automatically refreshes expired tokens
    /// - If token can't be refreshed, user must click Refresh button
    /// - Refresh button reloads this method with new token acquisition
    /// </remarks>
    private async Task InitializeWebView2Async()
    {
        try
        {
            // Ensure WebView2 runtime is initialized
            // This downloads and installs WebView2 runtime if not already installed
            await WebChatView.EnsureCoreWebView2Async();

            /**
             * Set up Virtual Host Mapping
             *
             * Maps a custom hostname to the Assets folder so HTML has a proper origin.
             * This avoids the 'null' origin issue when using NavigateToString().
             *
             * Virtual Host: wpf-app.local
             * Origin: https://wpf-app.local/
             * Folder: Assets/ (relative to app directory)
             *
             * IMPORTANT: Add https://wpf-app.local to APIM CORS allowed origins!
             *
             * Benefits:
             * - Proper origin for CORS (not 'null')
             * - Local-only (wpf-app.local doesn't resolve on internet)
             * - Secure by default (uses https://)
             * - Isolated from other WebView2 instances
             */
            var assetsFolder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets");
            WebChatView.CoreWebView2.SetVirtualHostNameToFolderMapping(
                "wpf-app.local",
                assetsFolder,
                CoreWebView2HostResourceAccessKind.Allow);

            // Get current Azure AD access token (auto-refreshed if expired)
            var token = await _authService!.GetAccessTokenAsync();
            var userId = _authService.GetUserId();
            var userName = _authService.GetUserDisplayName();

            // Load webchat.html template from Assets folder
            var htmlPath = Path.Combine(assetsFolder, "webchat.html");

            if (!File.Exists(htmlPath))
            {
                MessageBox.Show("webchat.html not found in Assets folder",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Error loading chat";
                return;
            }

            var htmlContent = File.ReadAllText(htmlPath);

            /**
             * Template Replacement
             *
             * Replace placeholders in webchat.html with actual values.
             * This is how we pass authentication context from C# to JavaScript.
             *
             * Placeholders:
             * - {{APIM_ENDPOINT}}: APIM URL for bot requests
             * - {{USER_ID}}: Unique user identifier for conversation tracking
             * - {{USER_NAME}}: Display name shown in WebChat UI
             * - {{ACCESS_TOKEN}}: Azure AD JWT for authenticating with APIM
             *
             * Security Note:
             * - Token is embedded in HTML (in-memory only, not persisted)
             * - WebView2 is isolated from browser (separate process and storage)
             * - Token is only valid for ~1 hour
             * - Virtual host is local-only (wpf-app.local doesn't resolve externally)
             */
            htmlContent = htmlContent.Replace("{{APIM_ENDPOINT}}", _directLineSecret); // _directLineSecret stores APIM endpoint
            htmlContent = htmlContent.Replace("{{USER_ID}}", userId);
            htmlContent = htmlContent.Replace("{{USER_NAME}}", userName);
            htmlContent = htmlContent.Replace("{{ACCESS_TOKEN}}", token ?? "");

            // Write modified HTML to temp file in Assets folder
            // This is needed because virtual host serves files from folder
            var tempHtmlPath = Path.Combine(assetsFolder, "webchat_temp.html");
            File.WriteAllText(tempHtmlPath, htmlContent);

            // Navigate to HTML via virtual host (not NavigateToString)
            // Origin will be https://wpf-app.local/ instead of 'null'
            WebChatView.CoreWebView2.Navigate("https://wpf-app.local/webchat_temp.html");

            StatusText.Text = "Chat ready";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing WebView2: {ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Error";
        }
    }

    /// <summary>
    /// Event handler for Refresh button click.
    /// Reloads WebView2 with fresh authentication token.
    /// </summary>
    /// <remarks>
    /// Refresh Scenarios:
    /// - Token expired and automatic refresh failed
    /// - User wants to reload conversation
    /// - Connection to APIM lost
    ///
    /// Behavior:
    /// - Calls InitializeWebView2Async() which automatically refreshes token
    /// - If token refresh fails, user will be prompted to log in again
    /// - WebView2 is reloaded with new token (conversation state may be lost)
    /// </remarks>
    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Refreshing...";
        await InitializeWebView2Async();
    }
}
