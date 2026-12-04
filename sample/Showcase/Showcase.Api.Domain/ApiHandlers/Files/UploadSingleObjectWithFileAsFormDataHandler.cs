namespace Showcase.Api.Domain.ApiHandlers.Files;

/// <summary>
/// Handler business logic for the UploadSingleObjectWithFileAsFormData operation.
/// Stores a file with associated metadata in the in-memory repository.
/// </summary>
public sealed class UploadSingleObjectWithFileAsFormDataHandler : IUploadSingleObjectWithFileAsFormDataHandler
{
    private static readonly ActivitySource ActivitySource = new("Showcase.Handlers.Files.UploadSingleObjectWithFileAsFormData");
    private readonly FileInMemoryRepository repository;

    public UploadSingleObjectWithFileAsFormDataHandler(
        FileInMemoryRepository repository)
    {
        this.repository = repository;
    }

    public async Task<UploadSingleObjectWithFileAsFormDataResult> ExecuteAsync(
        UploadSingleObjectWithFileAsFormDataParameters parameters,
        CancellationToken cancellationToken = default)
    {
        using var activity = ActivitySource.StartActivity("UploadSingleObjectWithFileAsFormData");

        if (parameters.Request is null)
        {
            return UploadSingleObjectWithFileAsFormDataResult.Ok();
        }

        var request = parameters.Request;

        // Log the metadata (in a real app, you'd store this too)
        var itemName = request.ItemName;
        var items = request.Items;

        // Store the file if present
        if (request.File is not null)
        {
            using var memoryStream = new MemoryStream();
            await request.File
                .CopyToAsync(memoryStream, cancellationToken)
                .ConfigureAwait(false);

            var content = memoryStream.ToArray();

            // Use ItemName as base for filename, with tags info - and the author from the metadata, which the client
            // sent as an application/x-www-form-urlencoded part of the form (as the specification's encoding names)
            var author = request.Metadata?.Author is { Length: > 0 } name ? $"{name}-" : string.Empty;
            var fileName = $"{author}{itemName}-{string.Join("-", items)}.bin";

            await repository
                .SaveAsync(fileName, "application/octet-stream", content, cancellationToken)
                .ConfigureAwait(false);
        }

        return UploadSingleObjectWithFileAsFormDataResult.Ok();
    }
}