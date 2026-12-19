using Microsoft.EntityFrameworkCore;
using SmartBid.Data;
using SmartBid.DSA;
using SmartBid.Models;

namespace SmartBid.Services;

public record ProductSearchResult(List<Product> Items, List<string> Categories);

public class ProductService(SmartBidDbContext db)
{
    public async Task<List<Product>> GetApprovedProductsAsync() => (await SearchAsync(null, null, "price_asc")).Items;

    /// <summary>
    /// Search + filter + sort. Categories are grouped in a custom hash table (average O(1) lookup)
    /// and the final list is ordered with the custom Merge Sort (O(n log n), stable).
    /// </summary>
    public async Task<ProductSearchResult> SearchAsync(string? q, string? category, string? sort)
    {
        var all = await db.Products.Include(p => p.Seller).Include(p => p.Auctions)
            .Where(p => p.IsApproved).ToListAsync();

        var index = new StringHashMap<List<Product>>();
        foreach (var product in all)
        {
            if (!index.TryGet(product.Category, out var bucket) || bucket is null)
            {
                bucket = new List<Product>();
                index.Put(product.Category, bucket);
            }
            bucket.Add(product);
        }
        var categories = index.Keys().OrderBy(c => c).ToList();

        List<Product> result;
        if (string.IsNullOrWhiteSpace(category)) result = all;
        else if (index.TryGet(category, out var hit) && hit is not null) result = new List<Product>(hit);
        else result = new List<Product>();

        if (!string.IsNullOrWhiteSpace(q))
        {
            var term = q.Trim();
            result = result.Where(p => p.Name.Contains(term, StringComparison.OrdinalIgnoreCase)
                                    || p.Description.Contains(term, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        IComparer<Product> comparer = sort switch
        {
            "price_desc" => Comparer<Product>.Create((a, b) => b.StartingPrice.CompareTo(a.StartingPrice)),
            "name" => Comparer<Product>.Create((a, b) => string.Compare(a.Name, b.Name, StringComparison.OrdinalIgnoreCase)),
            "newest" => Comparer<Product>.Create((a, b) => b.CreatedAtUtc.CompareTo(a.CreatedAtUtc)),
            _ => Comparer<Product>.Create((a, b) => a.StartingPrice.CompareTo(b.StartingPrice))
        };
        MergeSort.Sort(result, comparer);
        return new ProductSearchResult(result, categories);
    }
}
