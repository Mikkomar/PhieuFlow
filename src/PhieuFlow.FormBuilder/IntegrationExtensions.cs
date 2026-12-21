using Microsoft.Extensions.DependencyInjection.Extensions;
using PhieuFlow.Demo;
using PhieuFlow.FormBuilder.Clients;
using PhieuFlow.Hub.Contracts.Validation;

namespace PhieuFlow.FormBuilder;

public static class IntegrationExtensions
{
    /// <summary>
    /// Registers the Hub client and its Keycloak token flow. With <c>UseDemoMode=true</c>,
    /// registers the in-memory demo client instead, and nothing leaves the process.
    /// </summary>
    public static IHostApplicationBuilder AddFormBuilderIntegrations(this IHostApplicationBuilder builder)
    {
        var demoMode = new DemoMode(builder.Configuration.GetValue(DemoMode.ConfigurationKey, false));
        builder.Services.AddSingleton(demoMode);

        if (demoMode.Enabled)
        {
            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddSingleton<IFormPublishValidator, FormPublishValidator>();
            // Scoped: one set of forms per circuit, so visitors never see each other's edits.
            builder.Services.AddScoped<IHubFormsClient, DemoHubFormsClient>();
            return builder;
        }

        // Get an OAuth2 client-credentials token from Keycloak and attach it to every Hub call.
        builder.AddKeycloakClientCredentials(defaultScope: "forms:write");

        builder.Services.AddHttpClient<IHubFormsClient, HubFormsClient>(client =>
        {
            client.BaseAddress = new Uri("https+http://hub");
        })
        .AddClientCredentialsToken();

        return builder;
    }
}
