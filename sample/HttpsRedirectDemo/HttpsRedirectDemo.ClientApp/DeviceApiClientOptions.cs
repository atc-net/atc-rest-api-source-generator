namespace HttpsRedirectDemo.ClientApp;

/// <summary>
/// The client options: the base address and the timeout of <see cref="AtcRestClientOptions"/>, plus the name of the
/// HTTP client the endpoints send through.
/// </summary>
public sealed class DeviceApiClientOptions : AtcRestClientOptions
{
    public string ApiClientName { get; set; } = Constants.HttpClientName;

    public override string ToString()
        => $"{nameof(ApiClientName)}: {ApiClientName}, {nameof(BaseAddress)}: {BaseAddress}, {nameof(Timeout)}: {Timeout}";
}