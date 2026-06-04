using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Cart.Infrastructure.Cache
{
    /// <summary>
    /// Представляет результат операции поиска в кэше, указывая, было ли найдено запрашиваемое значение, и предоставляя
    /// связанное значение, если оно доступно.
    /// </summary>
    /// <typeparam name="TData">Тип данных, хранящихся в кэше.</typeparam>
    /// <param name="Found">Указывает, было ли найдено запрашиваемое значение в кэше.</param>
    /// <param name="Value">Кэшированные данные, если они найдены; в противном случае - null.</param>
    public readonly record struct CacheResult<TData>(bool Found, TData? Value);

    public interface ICacheService<TData>
    {
        /// <summary>
        /// Пытается получить данные из кэша по ключу. Если данные не найдены, может использовать предоставленную фабрику для создания данных,
        /// которая будет вызвана с токеном отмены.
        /// </summary>
        /// <typeparam name="TData">Тип данных, хранящихся в кэше.</typeparam>
        /// <param name="key">Ключ поиска.</param>
        /// <param name="factory">Необязательная асинхронная фабрика для создания данных, если они не найдены в кэше. Она принимает ключ и токен отмены.</param>
        /// <param name="ct">Токен отмены.</param>
        /// <returns>Результат операции поиска в кэше.</returns>
        public Task<CacheResult<TData>> GetOrAddAsync(string key, Func<string, CancellationToken, Task<TData?>>? factory = null, CancellationToken ct = default);

        /// <summary>
        /// Устанавливает значение в кэше по ключу. Если значение уже существует, оно будет перезаписано.
        /// </summary>
        /// <typeparam name="TData">Тип данных, хранящихся в кэше.</typeparam>
        /// <param name="key">Ключ поиска.</param>
        /// <param name="data">Набор данных.</param>
        /// <param name="ct">Токен отмены.</param>
        public Task SetCacheAsync(string key, TData data, CancellationToken ct = default);

        /// <summary>
        /// Удаляет данные из кэша по ключу. Если данных по этому ключу нет, операция будет проигнорирована.
        /// </summary>
        /// <param name="key">Ключ поиска.</param>
        /// <param name="ct">Токен отмены.</param>
        public Task InvalidateKeyAsync(string key, CancellationToken ct = default);
    }
}
