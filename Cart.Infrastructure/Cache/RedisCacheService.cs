using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System;
using System.Collections.Concurrent;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Cache
{
    public class RedisCacheService<TData> : ICacheService<TData>
    {
        private readonly IDatabaseAsync _db;
        private readonly CacheOptions<TData> _options;
        private readonly ILogger<RedisCacheService<TData>> _logger;

        private readonly ConcurrentDictionary<string, Lazy<Task<TData?>>> _factoryCache = new();

        public RedisCacheService(
            IConnectionMultiplexer multiplexer,
            IOptions<CacheOptions<TData>> options,
            ILogger<RedisCacheService<TData>> logger
            ) 
        {
            _db = multiplexer.GetDatabase();
            _options = options.Value;
            _logger = logger;
        }

        ///<inheritdoc/>
        public async Task<CacheResult<TData>> GetOrAddAsync(
            string key,
            Func<string, CancellationToken, Task<TData?>>? sourceFactory = null,
            CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            string fullKey = GetKey(key);
            RedisValue cached;
            try
            {
                cached = await _db.StringGetAsync(fullKey);
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Error accessing Redis cache for key {Key}", fullKey);
                cached = RedisValue.Null;
            }

            if (cached.HasValue)
            {
                if (_options.SlidingTtlOnRead)
                {
                    try
                    {
                        await _db.KeyExpireAsync(fullKey, TimeSpan.FromSeconds(GetTtl()));
                    }
                    catch (RedisException ex)
                    {
                        _logger.LogWarning(ex, "Error setting expiration for key {Key}", fullKey);
                    }
                }

                return new CacheResult<TData>(true, JsonSerializer.Deserialize<TData>(cached!));
            }

            if (sourceFactory != null)
            {
                var factoryTask = _factoryCache.GetOrAdd(key, (key) => new Lazy<Task<TData?>>(async () => {
                    var dataFromSource = await sourceFactory(key, CancellationToken.None);

                    if (dataFromSource != null)
                    {
                        await SetCacheAsync(key, dataFromSource, CancellationToken.None);
                    }

                    return dataFromSource;
                }));

                TData? data = default;

                try
                {
                    data = await factoryTask.Value.WaitAsync(ct);
                }
                finally
                {
                    _factoryCache.TryRemove(key, out _);
                }

                if (data == null)
                {
                    return new CacheResult<TData>(false, data);
                }

                return new CacheResult<TData>(true, data);
            }

            return new CacheResult<TData>(false, default);
        }

        /// <inheritdoc/>
        public async Task SetCacheAsync(string key, TData data, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            try
            {
                await _db.StringSetAsync(GetKey(key), JsonSerializer.Serialize(data), TimeSpan.FromSeconds(GetTtl()));
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Error setting cache for key {Key}", key);
            }
        }

        /// <inheritdoc/>
        public async Task InvalidateKeyAsync(string key, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            try
            {
                await _db.KeyDeleteAsync(GetKey(key));
            }
            catch (RedisException ex)
            {
                _logger.LogWarning(ex, "Error invalidating cache for key {Key}", key);
            }
        }

        private string GetKey(string key)
        {
            return string.IsNullOrEmpty(_options.KeyPrefix) ? key : $"{_options.KeyPrefix}:{key}";
        }

        private int GetTtl()
        {
            // Random.Shared.Next is thread-safe and can be used in concurrent scenarios
            return _options.EnableJitter 
                ? _options.TtlInSeconds + Random.Shared.Next(-_options.TtlJitterInSeconds, _options.TtlJitterInSeconds)
                : _options.TtlInSeconds;
        }
    }
}
