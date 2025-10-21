using Newtonsoft.Json.Linq;
using System.IO;

namespace CopilotChatApp.Services;

public class ConfigurationService
{
    private readonly JObject _configuration;

    public ConfigurationService()
    {
        var configPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "appsettings.json");

        if (!File.Exists(configPath))
        {
            throw new FileNotFoundException("appsettings.json not found", configPath);
        }

        var json = File.ReadAllText(configPath);
        _configuration = JObject.Parse(json);
    }

    public string GetValue(string key)
    {
        var keys = key.Split(':');
        JToken? token = _configuration;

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

    public string[] GetArrayValue(string key)
    {
        var keys = key.Split(':');
        JToken? token = _configuration;

        foreach (var k in keys)
        {
            token = token?[k];
            if (token == null)
            {
                return Array.Empty<string>();
            }
        }

        if (token is JArray array)
        {
            return array.Select(t => t.ToString()).ToArray();
        }

        return Array.Empty<string>();
    }
}
