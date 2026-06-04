using Confluent.Kafka;
using Microsoft.Extensions.Options;
using StackExchange.Redis;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Cache
{
    public class RedisCacheService<TData> : ICacheService<TData>
    {
        private readonly IDatabaseAsync _db;
        private readonly CacheOptions<TData> _options;

        private readonly ConcurrentDictionary<string, Lazy<Task<TData?>>> _factoryCache = new();

        public RedisCacheService(
            IConnectionMultiplexer multiplexer,
            IOptions<CacheOptions<TData>> options
            ) 
        {
            _db = multiplexer.GetDatabase();
            _options = options.Value;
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
            var cached = await _db.StringGetAsync(fullKey);
            if (cached.HasValue)
            {
                if (_options.SlidingTtlOnRead)
                {
                    await _db.KeyExpireAsync(fullKey, TimeSpan.FromSeconds(GetTtl()));
                }

                return new CacheResult<TData>(true, JsonSerializer.Deserialize<TData>(cached!));
            }

            if (sourceFactory != null)
            {
                var factoryTask = _factoryCache.GetOrAdd(key, (key) => new Lazy<Task<TData?>>(async () => {
                    var dataFromSource = await sourceFactory(key, ct);

                    if (dataFromSource != null)
                    {
                        await SetCacheAsync(key, dataFromSource, ct);
                    }

                    return dataFromSource;
                }));

                var data = await factoryTask.Value;
                if (data == null)
                {
                    return new CacheResult<TData>(false, default);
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

            await _db.StringSetAsync(GetKey(key), JsonSerializer.Serialize(data), TimeSpan.FromSeconds(GetTtl()));
        }

        /// <inheritdoc/>
        public async Task InvalidateKeyAsync(string key, CancellationToken ct = default)
        {
            ct.ThrowIfCancellationRequested();

            if (string.IsNullOrEmpty(key))
            {
                throw new ArgumentNullException(nameof(key));
            }

            await _db.KeyDeleteAsync(GetKey(key));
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
