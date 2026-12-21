namespace PhieuFlow.Demo;

/// <summary>
/// Whether this process runs on the in-memory demo services instead of the Hub, Keycloak and
/// RabbitMQ. Registered in both modes, so a component can inject it.
/// </summary>
public sealed record DemoMode(bool Enabled)
{
    /// <summary>The configuration key, and the name of the environment variable.</summary>
    public const string ConfigurationKey = "UseDemoMode";
}
