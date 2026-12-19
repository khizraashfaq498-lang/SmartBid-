# SmartBid – Viva Quick Notes

**Why ASP.NET Core MVC?**
It separates Models, Views and Controllers and supports a structured C# web application.

**Why SQL Server?**
Auction users, products, bids and transactions need persistent relational storage.

**Why Max Heap?**
The highest bid is at the root. Peek is O(1), insertion is O(log n).

**Why not just sort all bids?**
Sorting all bids after every new bid is more work. A heap is designed for repeated priority retrieval.

**Why Linked List for bid history?**
It demonstrates node-based chronological storage. This prototype builds the list from database records.

**Why Queue for approvals?**
FIFO means the earliest pending product request is processed first.

**Why HashMap?**
Average O(1) lookup by product ID.

**What is anti-sniping?**
A valid bid in the final 30 seconds extends the end time by 30 seconds.

**What is reserve price?**
The seller's minimum acceptable sale amount. If the highest bid is lower, the result is No Sale.

**How are bids protected?**
The server validates the auction and bid amount inside a serializable database transaction.

**Is it production ready?**
No. It is a classroom prototype. A production system needs additional security hardening, concurrency retry policies, monitoring, payment integration and background auction closing.


## Viva notes – new features
1. Explain where Max Heap, Queue, Linked List and Merge Sort are used in the project code.
2. **Auto-bid** – two users set limits; the Max Heap of limits picks the strongest, who pays only one increment above the next limit.
3. **SignalR** – open one auction in two browsers; a bid appears instantly in both (no 3-second wait).
4. **Background closer** – expired auctions close by themselves (hosted service, every 10 s) and winner/seller get notifications.
5. **Search/Sort** – categories grouped in a hand-written hash table (FNV-1a hash, chaining, resize); results ordered with Merge Sort.
6. **Analytics + Dashboards + Watchlist** – admin revenue and category charts, buyer/seller dashboards.
7. **Tests** – `dotnet test` runs xUnit tests for every custom data structure.
