namespace HttpsRedirectDemo.Api.Domain.ApiHandlers.Devices;

/// <summary>
/// Handler business logic for the GetDevices operation.
/// </summary>
public sealed class GetDevicesHandler : IGetDevicesHandler
{
    private readonly DeviceInMemoryRepository repository;

    public GetDevicesHandler(DeviceInMemoryRepository repository)
        => this.repository = repository;

    /// <summary>
    /// Executes the GetDevices operation.
    /// </summary>
    public Task<GetDevicesResult> ExecuteAsync(
        CancellationToken cancellationToken = default)
        => Task.FromResult(GetDevicesResult.Ok(repository.GetAllAsync(cancellationToken)));
}