namespace HttpsRedirectDemo.Api.Domain.ApiHandlers.Devices;

/// <summary>
/// Handler business logic for the GetDeviceById operation.
/// </summary>
public sealed class GetDeviceByIdHandler : IGetDeviceByIdHandler
{
    private readonly DeviceInMemoryRepository repository;

    public GetDeviceByIdHandler(DeviceInMemoryRepository repository)
        => this.repository = repository;

    /// <summary>
    /// Executes the GetDeviceById operation.
    /// </summary>
    public Task<GetDeviceByIdResult> ExecuteAsync(
        GetDeviceByIdParameters parameters,
        CancellationToken cancellationToken = default)
        => Task.FromResult(repository.GetById(parameters.DeviceId) is { } device
            ? GetDeviceByIdResult.Ok(device)
            : GetDeviceByIdResult.NotFound($"Device '{parameters.DeviceId}' was not found."));
}