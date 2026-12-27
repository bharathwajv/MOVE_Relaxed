using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Shared.Core.Cache;

public class CacheService : ICacheService
{
    private readonly ConcurrentDictionary<string, CacheItem> _cache = new();
    private readonly object _lockObject = new();

    public async Task<T?> GetAsync<T>(string key) where T : class
    {
        await ClearExpiredAsync();

        if (_cache.TryGetValue(key, out var item) && item != null && !item.IsExpired) return item.Value as T;

        return null;
    }

    public Task SetAsync<T>(string key, T value, TimeSpan expiry) where T : class
    {
        var expiryTime = DateTime.UtcNow.Add(expiry);
        var cacheItem = new CacheItem(value, expiryTime);

        _cache.AddOrUpdate(key, cacheItem, (k, v) => cacheItem);

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key)
    {
        _cache.TryRemove(key, out _);
        return Task.CompletedTask;
    }

    public Task ClearAsync()
    {
        _cache.Clear();
        return Task.CompletedTask;
    }

    public Task ClearExpiredAsync()
    {
        var now = DateTime.UtcNow;
        var keysToRemove = new List<string>();

        foreach (var kvp in _cache)
            if (kvp.Value.IsExpired)
                keysToRemove.Add(kvp.Key);

        foreach (var key in keysToRemove) _cache.TryRemove(key, out _);

        return Task.CompletedTask;
    }

    private class CacheItem
    {
        public CacheItem(object value, DateTime expiryTime)
        {
            Value = value;
            ExpiryTime = expiryTime;
        }

        public object Value { get; }
        public DateTime ExpiryTime { get; }
        public bool IsExpired => DateTime.UtcNow > ExpiryTime;
    }
}
