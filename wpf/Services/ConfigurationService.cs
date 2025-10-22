/**
 * Configuration Service
 *
 * Provides access to application settings from appsettings.json.
 * Similar to IConfiguration in ASP.NET Core, but simplified for WPF.
 *
 * Key Features:
 * - Loads appsettings.json from application directory
 * - Supports nested configuration keys using colon notation (e.g., "AzureAd:ClientId")
 * - Supports array values (e.g., scopes)
 * - Returns empty string/array if key not found (no exceptions)
 *
 * Configuration File Location:
 * - appsettings.json must be in the application's base directory
 * - Typically: bin\Debug\net8.0-windows\appsettings.json
 * - Must be marked as "Copy to Output Directory" in Visual Studio
 *
 * Dependencies:
 * - Newtonsoft.Json for JSON parsing
 */

using Newtonsoft.Json.Linq;
using System.IO;

namespace CopilotChatApp.Services;

/// <summary>
/// Provides access to application configuration from appsettings.json.
/// </summary>
public class ConfigurationService
{
    private readonly JObject _configuration;

    /// <summary>
    /// Initializes the configuration service by loading appsettings.json.
    /// </summary>
    /// <exception cref="FileNotFoundException">Thrown if appsettings.json is not found</exception>
    /// <remarks>
    /// appsettings.json must be in the application's base directory.
    /// In Visual Studio, set "Copy to Output Directory" to "Copy if newer" or "Copy always".
    /// </remarks>
    public ConfigurationService()
    {
        // Get path to appsettings.json in application directory
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException("appsettings.json not found", configPath);
        }

        // Load and parse JSON configuration
        var json = File.ReadAllText(configPath);
        _configuration = JObject.Parse(json);
    }

    /// <summary>
    /// Gets a configuration value using colon-separated key notation.
    /// </summary>
    /// <param name="key">Configuration key (e.g., "AzureAd:ClientId")</param>
    /// <returns>Configuration value as string, or empty string if not found</returns>
    /// <remarks>
    /// Supports nested configuration using colon notation.
    /// Example: "AzureAd:ClientId" accesses { "AzureAd": { "ClientId": "value" } }
    /// Returns empty string (not null) if key doesn't exist.
    /// </remarks>
    public string GetValue(string key)
    {
        // Split key by colon to navigate nested structure
        var keys = key.Split(':');
        JToken? token = _configuration;

        // Navigate through nested JSON structure
        foreach (var k in keys)
        {
            token = token?[k];
            if (token == null)
            {
                return string.Empty;
            }
        }

        return token.ToString();
    }

    /// <summary>
    /// Gets a configuration array value using colon-separated key notation.
    /// </summary>
    /// <param name="key">Configuration key (e.g., "AzureAd:Scopes")</param>
    /// <returns>Array of string values, or empty array if not found or not an array</returns>
    /// <remarks>
    /// Used for array values like scopes: { "AzureAd": { "Scopes": ["scope1", "scope2"] } }
    /// Returns empty array (not null) if key doesn't exist or value is not an array.
    /// </remarks>
    public string[] GetArrayValue(string key)
    {
        // Split key by colon to navigate nested structure
        var keys = key.Split(':');
        JToken? token = _configuration;

        // Navigate through nested JSON structure
        foreach (var k in keys)
        {
            token = token?[k];
            if (token == null)
            {
                return Array.Empty<string>();
            }
        }

        // Convert JSON array to string array
        if (token is JArray array)
        {
            return array.Select(t => t.ToString()).ToArray();
        }

        return Array.Empty<string>();
    }
}
