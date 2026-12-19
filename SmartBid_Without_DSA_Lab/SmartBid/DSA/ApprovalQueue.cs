namespace SmartBid.DSA;

// Simple custom FIFO queue for pending product approvals.
public class ApprovalQueue<T>
{
    private readonly LinkedList<T> _items = new();
    public int Count => _items.Count;
    public void Enqueue(T item) => _items.AddLast(item);
    public T Dequeue()
    {
        if (_items.First is null) throw new InvalidOperationException("Queue is empty.");
        T value = _items.First.Value;
        _items.RemoveFirst();
        return value;
    }
}
