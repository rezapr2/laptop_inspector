using LaptopInspector.Core.Models;

namespace LaptopInspector.Core.Abstractions;

/// <summary>Collects machine identity, firmware, OS, CPU, GPU and RAM information.</summary>
public interface ISystemInfoService
{
    /// <summary>Gathers a full <see cref="SystemInfo"/> snapshot.</summary>
    Task<SystemInfo> GetSystemInfoAsync(CancellationToken cancellationToken = default);
}
