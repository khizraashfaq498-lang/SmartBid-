# SmartBid Presentation Guide

## Smart Risk Scanner
The Admin opens Risk Center and clicks Run Smart Risk Scan. The C# service groups bids by bidder using the custom HashMap wrapper. It checks rapid bidding, bid bursts, seller self-bidding and unusually large bid jumps. Each rule adds points to a risk score. Scores of 35 or more create a saved FraudAlert for admin review.

This is a transparent rule-based scanner, not a trained AI model. It flags unusual patterns for human review; it does not automatically accuse or ban users.

## DSA concepts
- HashMap: average O(1) bidder-key lookup while grouping bids.
- Max Heap: highest bid lookup.
- Linked List: chronological bid history.
- Queue: FIFO seller product approval.
- Merge Sort: product sorting/indexing.

## Demo
Login with `admin@smartbid.local` / `Admin123!`, open Risk Center, click Run Smart Risk Scan, then review any alert.


## Presentation – new features to demo
1. Explain where Max Heap, Queue, Linked List and Merge Sort are used in the project code.
2. **Auto-bid** – two users set limits; the Max Heap of limits picks the strongest, who pays only one increment above the next limit.
3. **SignalR** – open one auction in two browsers; a bid appears instantly in both (no 3-second wait).
4. **Background closer** – expired auctions close by themselves (hosted service, every 10 s) and winner/seller get notifications.
5. **Search/Sort** – categories grouped in a hand-written hash table (FNV-1a hash, chaining, resize); results ordered with Merge Sort.
6. **Analytics + Dashboards + Watchlist** – admin revenue and category charts, buyer/seller dashboards.
7. **Tests** – `dotnet test` runs xUnit tests for every custom data structure.
