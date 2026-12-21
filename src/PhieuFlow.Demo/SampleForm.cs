using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Submissions;

namespace PhieuFlow.Demo;

/// <summary>One sample form, with its publish time and its responses.</summary>
public sealed record SampleForm(
    FormDto Form,
    DateTimeOffset? PublishedAt,
    IReadOnlyList<SubmissionListItemDto> Submissions);
