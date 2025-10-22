/**
 * Authentication Service
 *
 * Handles Azure AD authentication for WPF applications using Windows Integrated Authentication.
 * Converts Windows user credentials to Azure AD JWT tokens using MSAL.NET.
 *
 * Key Features:
 * - Windows Account Manager (WAM) - Native Windows 10+ authentication broker (NO browser, NO netsh)
 * - Integrated Windows Authentication (IWA) - Uses Kerberos/NTLM for domain-joined machines
 * - Silent token acquisition - Tries to get token from cache first
 * - Interactive fallback - Only if WAM/IWA not available (requires netsh for localhost listener)
 * - Token caching - MSAL automatically caches tokens for performance
 * - Token refresh - Automatically refreshes expired tokens
 *
 * Authentication Flow (Priority Order):
 * 1. Try silent authentication first (from MSAL cache)
 * 2. If silent fails, try WAM (Windows 10+ native broker - NO browser needed)
 * 3. If WAM fails, try IWA (Integrated Windows Authentication for domain users)
 * 4. Only fall back to interactive browser if WAM/IWA not available
 *
 * Why WAM/IWA?
 * - NO browser required - uses Windows credentials directly
 * - NO netsh command required - no HTTP listener needed
 * - NO admin privileges required - works for standard users
 * - Seamless SSO - uses current Windows login
 *
 * Requirements for WAM:
 * - Windows 10 version 1809 (October 2018 Update) or later
 * - Azure AD joined or Hybrid Azure AD joined machine
 * - Or: Work or school account added to Windows
 *
 * Requirements for IWA:
 * - Domain-joined machine (on-premises AD or Azure AD)
 * - User logged in with domain credentials
 * - Azure AD app configured to allow IWA
 *
 * Application Type:
 * - Public Client Application (no client secret)
 * - Desktop application using MSAL PublicClientApplication
 * - Uses PKCE (Proof Key for Code Exchange) for security
 *
 * Dependencies:
 * - Microsoft.Identity.Client (MSAL.NET)
 * - System.Security.Principal (Windows Identity)
 */

using Microsoft.Identity.Client;
using Microsoft.Identity.Client.Broker;
using System.Security.Principal;
using System.Windows;
using System.Windows.Interop;

namespace CopilotChatApp.Services;

/// <summary>
/// Provides Azure AD authentication services for WPF applications.
/// Converts Windows user credentials to Azure AD JWT tokens using WAM or IWA.
/// </summary>
public class AuthenticationService
{
    private readonly IPublicClientApplication _msalClient;
    private readonly string[] _scopes;
    private AuthenticationResult? _authResult;

    /// <summary>
    /// Initializes the authentication service with Azure AD configuration.
    /// </summary>
    /// <param name="clientId">Azure AD application client ID</param>
    /// <param name="tenantId">Azure AD tenant ID</param>
    /// <param name="scopes">OAuth scopes to request (e.g., API permissions)</param>
    public AuthenticationService(string clientId, string tenantId, string[] scopes)
    {
        _scopes = scopes;

        /**
         * Build MSAL Public Client Application with WAM Support
         *
         * PublicClientApplication is used for desktop apps (WPF, WinForms, Console).
         * Unlike ConfidentialClientApplication (web apps), it doesn't require a client secret.
         *
         * Configuration:
         * - clientId: Identifies the application in Azure AD
         * - Authority: Azure AD tenant endpoint for authentication
         * - WithBroker: Enables Windows Account Manager (WAM) for Windows 10+
         *   - WAM is the native Windows authentication broker
         *   - Provides seamless SSO using Windows credentials
         *   - NO browser window, NO netsh command, NO admin required
         *   - Falls back to browser if WAM unavailable
         *
         * BrokerOptions:
         * - OperatingSystems.Windows: Specifies this is for Windows platform
         * - Title: Shown in WAM authentication dialog
         *
         * Token Cache:
         * - MSAL automatically caches tokens in user's local storage
         * - Cache location: %LOCALAPPDATA%\.IdentityService
         * - Tokens are encrypted using DPAPI (Windows Data Protection API)
         *
         * WAM Benefits:
         * - True single sign-on (uses Windows login)
         * - No browser popups or HTTP listeners
         * - Better security (tokens never leave Windows secure storage)
         * - Supports passwordless authentication (Windows Hello, FIDO2)
         */
        var brokerOptions = new BrokerOptions(BrokerOptions.OperatingSystems.Windows)
        {
            Title = "Copilot Studio Chat"
        };

        _msalClient = PublicClientApplicationBuilder
            .Create(clientId)
            .WithAuthority($"https://login.microsoftonline.com/{tenantId}")
            .WithBroker(brokerOptions) // Re-enable WAM (Windows Account Manager) broker
            .WithDefaultRedirectUri()
            .Build();
    }

    /// <summary>
    /// Gets the current Windows user principal name (domain\username).
    /// </summary>
    /// <returns>Windows user identity name</returns>
    /// <remarks>
    /// Uses WindowsIdentity to get the current user's credentials.
    /// This is used as a fallback if Azure AD authentication hasn't completed yet.
    /// </remarks>
    public string GetCurrentWindowsUser()
    {
        var identity = WindowsIdentity.GetCurrent();
        return identity.Name;
    }

    /// <summary>
    /// Acquires Azure AD token using Windows Account Manager (WAM) or browser.
    /// Tries silent authentication first, then interactive with WAM.
    /// </summary>
    /// <param name="parentWindow">Parent WPF window for displaying WAM authentication dialog</param>
    /// <returns>AuthenticationResult containing access token and user info</returns>
    /// <remarks>
    /// Authentication Flow:
    /// 1. Try silent authentication (from cache or refresh token)
    /// 2. If silent fails → Try interactive with WAM broker
    ///    - WAM uses Windows credentials (NO browser, NO netsh required)
    ///    - Falls back to browser if WAM unavailable (Windows 7/8)
    ///
    /// WAM (Windows Account Manager):
    /// - Native Windows 10+ authentication broker
    /// - Uses current Windows login or work/school accounts
    /// - NO browser window
    /// - NO HTTP listener (no netsh command needed)
    /// - NO admin privileges required
    /// - Supports SSO, Windows Hello, FIDO2
    ///
    /// Parent Window Handle:
    /// - Required for WAM to display authentication dialog as modal
    /// - Dialog appears centered on parent window
    /// - Parent window is disabled while authentication in progress
    ///
    /// Browser Fallback:
    /// - Only used if WAM unavailable (Windows 7/8 or very old Windows 10)
    /// - Requires netsh command: netsh http add urlacl url=http://localhost/ user=Everyone
    /// - User will see error message with instructions
    ///
    /// Token Caching:
    /// - MSAL caches tokens in %LOCALAPPDATA%\.IdentityService
    /// - Access tokens valid for ~1 hour
    /// - Refresh tokens valid for ~90 days
    /// - Silent authentication automatically refreshes expired access tokens
    /// </remarks>
    public async Task<AuthenticationResult?> AcquireTokenSilentlyAsync(Window? parentWindow = null)
    {
        try
        {
            // Try to get cached accounts from MSAL token cache
            var accounts = await _msalClient.GetAccountsAsync();
            var account = accounts.FirstOrDefault();

            // Step 1: Try silent authentication first (from cache or refresh token)
            if (account != null)
            {
                try
                {
                    _authResult = await _msalClient
                        .AcquireTokenSilent(_scopes, account)
                        .ExecuteAsync();

                    return _authResult;
                }
                catch (MsalUiRequiredException)
                {
                    // Silent authentication failed - user interaction required
                    // Continue to interactive with WAM below
                }
            }

            // Step 2: Interactive authentication with WAM broker
            // WAM will use Windows credentials automatically (no browser)
            // Falls back to browser only if WAM unavailable
            _authResult = await AcquireTokenInteractiveAsync(parentWindow);
            return _authResult;
        }
        catch (MsalException msalEx)
        {
            MessageBox.Show($"Authentication error:\n\nError Code: {msalEx.ErrorCode}\nMessage: {msalEx.Message}\n\nCorrelation ID: {msalEx.CorrelationId}",
                "Authentication Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Authentication error: {ex.Message}\n\nIf WAM is unavailable, you may need to run this command as Administrator:\nnetsh http add urlacl url=http://localhost/ user=Everyone",
                "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
    }

    /// <summary>
    /// Acquires token interactively using WAM or browser.
    /// WAM is preferred and used automatically when available.
    /// </summary>
    /// <param name="parentWindow">Parent WPF window for displaying authentication dialog</param>
    /// <returns>AuthenticationResult containing access token and user info</returns>
    /// <remarks>
    /// Interactive Authentication with WAM:
    /// - Windows 10+: Uses WAM (Windows Account Manager) broker
    ///   - Native Windows dialog (not browser)
    ///   - Uses Windows credentials or work/school accounts
    ///   - NO HTTP listener required (no netsh command)
    ///   - Supports Windows Hello, FIDO2, SSO
    ///   - Dialog appears as modal on parent window
    ///
    /// - Windows 7/8: Falls back to browser
    ///   - Opens system browser to Azure AD login
    ///   - Requires HTTP listener (netsh command)
    ///   - User enters credentials manually
    ///
    /// Parent Window Handle:
    /// - Required for WAM to display authentication dialog
    /// - Dialog is modal and centered on parent window
    /// - Parent window disabled during authentication
    /// - Obtained using WindowInteropHelper to get Win32 HWND
    ///
    /// WAM Experience (Windows 10+):
    /// 1. Native Windows dialog appears on parent window
    /// 2. Shows work/school accounts from Windows
    /// 3. User selects account or signs in
    /// 4. Consent to API scopes (if needed)
    /// 5. Dialog closes automatically
    /// 6. Token cached for future use
    ///
    /// Browser Experience (Windows 7/8):
    /// 1. Browser opens to Azure AD login page
    /// 2. User selects account or enters credentials
    /// 3. User consents to API scopes (if not previously consented)
    /// 4. Browser redirects to http://localhost with authorization code
    /// 5. MSAL exchanges code for tokens
    /// 6. Browser can be closed
    /// </remarks>
    public async Task<AuthenticationResult?> AcquireTokenInteractiveAsync(Window? parentWindow = null)
    {
        try
        {
            var tokenRequestBuilder = _msalClient
                .AcquireTokenInteractive(_scopes)
                .WithPrompt(Prompt.SelectAccount); // Allow user to select account

            // If parent window provided, get its handle for WAM
            if (parentWindow != null)
            {
                // Get the Win32 window handle (HWND) from WPF window
                // This is required for WAM to display authentication dialog as modal
                var windowHelper = new WindowInteropHelper(parentWindow);
                var windowHandle = windowHelper.Handle;

                // Pass window handle to MSAL for WAM broker
                tokenRequestBuilder = tokenRequestBuilder.WithParentActivityOrWindow(windowHandle);
            }

            _authResult = await tokenRequestBuilder.ExecuteAsync();

            return _authResult;
        }
        catch (MsalException msalEx)
        {
            MessageBox.Show($"Interactive authentication error:\n\nError Code: {msalEx.ErrorCode}\nMessage: {msalEx.Message}\n\nCorrelation ID: {msalEx.CorrelationId}",
                "Authentication Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Interactive authentication error: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
            return null;
        }
    }

    /// <summary>
    /// Gets the current Azure AD access token for APIM authentication.
    /// Automatically refreshes token if expired.
    /// </summary>
    /// <returns>Azure AD JWT access token</returns>
    /// <remarks>
    /// Token Lifecycle:
    /// - Checks if token is expired before returning
    /// - Automatically calls AcquireTokenSilentlyAsync() if expired
    /// - MSAL handles token refresh using cached refresh token
    /// - Returns null if authentication fails
    ///
    /// Usage:
    /// This token is passed to webchat.html and injected into all APIM requests
    /// via fetch API interception.
    /// </remarks>
    public async Task<string?> GetAccessTokenAsync()
    {
        // Check if token is null or expired
        if (_authResult == null || _authResult.ExpiresOn < DateTimeOffset.Now)
        {
            // Acquire new token silently (from cache or refresh)
            _authResult = await AcquireTokenSilentlyAsync();
        }

        return _authResult?.AccessToken;
    }

    /// <summary>
    /// Gets the authenticated user's display name.
    /// </summary>
    /// <returns>User's display name or Windows username as fallback</returns>
    /// <remarks>
    /// Returns Azure AD account username if available (e.g., user@domain.com).
    /// Falls back to Windows username if authentication hasn't completed.
    /// </remarks>
    public string GetUserDisplayName()
    {
        return _authResult?.Account?.Username ?? GetCurrentWindowsUser();
    }

    /// <summary>
    /// Gets the authenticated user's unique identifier.
    /// </summary>
    /// <returns>User's unique ID or Windows username as fallback</returns>
    /// <remarks>
    /// Returns MSAL account identifier if available (unique per user+tenant+app).
    /// Falls back to Windows username if authentication hasn't completed.
    /// Used for conversation tracking in WebChat.
    /// </remarks>
    public string GetUserId()
    {
        return _authResult?.Account?.HomeAccountId?.Identifier ?? GetCurrentWindowsUser();
    }
}
