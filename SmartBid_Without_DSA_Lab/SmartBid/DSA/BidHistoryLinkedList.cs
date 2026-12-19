namespace SmartBid.DSA;

// Custom singly linked list used to demonstrate chronological bid history.
public class BidHistoryLinkedList<T>
{
    private sealed class Node(T value)
    {
        public T Value = value;
        public Node? Next;
    }

    private Node? _head;
    private Node? _tail;
    public int Count { get; private set; }

    public void AddLast(T value)
    {
        var node = new Node(value);
        if (_head is null) _head = _tail = node;
        else { _tail!.Next = node; _tail = node; }
        Count++;
    }

    public IEnumerable<T> ToEnumerable()
    {
        var current = _head;
        while (current is not null) { yield return current.Value; current = current.Next; }
    }
}
