namespace HttpsRedirectDemo.Api.Domain.Repositories;

public sealed class DeviceInMemoryRepository
{
    private readonly Lock lockObject = new();
    private readonly List<Device> devices =
    [
        new(Guid.Parse("8f2a6a1e-3c1b-4c7a-9a52-0a1f3e4b5c01"), "Meter 1"),
        new(Guid.Parse("8f2a6a1e-3c1b-4c7a-9a52-0a1f3e4b5c02"), "Meter 2"),
        new(Guid.Parse("8f2a6a1e-3c1b-4c7a-9a52-0a1f3e4b5c03"), "Meter 3"),
    ];

    public async IAsyncEnumerable<Device> GetAllAsync(
        [EnumeratorCancellation] CancellationToken cancellationToken = default)
    {
        Device[] snapshot;

        lock (lockObject)
        {
            snapshot = [.. devices];
        }

        foreach (var device in snapshot)
        {
            // Read one by one, as a store would page them
            await Task.Yield();
            cancellationToken.ThrowIfCancellationRequested();

            yield return device;
        }
    }

    public Device? GetById(Guid id)
    {
        lock (lockObject)
        {
            return devices.Find(d => d.Id == id);
        }
    }

    public Device Add(string name)
    {
        var device = new Device(Guid.NewGuid(), name);

        lock (lockObject)
        {
            devices.Add(device);
        }

        return device;
    }
}