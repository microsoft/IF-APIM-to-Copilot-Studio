using System.Diagnostics;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Identity.Web;
using CopilotChatApp.Models;

namespace CopilotChatApp.Controllers;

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

    public async Task<IActionResult> Index()
    {
        // Get access token for APIM
        string[] scopes = new[] { _configuration["AzureAd:Scopes"] ?? "User.Read" };
        string? accessToken = null;

        try
        {
            accessToken = await _tokenAcquisition.GetAccessTokenForUserAsync(scopes);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to acquire access token");
        }

        // Pass user information and APIM config to the view
        ViewData["UserName"] = User.Identity?.Name ?? "User";
        ViewData["ApimEndpoint"] = _configuration["Apim:Endpoint"];
        ViewData["AccessToken"] = accessToken;

        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
