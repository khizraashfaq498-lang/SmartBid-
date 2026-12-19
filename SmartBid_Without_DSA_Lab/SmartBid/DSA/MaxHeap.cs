namespace SmartBid.DSA;

// Custom Max Heap: root always contains the largest bid amount.
public class MaxHeap<T>
{
    private readonly List<T> _items = new();
    private readonly IComparer<T> _comparer;

    public MaxHeap(IComparer<T>? comparer = null) =>
        _comparer = comparer ?? Comparer<T>.Default;

    public int Count => _items.Count;

    public void Insert(T item)
    {
        _items.Add(item);
        int i = _items.Count - 1;
        while (i > 0)
        {
            int parent = (i - 1) / 2;
            if (_comparer.Compare(_items[parent], _items[i]) >= 0) break;
            (_items[parent], _items[i]) = (_items[i], _items[parent]);
            i = parent;
        }
    }

    public T Peek()
    {
        if (_items.Count == 0) throw new InvalidOperationException("Heap is empty.");
        return _items[0];
    }

    public T ExtractMax()
    {
        if (_items.Count == 0) throw new InvalidOperationException("Heap is empty.");
        T max = _items[0];
        T last = _items[^1];
        _items.RemoveAt(_items.Count - 1);
        if (_items.Count == 0) return max;
        _items[0] = last;
        HeapifyDown(0);
        return max;
    }

    private void HeapifyDown(int i)
    {
        while (true)
        {
            int left = 2 * i + 1, right = 2 * i + 2, largest = i;
            if (left < _items.Count && _comparer.Compare(_items[left], _items[largest]) > 0) largest = left;
            if (right < _items.Count && _comparer.Compare(_items[right], _items[largest]) > 0) largest = right;
            if (largest == i) break;
            (_items[i], _items[largest]) = (_items[largest], _items[i]);
            i = largest;
        }
    }
}
