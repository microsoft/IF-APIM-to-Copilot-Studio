using CopilotChatApp.Services;
using Microsoft.Web.WebView2.Core;
using System.IO;
using System.Windows;

namespace CopilotChatApp;

/// <summary>
/// Interaction logic for MainWindow.xaml
/// </summary>
public partial class MainWindow : Window
{
    private AuthenticationService? _authService;
    private ConfigurationService? _config;
    private string _directLineSecret = string.Empty;

    public MainWindow()
    {
        InitializeComponent();
    }

    private async void Window_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            StatusText.Text = "Initializing...";

            // Load configuration
            _config = new ConfigurationService();

            var clientId = _config.GetValue("AzureAd:ClientId");
            var tenantId = _config.GetValue("AzureAd:TenantId");
            var scopes = _config.GetArrayValue("AzureAd:Scopes");
            _directLineSecret = _config.GetValue("Apim:Endpoint");

            // Validate configuration
            if (string.IsNullOrEmpty(clientId) || clientId == "YOUR_CLIENT_ID")
            {
                MessageBox.Show("Please configure Azure AD settings in appsettings.json",
                    "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusText.Text = "Configuration required";
                return;
            }

            if (string.IsNullOrEmpty(_directLineSecret) || _directLineSecret.Contains("YOUR_APIM_NAME"))
            {
                MessageBox.Show("Please configure APIM endpoint in appsettings.json",
                    "Configuration Error", MessageBoxButton.OK, MessageBoxImage.Warning);
                StatusText.Text = "Configuration required";
                return;
            }

            // Initialize authentication service
            _authService = new AuthenticationService(clientId, tenantId, scopes);

            // Get Windows user
            var windowsUser = _authService.GetCurrentWindowsUser();
            UserText.Text = $"Windows User: {windowsUser}";

            StatusText.Text = "Authenticating...";

            // Acquire token using Windows credentials
            var authResult = await _authService.AcquireTokenSilentlyAsync();

            if (authResult == null)
            {
                StatusText.Text = "Authentication failed";
                return;
            }

            // Update UI with authenticated user
            UserText.Text = $"Authenticated as: {_authService.GetUserDisplayName()}";
            StatusText.Text = "Loading chat...";

            // Initialize WebView2
            await InitializeWebView2Async();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error during initialization: {ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Error";
        }
    }

    private async Task InitializeWebView2Async()
    {
        try
        {
            // Ensure WebView2 is initialized
            await WebChatView.EnsureCoreWebView2Async();

            // Get the access token
            var token = await _authService!.GetAccessTokenAsync();
            var userId = _authService.GetUserId();
            var userName = _authService.GetUserDisplayName();

            // Load the webchat HTML
            var htmlPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Assets", "webchat.html");

            if (!File.Exists(htmlPath))
            {
                MessageBox.Show("webchat.html not found in Assets folder",
                    "Error", MessageBoxButton.OK, MessageBoxImage.Error);
                StatusText.Text = "Error loading chat";
                return;
            }

            var htmlContent = File.ReadAllText(htmlPath);

            // Replace placeholders with actual values
            htmlContent = htmlContent.Replace("{{APIM_ENDPOINT}}", _directLineSecret); // _directLineSecret now holds APIM endpoint
            htmlContent = htmlContent.Replace("{{USER_ID}}", userId);
            htmlContent = htmlContent.Replace("{{USER_NAME}}", userName);
            htmlContent = htmlContent.Replace("{{ACCESS_TOKEN}}", token ?? "");

            // Navigate to the HTML content
            WebChatView.NavigateToString(htmlContent);

            StatusText.Text = "Chat ready";
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Error initializing WebView2: {ex.Message}",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            StatusText.Text = "Error";
        }
    }

    private async void RefreshButton_Click(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Refreshing...";
        await InitializeWebView2Async();
    }
}
