/**
 * Home Controller
 *
 * Main controller for the Copilot Studio Chat application.
 * Handles user authentication, token acquisition, and WebChat view rendering.
 *
 * Key Responsibilities:
 * - Enforces authentication for all actions ([Authorize] attribute at class level)
 * - Acquires Azure AD access tokens for calling APIM (via ITokenAcquisition)
 * - Handles incremental consent for API scopes ([AuthorizeForScopes] attribute)
 * - Passes authentication context to views (user info, tokens, endpoints)
 *
 * Authentication Flow:
 * 1. [Authorize] ensures user is authenticated (redirects to login if not)
 * 2. [AuthorizeForScopes] checks for consent to API scope (redirects if needed)
 * 3. ITokenAcquisition retrieves token from session cache or refreshes if expired
 * 4. Token is passed to view for WebChat to use in APIM requests
 *
 * Dependencies:
 * - ILogger: For logging errors and diagnostics
 * - IConfiguration: For reading appsettings.json (scopes, endpoints)
 * - ITokenAcquisition: Microsoft.Identity.Web service for acquiring tokens
 */

using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;
using CopilotChatApp.Models;

namespace CopilotChatApp.Controllers;

/// <summary>
/// Require authentication for all actions in this controller.
/// Users must be logged in to Azure AD to access any page.
/// Unauthenticated users are redirected to Azure AD login.
/// </summary>
[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IConfiguration _configuration;
    private readonly ITokenAcquisition _tokenAcquisition;

    public HomeController(ILogger<HomeController> logger, IConfiguration configuration, ITokenAcquisition tokenAcquisition)
    {
        _logger = logger;
        _configuration = configuration;
        _tokenAcquisition = tokenAcquisition;
    }

    /// <summary>
    /// Index page - displays the WebChat interface
    /// </summary>
    /// <returns>View with user info, APIM endpoint, and Azure AD access token</returns>
    /// <remarks>
    /// Authentication & Authorization Flow:
    /// 1. [Authorize] (class-level) ensures user is logged in to Azure AD
    /// 2. [AuthorizeForScopes] checks if user has consented to the API scope
    ///    - If not consented: Redirects to Azure AD consent screen
    ///    - If consented: Proceeds to acquire token
    /// 3. ITokenAcquisition retrieves cached token or refreshes if expired
    /// 4. Token is passed to view via ViewData for WebChat initialization
    ///
    /// Token Lifecycle:
    /// - Tokens are cached in the user's session (configured in Program.cs)
    /// - MSAL automatically refreshes tokens when they expire
    /// - Session timeout is 30 minutes (configurable in Program.cs)
    ///
    /// ViewData Contents:
    /// - UserName: Authenticated user's display name from Azure AD
    /// - ApimEndpoint: APIM gateway URL for bot requests
    /// - AccessToken: Azure AD JWT for authenticating APIM requests
    /// </remarks>
    [AuthorizeForScopes(ScopeKeySection = "AzureAd:Scopes")]
    public async Task<IActionResult> Index()
    {
        // Read the required API scope from configuration
        // This scope must match the scope configured in your Azure AD app registration
        // Example: "api://YOUR_CLIENT_ID/access_as_user"
        string[] scopes = new[] { _configuration["AzureAd:Scopes"] ?? "User.Read" };

        // Acquire access token for the authenticated user
        // ITokenAcquisition handles:
        // - Retrieving cached token from session
        // - Refreshing token if expired (using refresh token)
        // - Throwing MsalUiRequiredException if consent is needed (handled by [AuthorizeForScopes])
        string accessToken = await _tokenAcquisition.GetAccessTokenForUserAsync(scopes);

        // Pass data to the view for WebChat initialization
        // View uses these values to:
        // 1. Display personalized greeting (UserName)
        // 2. Configure WebChat to connect to APIM (ApimEndpoint)
        // 3. Inject Azure AD JWT into all APIM requests (AccessToken)
        ViewData["UserName"] = User.Identity?.Name ?? "User";
        ViewData["ApimEndpoint"] = _configuration["Apim:Endpoint"];
        ViewData["AccessToken"] = accessToken;

        return View();
    }

    /// <summary>
    /// Error page - displays error information to users
    /// </summary>
    /// <returns>Error view with request ID for debugging</returns>
    /// <remarks>
    /// No caching is applied to error pages to ensure fresh error information.
    /// Request ID can be used to trace errors in application logs.
    /// </remarks>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
