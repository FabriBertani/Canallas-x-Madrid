using Canallas.Api.Configuration;
using Canallas.Api.Domain;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Canallas.Api.Services;

/// <summary>
/// Bounded cache of approved image bytes. Uses its own <see cref="MemoryCache"/> so the
/// reCAPTCHA cache can stay size-unlimited.
/// </summary>
public sealed class ApprovedImageCache : IDisposable
{
    private readonly MemoryCache _cache;
    private readonly TimeSpan _ttl;
    private readonly long _maxBytes;
    private readonly object _gate = new();
    private readonly LinkedList<string> _lru = new();
    private readonly Dictionary<string, LinkedListNode<string>> _nodes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _sizes = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _tokens = new(StringComparer.Ordinal);
    private long _residentBytes;
    private long _generation;
    private long _nextToken;

    public ApprovedImageCache(IOptions<PublicCacheOptions> options)
    {
        var configured = options.Value;
        _ttl = TimeSpan.FromSeconds(configured.ImageTtlSeconds);
        _maxBytes = configured.ImageCacheMaxBytes;
        _cache = new MemoryCache(new MemoryCacheOptions
        {
            SizeLimit = _maxBytes,
            CompactionPercentage = 1,
        });
    }

    public long ReadGeneration()
    {
        lock (_gate)
        {
            return _generation;
        }
    }

    public void Invalidate(string id)
    {
        lock (_gate)
        {
            _generation++;
            Detach(id);
            _cache.Remove(id);
        }
    }

    public StickerImageContent? TryOpen(string id)
    {
        lock (_gate)
        {
            if (!_cache.TryGetValue(id, out CachedImage? image) || image is null)
            {
                if (_sizes.ContainsKey(id))
                {
                    Detach(id);
                }

                return null;
            }

            Touch(id);

            return new StickerImageContent
            {
                Content = new MemoryStream(image.Bytes, writable: false),
                ContentType = image.ContentType,
            };
        }
    }

    public void Store(string id, long generation, byte[] bytes, string contentType)
    {
        lock (_gate)
        {
            if (generation != _generation)
            {
                return;
            }

            var length = bytes.LongLength;

            if (length <= 0 || length > _maxBytes)
            {
                return;
            }

            if (_sizes.ContainsKey(id))
            {
                Detach(id);
            }

            while (_residentBytes + length > _maxBytes)
            {
                var victim = OldestExcept(id);

                if (victim is null)
                {
                    _cache.Remove(id);
                    return;
                }

                Detach(victim);
                _cache.Remove(victim);
            }

            var token = ++_nextToken;
            _tokens[id] = token;
            _sizes[id] = length;
            _residentBytes += length;
            Touch(id);

            var entry = new MemoryCacheEntryOptions
            {
                Size = length,
                AbsoluteExpirationRelativeToNow = _ttl,
            };
            entry.RegisterPostEvictionCallback(static (key, value, _, state) =>
            {
                if (state is not ApprovedImageCache cache || key is not string id || value is not CachedImage image)
                {
                    return;
                }

                cache.Forget(id, image);
            }, this);

            _cache.Set(id, new CachedImage(bytes, contentType, token), entry);
        }
    }

    public void Dispose() => _cache.Dispose();

    private void Forget(string id, CachedImage image)
    {
        lock (_gate)
        {
            if (!_tokens.TryGetValue(id, out var token) || token != image.Token)
            {
                return;
            }

            Detach(id);
        }
    }

    private void Detach(string id)
    {
        _tokens.Remove(id);

        if (_sizes.Remove(id, out var size))
        {
            _residentBytes -= size;
        }

        if (_nodes.Remove(id, out var node))
        {
            _lru.Remove(node);
        }
    }

    private string? OldestExcept(string id)
    {
        for (var node = _lru.Last; node is not null; node = node.Previous)
        {
            if (!string.Equals(node.Value, id, StringComparison.Ordinal))
            {
                return node.Value;
            }
        }

        return null;
    }

    private void Touch(string id)
    {
        if (_nodes.TryGetValue(id, out var existing))
        {
            _lru.Remove(existing);
        }

        _nodes[id] = _lru.AddFirst(id);
    }

    private sealed record CachedImage(byte[] Bytes, string ContentType, long Token);
}
