namespace SmartRecruit.Web.Services;

public interface ICandidateService
{
    Task<int> ProcessCandidateAsync(
        int jobDescriptionId,
        string fullName,
        IFormFile cvFile,
        CancellationToken cancellationToken = default);
}