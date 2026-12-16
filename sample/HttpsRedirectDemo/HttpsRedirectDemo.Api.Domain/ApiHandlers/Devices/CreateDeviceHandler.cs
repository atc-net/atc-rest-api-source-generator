namespace HttpsRedirectDemo.Api.Domain.ApiHandlers.Devices;

/// <summary>
/// Handler business logic for the CreateDevice operation.
/// </summary>
public sealed class CreateDeviceHandler : ICreateDeviceHandler
{
    private readonly DeviceInMemoryRepository repository;

    public CreateDeviceHandler(DeviceInMemoryRepository repository)
        => this.repository = repository;

    /// <summary>
    /// Executes the CreateDevice operation.
    /// </summary>
    public Task<CreateDeviceResult> ExecuteAsync(
        CreateDeviceParameters parameters,
        CancellationToken cancellationToken = default)
    {
        var device = repository.Add(parameters.Request.Name);

        return Task.FromResult(CreateDeviceResult.Created(device, $"/api/v1/devices/{device.Id}"));
    }
}