using SmartBid.DSA;
using Xunit;

namespace SmartBid.Tests;

public class MaxHeapTests
{
    [Fact]
    public void Peek_ReturnsLargestInserted()
    {
        var heap = new MaxHeap<int>();
        foreach (var v in new[] { 5, 90, 12, 40, 7 }) heap.Insert(v);
        Assert.Equal(90, heap.Peek());
        Assert.Equal(5, heap.Count);
    }
    [Fact]
    public void ExtractMax_ReturnsDescendingOrder()
    {
        var heap = new MaxHeap<int>();
        foreach (var v in new[] { 3, 8, 1, 9, 4, 7 }) heap.Insert(v);
        var result = new List<int>();
        while (heap.Count > 0) result.Add(heap.ExtractMax());
        Assert.Equal(new[] { 9, 8, 7, 4, 3, 1 }, result);
    }
    [Fact]
    public void EmptyHeap_Throws()
    {
        var heap = new MaxHeap<int>();
        Assert.Throws<InvalidOperationException>(() => heap.Peek());
        Assert.Throws<InvalidOperationException>(() => heap.ExtractMax());
    }
}

public class MergeSortTests
{
    [Fact]
    public void Sort_OrdersAscending()
    {
        var data = new List<int> { 5000, 120000, 3500, 18000, 9000 };
        MergeSort.Sort(data);
        Assert.Equal(new[] { 3500, 5000, 9000, 18000, 120000 }, data);
    }

    [Fact]
    public void Sort_IsStable()
    {
        var data = new List<(int Key, string Tag)> { (2, "a"), (1, "x"), (2, "b"), (1, "y") };
        MergeSort.Sort(data, Comparer<(int Key, string Tag)>.Create((l, r) => l.Key.CompareTo(r.Key)));
        Assert.Equal(new[] { "x", "y", "a", "b" }, data.Select(d => d.Tag));
    }

    [Fact]
    public void Sort_HandlesEmptyAndSingle()
    {
        var empty = new List<int>(); MergeSort.Sort(empty);
        var one = new List<int> { 1 }; MergeSort.Sort(one);
        Assert.Empty(empty); Assert.Single(one);
    }
}

public class LinkedListAndQueueTests
{
    [Fact]
    public void BidHistory_KeepsInsertionOrder()
    {
        var list = new BidHistoryLinkedList<int>();
        foreach (var v in new[] { 100, 200, 300 }) list.AddLast(v);
        Assert.Equal(new[] { 100, 200, 300 }, list.ToEnumerable());
        Assert.Equal(3, list.Count);
    }

    [Fact]
    public void ApprovalQueue_IsFifo()
    {
        var q = new ApprovalQueue<string>();
        q.Enqueue("first"); q.Enqueue("second");
        Assert.Equal("first", q.Dequeue());
        Assert.Equal("second", q.Dequeue());
        Assert.Throws<InvalidOperationException>(() => q.Dequeue());
    }
}

public class StringHashMapTests
{
    [Fact]
    public void PutAndGet_IsCaseInsensitive()
    {
        var map = new StringHashMap<int>();
        map.Put("Electronics", 1);
        Assert.True(map.TryGet("electronics", out var v));
        Assert.Equal(1, v);
        Assert.False(map.TryGet("Vehicles", out _));
    }

    [Fact]
    public void Put_SameKeyOverwrites_AndResizeKeepsAllKeys()
    {
        var map = new StringHashMap<int>();
        for (var i = 0; i < 100; i++) map.Put("key" + i, i);
        map.Put("key5", 555);
        Assert.Equal(100, map.Count);
        Assert.True(map.TryGet("key5", out var five)); Assert.Equal(555, five);
        Assert.True(map.TryGet("key99", out var last)); Assert.Equal(99, last);
        Assert.Equal(100, map.Keys().Count());
    }
}

public class ProductHashMapTests
{
    [Fact]
    public void AddAndTryGet_ReturnsProductById()
    {
        var map = new ProductHashMap<string>();
        map.Add(12, "Vintage Camera");
        Assert.True(map.TryGet(12, out var product));
        Assert.Equal("Vintage Camera", product);
        Assert.False(map.TryGet(99, out _));
    }

    [Fact]
    public void Add_SameIdReplacesPreviousValue()
    {
        var map = new ProductHashMap<string>();
        map.Add(12, "Old name");
        map.Add(12, "Updated name");
        Assert.True(map.TryGet(12, out var product));
        Assert.Equal("Updated name", product);
    }
}
