using AwesomeAssertions;
using PhieuFlow.Demo;
using PhieuFlow.FormBuilder.Clients;
using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Validation;
using Xunit;

namespace PhieuFlow.Tests.Unit;

/// <summary>The FormBuilder's in-memory Hub stand-in follows the Hub's own rules.</summary>
public sealed class DemoFormBuilderClientTests
{
    private readonly DemoHubFormsClient _client = NewClient();

    [Fact]
    public async Task TestCreateForm_When_Called_Should_StoreABlankDraftWithOnePage()
    {
        var form = await GetAsync(await _client.CreateFormAsync());

        form.Status.Should().Be(FormVersionStatusDto.Draft);
        form.Title.Should().BeEmpty();
        form.Pages.Should().ContainSingle();
    }

    [Fact]
    public async Task TestCreateForm_When_LimitIsReached_Should_ThrowHttpRequestException()
    {
        for (var i = (await ListAsync(_client)).Count; i < DemoHubFormsClient.MaxForms; i++)
        {
            await _client.CreateFormAsync();
        }

        var act = () => _client.CreateFormAsync();

        await act.Should().ThrowAsync<HttpRequestException>();
    }

    [Fact]
    public async Task TestSaveForm_When_AnotherSessionReads_Should_NotShowTheChange()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);
        var originalTitle = form.Title;
        form.Title = "Changed";

        await _client.SaveFormAsync(form);

        (await GetAsync(form.Id)).Title.Should().Be("Changed");
        (await NewClient().GetFormByIdAsync(form.Id))!.Title.Should().Be(originalTitle);
    }

    [Fact]
    public async Task TestGetFormById_When_ResultIsMutated_Should_NotChangeTheStore()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);

        form.Pages.Clear();

        (await GetAsync(form.Id)).Pages.Should().NotBeEmpty();
    }

    [Fact]
    public async Task TestSaveForm_When_FormIsDraft_Should_RaiseTheRevision()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);

        var state = await _client.SaveFormAsync(form);

        state.VersionNumber.Should().Be(form.VersionNumber);
        state.Revision.Should().Be(form.Revision + 1);
    }

    [Fact]
    public async Task TestSaveForm_When_FormIsPublished_Should_StartANewDraftVersion()
    {
        var form = await SampleAsync(FormVersionStatusDto.Published);

        var state = await _client.SaveFormAsync(form);

        state.VersionNumber.Should().Be(form.VersionNumber + 1);
        state.Revision.Should().Be(1);
        state.Status.Should().Be(FormVersionStatusDto.Draft);
        (await GetAsync(form.Id)).LatestPublishedVersionNumber.Should().Be(form.VersionNumber);
    }

    [Fact]
    public async Task TestSaveForm_When_RevisionIsStale_Should_ThrowConflict()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);
        await _client.SaveFormAsync(form);

        var act = () => _client.SaveFormAsync(form);

        await act.Should().ThrowAsync<FormRevisionConflictException>();
    }

    [Fact]
    public async Task TestSaveForm_With_ValidationIssues_Should_NotStoreTheIssues()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);
        form.Pages[0].Questions[0].Issues.Add(
            new ValidationIssueDto { Message = "No text.", Field = ValidationField.Text });

        await _client.SaveFormAsync(form);

        (await GetAsync(form.Id)).Pages[0].Questions[0].Issues.Should().BeEmpty();
    }

    [Fact]
    public async Task TestPublishForm_When_FormIsValid_Should_MakeItLive()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);

        var result = await _client.PublishFormAsync(form.Id);

        result.Published.Should().BeTrue();
        result.IsFirstPublish.Should().BeTrue();
        var listed = (await ListAsync(_client)).Single(f => f.Id == form.Id);
        listed.Status.Should().Be(FormVersionStatusDto.Published);
        listed.LatestPublishedVersionNumber.Should().Be(form.VersionNumber);
        listed.LatestPublishedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task TestPublishForm_When_FormIsInvalid_Should_ReturnIssuesAndStayDraft()
    {
        var id = await _client.CreateFormAsync();

        var result = await _client.PublishFormAsync(id);

        result.Published.Should().BeFalse();
        result.Form.Issues.Should().NotBeEmpty();
        (await GetAsync(id)).Status.Should().Be(FormVersionStatusDto.Draft);
    }

    [Fact]
    public async Task TestDuplicateForm_When_SourceExists_Should_CreateADraftWithNewIds()
    {
        var source = await SampleAsync(FormVersionStatusDto.Published);

        var copy = await GetAsync(await _client.DuplicateFormAsync(source.Id));

        copy.Title.Should().Be($"Copy of {source.Title}");
        copy.Status.Should().Be(FormVersionStatusDto.Draft);
        copy.LatestPublishedVersionNumber.Should().BeNull();
        NodeIds(copy).Should().HaveSameCount(NodeIds(source));
        NodeIds(copy).Should().NotIntersectWith(NodeIds(source));
    }

    [Fact]
    public async Task TestDeleteForm_When_FormHasNoResponses_Should_RemoveIt()
    {
        var form = await SampleAsync(FormVersionStatusDto.Draft);

        await _client.DeleteFormAsync(form.Id);

        (await _client.GetFormByIdAsync(form.Id)).Should().BeNull();
    }

    [Fact]
    public async Task TestDeleteForm_When_FormHasResponses_Should_RefuseAndKeepIt()
    {
        var id = (await ListAsync(_client)).First(f => f.HasSubmissions).Id;

        var act = () => _client.DeleteFormAsync(id);

        await act.Should().ThrowAsync<HttpRequestException>();
        (await _client.GetFormByIdAsync(id)).Should().NotBeNull();
    }

    [Fact]
    public async Task TestGetFormSubmissions_When_FormHasResponses_Should_ReturnThem()
    {
        var id = (await ListAsync(_client)).First(f => f.HasSubmissions).Id;

        var batches = new List<int>();
        await foreach (var batch in _client.GetFormSubmissionBatchesAsync(id))
        {
            batches.Add(batch.Count);
        }

        batches.Sum().Should().BePositive();
    }

    private static DemoHubFormsClient NewClient() => new(new FormPublishValidator(), TimeProvider.System);

    private async Task<FormDto> GetAsync(Guid id) => (await _client.GetFormByIdAsync(id))!;

    private Task<FormDto> SampleAsync(FormVersionStatusDto status) => GetAsync(
        SampleForms.Create(DateTimeOffset.UtcNow).First(s => s.Form.Status == status).Form.Id);

    private static async Task<List<FormListItemDto>> ListAsync(DemoHubFormsClient client)
    {
        var items = new List<FormListItemDto>();
        await foreach (var batch in client.GetFormBatchesAsync())
        {
            items.AddRange(batch);
        }

        return items;
    }

    private static List<Guid> NodeIds(FormDto form) => form.Pages
        .SelectMany(p => p.Questions
            .SelectMany(q => ((q as ChoiceQuestionDto)?.Options ?? []).Select(o => o.Id).Append(q.Id))
            .Append(p.Id))
        .Append(form.Id)
        .ToList();
}
