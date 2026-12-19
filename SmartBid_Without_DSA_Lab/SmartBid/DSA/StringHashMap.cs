namespace SmartBid.DSA;

/// <summary>
/// Hand-written hash table (separate chaining) with string keys.
/// Used to group products by category so each category is found in average O(1).
/// </summary>
public class StringHashMap<T>
{
    private sealed class Entry(string key, T value)
    {
        public string Key = key;
        public T Value = value;
        public Entry? Next;
    }

    private Entry?[] _buckets = new Entry?[16];
    public int Count { get; private set; }

    private static int Hash(string key, int size)
    {
        unchecked
        {
            uint h = 2166136261;                       // FNV-1a hash
            foreach (var c in key.ToLowerInvariant()) { h ^= c; h *= 16777619; }
            return (int)(h % (uint)size);
        }
    }

    public void Put(string key, T value)
    {
        if (Count >= _buckets.Length * 3 / 4) Resize();
        var i = Hash(key, _buckets.Length);
        for (var e = _buckets[i]; e is not null; e = e.Next)
            if (string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase)) { e.Value = value; return; }
        _buckets[i] = new Entry(key, value) { Next = _buckets[i] };
        Count++;
    }

    public bool TryGet(string key, out T? value)
    {
        for (var e = _buckets[Hash(key, _buckets.Length)]; e is not null; e = e.Next)
            if (string.Equals(e.Key, key, StringComparison.OrdinalIgnoreCase)) { value = e.Value; return true; }
        value = default;
        return false;
    }

    public IEnumerable<string> Keys()
    {
        foreach (var head in _buckets)
            for (var e = head; e is not null; e = e.Next) yield return e.Key;
    }

    private void Resize()
    {
        var old = _buckets;
        _buckets = new Entry?[old.Length * 2];
        foreach (var head in old)
            for (var e = head; e is not null;)
            {
                var next = e.Next;
                var i = Hash(e.Key, _buckets.Length);
                e.Next = _buckets[i];
                _buckets[i] = e;
                e = next;
            }
    }
}
