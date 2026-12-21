using AwesomeAssertions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using PhieuFlow.Demo;
using PhieuFlow.FormBuilder;
using PhieuFlow.FormFiller;
using PhieuFlow.FormFiller.Submissions;
using PhieuFlow.ServiceAuth;
using RabbitMQ.Client;
using Xunit;
using BuilderClients = PhieuFlow.FormBuilder.Clients;
using FillerClients = PhieuFlow.FormFiller.Clients;

namespace PhieuFlow.Tests.Unit;

/// <summary><c>UseDemoMode</c> selects the real integrations or their stand-ins.</summary>
public sealed class DemoModeSwitchTests
{
    [Fact]
    public void TestAddFormBuilderIntegrations_When_DemoModeIsOn_Should_RegisterOnlyTheStandIn()
    {
        var builder = NewBuilder("true");
        builder.AddFormBuilderIntegrations();
        using var host = builder.Build();
        using var first = host.Services.CreateScope();
        using var second = host.Services.CreateScope();

        var client = first.ServiceProvider.GetRequiredService<BuilderClients.IHubFormsClient>();

        client.Should().BeOfType<BuilderClients.DemoHubFormsClient>();
        client.Should().NotBeSameAs(second.ServiceProvider.GetRequiredService<BuilderClients.IHubFormsClient>());
        host.Services.GetRequiredService<DemoMode>().Enabled.Should().BeTrue();
        host.Services.GetService<ClientCredentialsTokenProvider>().Should().BeNull();
    }

    [Theory]
    [InlineData(null)]
    [InlineData("false")]
    public void TestAddFormBuilderIntegrations_When_DemoModeIsOff_Should_RegisterTheHubClient(string? value)
    {
        var builder = NewBuilder(value);
        builder.AddFormBuilderIntegrations();
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<BuilderClients.IHubFormsClient>()
            .Should().BeOfType<BuilderClients.HubFormsClient>();
        host.Services.GetRequiredService<DemoMode>().Enabled.Should().BeFalse();
        host.Services.GetService<ClientCredentialsTokenProvider>().Should().NotBeNull();
    }

    [Fact]
    public void TestAddFormFillerIntegrations_When_DemoModeIsOn_Should_RegisterOnlyTheStandIns()
    {
        var builder = NewBuilder("true");
        builder.AddFormFillerIntegrations();
        using var host = builder.Build();
        using var scope = host.Services.CreateScope();

        scope.ServiceProvider.GetRequiredService<FillerClients.IHubFormsClient>()
            .Should().BeOfType<FillerClients.DemoHubFormsClient>();
        scope.ServiceProvider.GetRequiredService<ISubmissionPublisher>()
            .Should().BeOfType<DemoSubmissionPublisher>();
        host.Services.GetService<ClientCredentialsTokenProvider>().Should().BeNull();
        builder.Services.Should().NotContain(d => d.ServiceType == typeof(IConnection));
    }

    [Fact]
    public void TestAddFormFillerIntegrations_When_DemoModeIsOff_Should_RegisterTheRealIntegrations()
    {
        var builder = NewBuilder(null);
        builder.AddFormFillerIntegrations();

        // Checked on the descriptors: resolving the publisher would connect to a broker.
        builder.Services.Should().Contain(d => d.ServiceType == typeof(IConnection));
        builder.Services.Should().Contain(d => d.ImplementationType == typeof(RabbitMqSubmissionPublisher));
        builder.Services.Should().Contain(d => d.ServiceType == typeof(ClientCredentialsTokenProvider));
        builder.Services.Should().NotContain(d => d.ImplementationType == typeof(DemoSubmissionPublisher));
    }

    private static HostApplicationBuilder NewBuilder(string? useDemoMode)
    {
        var builder = Host.CreateApplicationBuilder();
        builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
        {
            [DemoMode.ConfigurationKey] = useDemoMode,
        });
        return builder;
    }
}
