using System.Text.Json.Serialization;

namespace Vocup.Desktop;

public class LaunchRequest
{
    public LaunchRequest(string[] args, string? xdgActivationToken)
    {
        Args = args;
        XdgActivationToken = xdgActivationToken;
    }
    public string[] Args { get; }
    public string? XdgActivationToken { get; set; }
}

[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(LaunchRequest))]
public partial class LaunchRequestContext : JsonSerializerContext
{ 
}
