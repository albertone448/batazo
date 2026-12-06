namespace Batazo.Domain.Pools;

public sealed class PoolMember
{
    private PoolMember()
    {
    }

    public PoolMember(Guid poolId, Guid userId, DateTimeOffset joinedAt)
    {
        PoolId = poolId;
        UserId = userId;
        JoinedAt = joinedAt.ToUniversalTime();
    }

    public Guid PoolId { get; private set; }

    public Guid UserId { get; private set; }

    public DateTimeOffset JoinedAt { get; private set; }
}

public enum PoolMembershipAuditAction
{
    Left = 1,
    Removed = 2,
}

public sealed class PoolMembershipAudit
{
    private PoolMembershipAudit()
    {
    }

    public PoolMembershipAudit(
        Guid poolId,
        Guid userId,
        PoolMembershipAuditAction action,
        Guid performedByUserId,
        DateTimeOffset occurredAt)
    {
        Id = Guid.NewGuid();
        PoolId = poolId;
        UserId = userId;
        Action = action;
        PerformedByUserId = performedByUserId;
        OccurredAt = occurredAt.ToUniversalTime();
    }

    public Guid Id { get; private set; }

    public Guid PoolId { get; private set; }

    public Guid UserId { get; private set; }

    public PoolMembershipAuditAction Action { get; private set; }

    public Guid PerformedByUserId { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }
}
