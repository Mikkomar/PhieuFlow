using AwesomeAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using PhieuFlow.Demo;
using PhieuFlow.FormFiller.Clients;
using PhieuFlow.FormFiller.Submissions;
using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Submissions;
using Xunit;

namespace PhieuFlow.Tests.Unit;

/// <summary>The FormFiller's in-memory stand-ins for the Hub and RabbitMQ.</summary>
public sealed class DemoFormFillerTests
{
    private readonly DemoHubFormsClient _client = new(TimeProvider.System);

    [Fact]
    public async Task TestGetPublishedForms_When_Called_Should_ListOnlyPublishedForms()
    {
        var ids = new List<Guid>();
        await foreach (var batch in _client.GetPublishedFormBatchesAsync())
        {
            ids.AddRange(batch.Select(f => f.Id));
        }

        ids.Should().BeEquivalentTo(SampleIds(FormVersionStatusDto.Published));
    }

    [Fact]
    public async Task TestGetPublishedFormById_When_FormIsPublished_Should_ReturnItsPages()
    {
        var form = await _client.GetPublishedFormByIdAsync(SampleIds(FormVersionStatusDto.Published).First());

        form!.Pages.Should().NotBeEmpty();
    }

    [Fact]
    public async Task TestGetPublishedFormById_When_FormIsDraft_Should_ReturnNull()
    {
        var form = await _client.GetPublishedFormByIdAsync(SampleIds(FormVersionStatusDto.Draft).First());

        form.Should().BeNull();
    }

    [Fact]
    public async Task TestPublish_When_Called_Should_CompleteWithoutABroker()
    {
        var publisher = new DemoSubmissionPublisher(NullLogger<DemoSubmissionPublisher>.Instance);

        var act = () => publisher.PublishAsync(
            new FormSubmissionRequest { FormId = Guid.NewGuid(), FormVersionNumber = 1, Answers = [] });

        await act.Should().NotThrowAsync();
    }

    private static IEnumerable<Guid> SampleIds(FormVersionStatusDto status) =>
        SampleForms.Create(DateTimeOffset.UtcNow).Where(s => s.Form.Status == status).Select(s => s.Form.Id);
}
