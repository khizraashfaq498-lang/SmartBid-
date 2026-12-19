# SmartBid – Intelligent Online Auction System

A classroom DSA project built with C# and ASP.NET Core MVC (.NET 8), Entity Framework Core and SQL Server LocalDB.

## Main modules
- Registration and login with cookie authentication and password hashing
- Buyer, Seller and Admin roles
- Seller product submission and admin approval
- Auction creation, bid validation and persistent bid history
- Custom Max Heap for highest-bid selection
- Custom singly linked list for chronological bid history
- Custom FIFO queue for product approval workflow
- HashMap wrapper and Merge Sort for product indexing/sorting
- Anti-sniping extension: valid bid in final 30 seconds adds 30 seconds
- Reserve price check when an auction is closed
- Smart Risk Scanner with admin alert review queue
- Responsive pastel interface (lavender, blush, sage and ivory) with the SmartBid gavel logo

## Smart Risk Scanner
Checks 3+ bids in 20 seconds, 5+ bids in 60 seconds, seller self-bidding and bid jumps of at least 4x the preceding competing bid. Scores from 0–100; alerts at 35 or above are saved for admin review. This is a transparent rule-based heuristic, **not a trained AI/ML model**. Alerts are not proof of fraud and require human review.

## Requirements and run
- .NET 8 SDK
- Visual Studio 2022 (ASP.NET and web development workload)
- SQL Server LocalDB
1. Extract the ZIP and open `SmartBid.csproj`.
2. Restore NuGet packages.
3. Confirm LocalDB is installed.
4. Press F5 or run `dotnet restore` then `dotnet run`.
5. First run creates the database and seeds demo data.

## Demo accounts
- Admin: `admin@smartbid.local` / `Admin123!`
- Seller: `seller@smartbid.local` / `Seller123!`
- Buyer: `buyer@smartbid.local` / `Buyer123!`

## Demo
Login as Admin, open Risk Center, click Run Smart Risk Scan, then review any saved alert. For alerts to appear, place multiple bids first or test seller self-bidding.

## Prototype boundaries
The Smart Risk Scanner is a transparent rule-based heuristic, not a trained AI/ML model. Alerts are not proof of fraud and require human review. This is a classroom prototype; no payment gateway or production fraud-prevention service is included.

## New in this version
- **SignalR live bidding** – bids, price and leader update instantly on every open auction page (polling is only a fallback).
- **Background auction closer** – a hosted service closes expired auctions every 10 seconds, even if nobody opens the page.
- **Auto-bid (proxy bidding)** – a buyer sets a maximum; the system bids in minimum steps. Limits are compared with the custom Max Heap. Auto-bids are excluded from the burst rules of the risk scanner.
- **Notifications** – bell icon with unread count: outbid, auction won/sold/no sale, auto-bid limit reached, product approved/rejected.
- **Search, filter and sort** – marketplace uses a custom hand-written hash table (categories) and Merge Sort (price/name/newest).
- **Watchlist**, **Buyer/Seller dashboards**, **Admin analytics** (revenue, sales by category, bids in last 7 days) and product **Reject** action.
- DSA concepts are implemented in the auction workflow; there is no separate DSA Lab page.
- **Unit tests** – `SmartBid.Tests` (xUnit) covers MaxHeap, MergeSort, LinkedList, Queue and StringHashMap. Run `dotnet test` from the solution folder.

### Upgrading from the previous ZIP
New tables/columns were added. On first start the app detects the old database and automatically rebuilds it with fresh demo data (old demo data is lost). You can also delete the `SmartBidDb` database manually.
