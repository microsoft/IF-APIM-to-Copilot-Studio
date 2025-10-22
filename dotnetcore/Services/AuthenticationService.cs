using Microsoft.Identity.Client;

namespace CopilotStudioChat.Services;

public class AuthenticationService
{
    private readonly IPublicClientApplication _msalClient;
    private readonly string[] _scopes;
    private AuthenticationResult? _authResult;

    public AuthenticationService(string clientId, string tenantId, string[] scopes)
    {
        _scopes = scopes;

        var authority = $"https://login.microsoftonline.com/{tenantId}";

        _msalClient = PublicClientApplicationBuilder
            .Create(clientId)
            .WithAuthority(authority)
            .WithDefaultRedirectUri()
            .Build();
    }

    public async Task<AuthenticationResult?> AuthenticateAsync()
    {
        try
        {
            // Try to acquire token silently first
            var accounts = await _msalClient.GetAccountsAsync();
            var account = accounts.FirstOrDefault();

            if (account != null)
            {
                try
                {
                    _authResult = await _msalClient
                        .AcquireTokenSilent(_scopes, account)
                        .ExecuteAsync();

                    Console.WriteLine($"✓ Authenticated silently as {account.Username}");
                    return _authResult;
                }
                catch (MsalUiRequiredException)
                {
                    // Fall through to interactive authentication
                }
            }

            // Perform interactive authentication
            _authResult = await _msalClient
                .AcquireTokenInteractive(_scopes)
                .WithPrompt(Prompt.SelectAccount)
                .ExecuteAsync();

            Console.WriteLine($"✓ Authenticated as {_authResult.Account.Username}");
            return _authResult;
        }
        catch (MsalException ex)
        {
            Console.WriteLine($"✗ Authentication failed: {ex.Message}");
            return null;
        }
    }

    public async Task<string?> GetAccessTokenAsync()
    {
        if (_authResult == null)
        {
            return null;
        }

        // Check if token is expired or about to expire
        if (_authResult.ExpiresOn.UtcDateTime <= DateTime.UtcNow.AddMinutes(5))
        {
            // Refresh the token
            var account = await _msalClient.GetAccountsAsync();
            if (account.Any())
            {
                try
                {
                    _authResult = await _msalClient
                        .AcquireTokenSilent(_scopes, account.First())
                        .ExecuteAsync();
                }
                catch (MsalException ex)
                {
                    Console.WriteLine($"✗ Failed to refresh token: {ex.Message}");
                    return null;
                }
            }
        }

        return _authResult?.AccessToken;
    }

    public string? GetUserId()
    {
        // Return the oid (object ID) claim from the token
        // This matches what APIM extracts and sets as from.id
        if (_authResult?.ClaimsPrincipal != null)
        {
            var oidClaim = _authResult.ClaimsPrincipal.FindFirst("oid");
            if (oidClaim != null)
            {
                return oidClaim.Value;
            }
        }

        // Fallback to the object identifier from the account
        return _authResult?.Account?.HomeAccountId?.ObjectId;
    }

    public string? GetUserDisplayName()
    {
        return _authResult?.Account?.Username;
    }

    public bool IsAuthenticated()
    {
        return _authResult != null;
    }
}
