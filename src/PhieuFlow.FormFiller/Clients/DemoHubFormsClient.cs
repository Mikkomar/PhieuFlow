using System.Runtime.CompilerServices;
using PhieuFlow.Demo;
using PhieuFlow.Hub.Contracts.Forms;
using PhieuFlow.Hub.Contracts.Publishing;

namespace PhieuFlow.FormFiller.Clients;

/// <summary>Stands in for the Hub in demo mode and serves the published sample forms.</summary>
public sealed class DemoHubFormsClient(TimeProvider timeProvider) : IHubFormsClient
{
    private readonly List<SampleForm> _forms = SampleForms.Create(timeProvider.GetUtcNow())
        .Where(s => s.Form.Status == FormVersionStatusDto.Published)
        .ToList();

    public async IAsyncEnumerable<List<PublishedFormListItemDto>> GetPublishedFormBatchesAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        await Task.CompletedTask;
        yield return _forms.Select(s => new PublishedFormListItemDto
        {
            Id = s.Form.Id,
            Title = s.Form.Title,
            Description = s.Form.Description,
            VersionNumber = s.Form.VersionNumber,
            PublishedAt = s.PublishedAt,
            PageCount = s.Form.Pages.Count,
        }).ToList();
    }

    public Task<PublishedFormDto?> GetPublishedFormByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var form = _forms.FirstOrDefault(s => s.Form.Id == id)?.Form;
        return Task.FromResult(form is null
            ? null
            : new PublishedFormDto
            {
                Id = form.Id,
                VersionNumber = form.VersionNumber,
                Title = form.Title,
                Description = form.Description,
                Pages = form.Pages,
            });
    }
}
