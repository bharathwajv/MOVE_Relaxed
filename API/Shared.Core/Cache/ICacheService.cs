using System;
using System.Threading.Tasks;

namespace Shared.Core.Cache;

public interface ICacheService
{
    /// <summary>
    /// Gets a cached value by key. Returns null if not found or expired.
    /// Automatically cleans up expired entries.
    /// </summary>
    /// <typeparam name="T">Type of the cached value</typeparam>
    /// <param name="key">Cache key</param>
    /// <returns>Cached value or null if not found/expired</returns>
    Task<T?> GetAsync<T>(string key) where T : class;

    /// <summary>
    /// Sets a value in cache with specified expiry time.
    /// </summary>
    /// <typeparam name="T">Type of the value to cache</typeparam>
    /// <param name="key">Cache key</param>
    /// <param name="value">Value to cache</param>
    /// <param name="expiry">Expiry time from now</param>
    Task SetAsync<T>(string key, T value, TimeSpan expiry) where T : class;

    /// <summary>
    /// Removes a specific key from cache.
    /// </summary>
    /// <param name="key">Cache key to remove</param>
    Task RemoveAsync(string key);

    /// <summary>
    /// Clears all cached entries.
    /// </summary>
    Task ClearAsync();

    /// <summary>
    /// Clears all expired entries from cache.
    /// </summary>
    Task ClearExpiredAsync();
}

