using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Enumerates network adapters and reports internet connectivity.</summary>
public interface INetworkService
{
    Task<IReadOnlyList<NetworkAdapterInfo>> GetAdaptersAsync(
        CancellationToken cancellationToken = default);

    /// <summary>Pings a well-known host to confirm outbound internet access.</summary>
    Task<bool> HasInternetAsync(CancellationToken cancellationToken = default);
}
