using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Enumerates physical drives and their SMART health.</summary>
public interface IStorageService
{
    Task<IReadOnlyList<StorageDevice>> GetStorageDevicesAsync(
        CancellationToken cancellationToken = default);
}
