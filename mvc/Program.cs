/**
 * Copilot Studio Chat - ASP.NET Core MVC Application
 *
 * This application demonstrates integrating Microsoft Copilot Studio with Azure AD
 * authentication through Azure API Management (APIM).
 *
 * Architecture:
 * User → Azure AD (auth) → MVC App (server-side) → APIM (JWT validation) → Copilot Studio
 *
 * Key Features:
 * - Azure AD authentication using Microsoft.Identity.Web (OpenID Connect + OAuth 2.0)
 * - Session-based token caching for web apps
 * - Server-side token acquisition with client credentials (confidential client)
 * - Incremental consent using [AuthorizeForScopes] attribute
 * - Bot Framework WebChat integration
 * - All bot requests routed through APIM for security and validation
 *
 * Authentication Flow:
 * 1. User navigates to app → Redirected to Azure AD login
 * 2. User logs in with credentials → Azure AD returns authorization code
 * 3. App exchanges code + client secret for tokens → Tokens cached in session
 * 4. When accessing API scope → [AuthorizeForScopes] triggers consent if needed
 * 5. WebChat uses Azure AD JWT to authenticate all APIM requests
 *
 * Configuration Required (appsettings.json):
 * - AzureAd:Instance, TenantId, ClientId, ClientSecret (confidential client requirement)
 * - AzureAd:Scopes (API scope for APIM)
 * - Apim:Endpoint (APIM gateway URL)
 */

using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.Identity.Web;
using Microsoft.Identity.Web.UI;

var builder = WebApplication.CreateBuilder(args);

/**
 * Configure Azure AD Authentication
 *
 * Uses Microsoft.Identity.Web for OpenID Connect authentication with Azure AD.
 * This is a confidential client application (server-side) that uses client credentials
 * (ClientSecret) to authenticate with Azure AD.
 *
 * Key Methods:
 * - AddMicrosoftIdentityWebApp: Configures OpenID Connect authentication with Azure AD
 *   Reads settings from appsettings.json "AzureAd" section including ClientSecret
 *
 * - EnableTokenAcquisitionToCallDownstreamApi: Registers ITokenAcquisition service
 *   Allows controllers to acquire access tokens for calling downstream APIs (APIM)
 *   Uses client credentials flow (ClientId + ClientSecret) behind the scenes
 *
 * - AddSessionTokenCaches: Caches tokens in ASP.NET session state
 *   Required for web apps to associate tokens with each user's session
 *   Prevents token loss between requests and improves performance
 *
 * Incremental Consent:
 * The [AuthorizeForScopes] attribute on controller actions handles incremental consent.
 * If a user hasn't consented to the API scope, they'll be redirected to grant permission.
 */
builder.Services.AddAuthentication(OpenIdConnectDefaults.AuthenticationScheme)
    .AddMicrosoftIdentityWebApp(builder.Configuration.GetSection("AzureAd"))
    .EnableTokenAcquisitionToCallDownstreamApi()
    .AddSessionTokenCaches();

// Add MVC controllers with views and Microsoft Identity UI (login/logout pages)
// AddMicrosoftIdentityUI: Adds pre-built Account controller with login/logout actions
builder.Services.AddControllersWithViews()
    .AddMicrosoftIdentityUI();

/**
 * Configure Authorization
 *
 * Sets the fallback policy to require authentication for all requests by default.
 * This means users must be logged in to access any page unless explicitly marked with [AllowAnonymous].
 */
builder.Services.AddAuthorization(options =>
{
    // By default, all incoming requests will be authorized according to the default policy
    options.FallbackPolicy = options.DefaultPolicy;
});

/**
 * Configure Session Support
 *
 * Sessions are required for storing MSAL token cache in web applications.
 * The session cookie is marked HttpOnly (not accessible via JavaScript) and
 * IsEssential (exempt from GDPR consent requirements for authentication).
 *
 * IdleTimeout: Session expires after 30 minutes of inactivity
 */
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromMinutes(30);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
});

var app = builder.Build();

/**
 * Configure HTTP Request Pipeline
 *
 * Middleware execution order is important:
 * 1. Exception handling (first, to catch errors from subsequent middleware)
 * 2. HTTPS redirection
 * 3. Static files (before auth, so CSS/JS doesn't require authentication)
 * 4. Routing
 * 5. Session (before authentication, so tokens can be cached in session)
 * 6. Authentication (validates user identity)
 * 7. Authorization (checks user permissions)
 * 8. Endpoint execution (controllers)
 */
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

// Session must come before authentication to allow token cache storage
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();

// Map default MVC route: /{controller=Home}/{action=Index}/{id?}
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.Run();
