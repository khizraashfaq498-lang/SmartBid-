using SmartBid.DSA;

namespace SmartBid.Services;

public class ApprovalQueueService
{
    public ApprovalQueue<int> Queue { get; } = new();
}
