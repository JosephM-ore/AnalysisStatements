using System.Text.Json;
using FamilyRollup.Web.Models.Core;

namespace FamilyRollup.Web.Services.Configuration;

public static class AliasConfigurationProvider
{
    public static AliasConfiguration Load(string path)
    {
        if (!File.Exists(path))
        {
            return new AliasConfiguration();
        }

        var json = File.ReadAllText(path);

        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        return JsonSerializer.Deserialize<AliasConfiguration>(
                   json,
                   options)
               ?? new AliasConfiguration();
    }
}
