using System.Runtime.CompilerServices;
using System.Text.Json;
using PhieuFlow.Demo;
using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Publishing;
using PhieuFlow.Hub.Contracts.Submissions;
using PhieuFlow.Hub.Contracts.Validation;

namespace PhieuFlow.FormBuilder.Clients;

/// <summary>
/// Stands in for the Hub in demo mode. Holds the sample forms in memory and follows the
/// Hub's versioning, publish and delete rules. Registered as scoped, so each circuit has its
/// own forms and they go away with it.
/// </summary>
public sealed class DemoHubFormsClient(IFormPublishValidator validator, TimeProvider timeProvider) : IHubFormsClient
{
    /// <summary>Limits the memory one visitor can use. The server that runs the demo is small.</summary>
    public const int MaxForms = 50;

    private readonly Dictionary<Guid, Entry> _entries = SampleForms.Create(timeProvider.GetUtcNow())
        .ToDictionary(s => s.Form.Id, s => new Entry(s.Form, s.PublishedAt, s.Submissions));

    public Task<Guid> CreateFormAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(Add(string.Empty, null, [new FormPageDto { Id = Guid.NewGuid(), Questions = [] }]));

    public Task<FormDto?> GetFormByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_entries.TryGetValue(id, out var entry) ? Copy(entry.Form) : null);

    public Task<FormVersionStateDto> SaveFormAsync(FormDto dto, CancellationToken cancellationToken = default)
    {
        var entry = Find(dto.Id);
        var form = entry.Form;

        if (dto.VersionNumber != form.VersionNumber || dto.Revision != form.Revision)
        {
            throw new FormRevisionConflictException(dto.Id);
        }

        // A published version cannot change, so the first edit starts a new draft. The Hub
        // also gives a fork new node ids. Here only the latest version is kept, so no id clashes.
        if (form.Status == FormVersionStatusDto.Published)
        {
            form.VersionNumber++;
            form.Revision = 1;
            form.Status = FormVersionStatusDto.Draft;
        }
        else
        {
            form.Revision++;
        }

        form.Title = dto.Title;
        form.Description = dto.Description;
        form.Pages = WithoutIssues(Copy(dto).Pages);
        form.LastModifiedAt = timeProvider.GetUtcNow();

        return Task.FromResult(new FormVersionStateDto
        {
            VersionNumber = form.VersionNumber,
            Revision = form.Revision,
            Status = form.Status,
            LastModifiedAt = form.LastModifiedAt,
        });
    }

    public Task<PublishResultDto> PublishFormAsync(Guid formId, CancellationToken cancellationToken = default)
    {
        var entry = Find(formId);
        var form = entry.Form;
        var previousLiveVersion = form.LatestPublishedVersionNumber;

        var annotated = Copy(form);
        var published = validator.Validate(annotated);
        if (published)
        {
            if (form.Status != FormVersionStatusDto.Published)
            {
                form.Status = FormVersionStatusDto.Published;
                form.LatestPublishedVersionNumber = form.VersionNumber;
                entry.PublishedAt = timeProvider.GetUtcNow();
            }

            annotated.Status = form.Status;
        }

        return Task.FromResult(new PublishResultDto
        {
            Published = published,
            Form = annotated,
            VersionNumber = form.VersionNumber,
            LiveVersionNumber = previousLiveVersion,
            IsFirstPublish = previousLiveVersion is null,
            Revision = form.Revision,
            Status = form.Status,
            LastModifiedAt = form.LastModifiedAt,
            PublishedAt = published ? entry.PublishedAt : null,
        });
    }

    public async IAsyncEnumerable<List<FormListItemDto>> GetFormBatchesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield return _entries.Values.Select(entry => new FormListItemDto
        {
            Id = entry.Form.Id,
            Title = entry.Form.Title,
            Description = entry.Form.Description,
            CreatedAt = entry.Form.CreatedAt,
            LastModifiedAt = entry.Form.LastModifiedAt,
            LastModifiedBy = entry.Form.LastModifiedBy,
            Revision = entry.Form.Revision,
            VersionNumber = entry.Form.VersionNumber,
            Status = entry.Form.Status,
            LatestPublishedVersionNumber = entry.Form.LatestPublishedVersionNumber,
            LatestPublishedAt = entry.PublishedAt,
            PageCount = entry.Form.Pages.Count,
            QuestionCount = entry.Form.Pages.Sum(p => p.Questions.Count),
            HasSubmissions = entry.Submissions.Count > 0,
        }).ToList();
    }

    public async IAsyncEnumerable<List<SubmissionListItemDto>> GetFormSubmissionBatchesAsync(
        Guid formId,
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield return Find(formId).Submissions.ToList();
    }

    public Task DeleteFormAsync(Guid formId, CancellationToken cancellationToken = default)
    {
        if (_entries.TryGetValue(formId, out var entry) && entry.Submissions.Count > 0)
        {
            throw new HttpRequestException($"Form {formId} has responses and cannot be deleted.");
        }

        _entries.Remove(formId);
        return Task.CompletedTask;
    }

    public Task<Guid> DuplicateFormAsync(Guid sourceId, CancellationToken cancellationToken = default)
    {
        if (!_entries.TryGetValue(sourceId, out var source))
        {
            throw new InvalidOperationException($"Form {sourceId} no longer exists.");
        }

        var copy = Copy(source.Form);
        foreach (var page in copy.Pages)
        {
            page.Id = Guid.NewGuid();
            foreach (var question in page.Questions)
            {
                question.Id = Guid.NewGuid();
                foreach (var option in (question as ChoiceQuestionDto)?.Options ?? [])
                {
                    option.Id = Guid.NewGuid();
                }
            }
        }

        var title = string.IsNullOrWhiteSpace(copy.Title) ? "Copy of untitled form" : $"Copy of {copy.Title}";
        return Task.FromResult(Add(title, copy.Description, copy.Pages));
    }

    private Guid Add(string title, string? description, List<FormPageDto> pages)
    {
        // Callers already handle HttpRequestException as "the Hub refused this".
        if (_entries.Count >= MaxForms)
        {
            throw new HttpRequestException($"The demo allows at most {MaxForms} forms.");
        }

        var now = timeProvider.GetUtcNow();
        var form = new FormDto
        {
            Id = Guid.NewGuid(),
            Title = title,
            Description = description,
            CreatedAt = now,
            LastModifiedAt = now,
            Revision = 1,
            VersionNumber = 1,
            Status = FormVersionStatusDto.Draft,
            Pages = pages,
        };
        _entries.Add(form.Id, new Entry(form, null, []));
        return form.Id;
    }

    private Entry Find(Guid id) => _entries.TryGetValue(id, out var entry)
        ? entry
        : throw new HttpRequestException($"Form {id} does not exist.");

    // The editor sends its validation messages along. The Hub does not store them.
    private static List<FormPageDto> WithoutIssues(List<FormPageDto> pages)
    {
        foreach (var page in pages)
        {
            page.Issues.Clear();
            foreach (var question in page.Questions)
            {
                question.Issues.Clear();
                foreach (var option in (question as ChoiceQuestionDto)?.Options ?? [])
                {
                    option.Issues.Clear();
                }
            }
        }

        return pages;
    }

    // The same round trip as the wire, so callers never share objects with the store.
    private static FormDto Copy(FormDto form) =>
        JsonSerializer.Deserialize<FormDto>(JsonSerializer.SerializeToUtf8Bytes(form))!;

    private sealed class Entry(
        FormDto form, DateTimeOffset? publishedAt, IReadOnlyList<SubmissionListItemDto> submissions)
    {
        public FormDto Form { get; } = form;
        public DateTimeOffset? PublishedAt { get; set; } = publishedAt;
        public IReadOnlyList<SubmissionListItemDto> Submissions { get; } = submissions;
    }
}
