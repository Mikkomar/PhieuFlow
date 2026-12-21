using Microsoft.Extensions.DependencyInjection.Extensions;
using PhieuFlow.Demo;
using PhieuFlow.FormFiller.Clients;
using PhieuFlow.FormFiller.Submissions;

namespace PhieuFlow.FormFiller;

public static class IntegrationExtensions
{
    /// <summary>
    /// Registers the Hub client, its Keycloak token flow, and the RabbitMQ publisher. With
    /// <c>UseDemoMode=true</c>, registers in-memory stand-ins instead, and nothing leaves the
    /// process.
    /// </summary>
    public static IHostApplicationBuilder AddFormFillerIntegrations(this IHostApplicationBuilder builder)
    {
        var demoMode = new DemoMode(builder.Configuration.GetValue(DemoMode.ConfigurationKey, false));
        builder.Services.AddSingleton(demoMode);

        if (demoMode.Enabled)
        {
            builder.Services.TryAddSingleton(TimeProvider.System);
            builder.Services.AddScoped<IHubFormsClient, DemoHubFormsClient>();
            builder.Services.AddScoped<ISubmissionPublisher, DemoSubmissionPublisher>();
            return builder;
        }

        // RabbitMqSubmissionPublisher declares the durable submission queue and publishes to it.
        builder.AddRabbitMQClient(connectionName: "rabbitmq");
        builder.Services.AddScoped<ISubmissionPublisher, RabbitMqSubmissionPublisher>();

        // Get an OAuth2 client-credentials token from Keycloak, scoped to published-forms:read,
        // and attach it to every Hub call.
        builder.AddKeycloakClientCredentials(defaultScope: "published-forms:read");

        builder.Services.AddHttpClient<IHubFormsClient, HubFormsClient>(client =>
        {
            client.BaseAddress = new Uri("https+http://hub");
        })
        .AddClientCredentialsToken();

        return builder;
    }
}
