namespace SmartBid.DSA;

public static class MergeSort
{
    public static void Sort<T>(IList<T> list, IComparer<T>? comparer = null)
    {
        if (list.Count <= 1) return;
        comparer ??= Comparer<T>.Default;
        var buffer = new T[list.Count];
        SortRange(list, buffer, 0, list.Count - 1, comparer);
    }

    private static void SortRange<T>(IList<T> a, T[] b, int left, int right, IComparer<T> cmp)
    {
        if (left >= right) return;
        int mid = left + (right - left) / 2;
        SortRange(a, b, left, mid, cmp);
        SortRange(a, b, mid + 1, right, cmp);
        int i = left, j = mid + 1, k = left;
        while (i <= mid && j <= right)
            b[k++] = cmp.Compare(a[i], a[j]) <= 0 ? a[i++] : a[j++];
        while (i <= mid) b[k++] = a[i++];
        while (j <= right) b[k++] = a[j++];
        for (int x = left; x <= right; x++) a[x] = b[x];
    }
}
