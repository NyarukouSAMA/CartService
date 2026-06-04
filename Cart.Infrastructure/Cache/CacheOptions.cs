using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Cache
{
    public class CacheOptions<TData>
    {
        public int TtlInSeconds { get; set; } = 60;
        public bool EnableJitter { get; set; } = false;
        public int TtlJitterInSeconds { get; set; } = 0;
        public bool SlidingTtlOnRead { get; set; } = false;
        public string KeyPrefix { get; set; } = string.Empty;
    }
}
