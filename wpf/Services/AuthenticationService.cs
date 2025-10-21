using Microsoft.Identity.Client;
using System.Security.Principal;
using System.Windows;

namespace CopilotChatApp.Services;

public class AuthenticationService
{
    private readonly IPublicClientApplication _msalClient;
    private readonly string[] _scopes;
    private AuthenticationResult? _authResult;

    public AuthenticationService(string clientId, string tenantId, string[] scopes)
    {
        _scopes = scopes;

        // Build MSAL Public Client Application for Windows Integrated Auth
        _msalClient = PublicClientApplicationBuilder
            .Create(clientId)
            .WithAuthority($"https://login.microsoftonline.com/{tenantId}")
            .WithDefaultRedirectUri()
            .Build();
    }

    /// <summary>
    /// Gets the current Windows user principal name
    /// </summary>
    public string GetCurrentWindowsUser()
    {
        var identity = WindowsIdentity.GetCurrent();
        return identity.Name;
    }

    /// <summary>
    /// Acquires token using Windows Integrated Authentication (SSO)
    /// </summary>
    public async Task<AuthenticationResult?> AcquireTokenSilentlyAsync()
    {
        try
        {
            // Get the current Windows user UPN
            var windowsUser = GetCurrentWindowsUser();

            // Try to get accounts from cache
            var accounts = await _msalClient.GetAccountsAsync();
            var account = accounts.FirstOrDefault();

            if (account != null)
            {
                // Try silent authentication first
                try
                {
                    _authResult = await _msalClient
                        .AcquireTokenSilent(_scopes, account)
                        .ExecuteAsync();

                    return _authResult;
                }
                catch (MsalUiRequiredException)
                {
                    // Silent authentication failed, fall through to interactive
                }
            }

            // Use Windows Integrated Authentication
            _authResult = await AcquireTokenInteractiveAsync();
            return _authResult;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Authentication error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
    }

    /// <summary>
    /// Acquires token interactively (with browser)
    /// </summary>
    public async Task<AuthenticationResult?> AcquireTokenInteractiveAsync()
    {
        try
        {
            _authResult = await _msalClient
                .AcquireTokenInteractive(_scopes)
                .WithPrompt(Prompt.SelectAccount)
                .ExecuteAsync();

            return _authResult;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Interactive authentication error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
    }

    /// <summary>
    /// Gets the access token for the bot
    /// </summary>
    public async Task<string?> GetAccessTokenAsync()
    {
        if (_authResult == null || _authResult.ExpiresOn < DateTimeOffset.Now)
        {
            _authResult = await AcquireTokenSilentlyAsync();
        }

        return _authResult?.AccessToken;
    }

    /// <summary>
    /// Gets the user's display name
    /// </summary>
    public string GetUserDisplayName()
    {
        return _authResult?.Account?.Username ?? GetCurrentWindowsUser();
    }

    /// <summary>
    /// Gets the user's unique identifier
    /// </summary>
    public string GetUserId()
    {
        return _authResult?.Account?.HomeAccountId?.Identifier ?? GetCurrentWindowsUser();
    }
}
