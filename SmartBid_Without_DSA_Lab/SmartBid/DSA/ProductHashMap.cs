namespace SmartBid.DSA;

// Wrapper around Dictionary to demonstrate average O(1) key lookup.
public class ProductHashMap<T>
{
    private readonly Dictionary<int, T> _map = new();
    public void Add(int id, T item) => _map[id] = item;
    public bool TryGet(int id, out T? item) => _map.TryGetValue(id, out item);
}
