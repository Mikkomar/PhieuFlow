using PhieuFlow.Hub.Contracts.Submissions;

namespace PhieuFlow.FormFiller.Submissions;

/// <summary>Stands in for RabbitMQ in demo mode. Discards the answers and never logs them.</summary>
public sealed class DemoSubmissionPublisher(ILogger<DemoSubmissionPublisher> logger) : ISubmissionPublisher
{
    public Task PublishAsync(FormSubmissionRequest request, CancellationToken cancellationToken = default)
    {
        logger.LogInformation("Demo mode: discarded a submission for form {FormId}.", request.FormId);
        return Task.CompletedTask;
    }
}
