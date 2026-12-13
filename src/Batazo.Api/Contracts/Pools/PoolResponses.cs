namespace Batazo.Api.Contracts.Pools;

public sealed record ActiveCompetitionOptionResponse(
    Guid Id,
    string Name,
    string Season);

public sealed record ScoringRulesResponse(
    int ExactPoints,
    int DifferencePoints,
    int OutcomePoints);

public sealed record PoolSummaryResponse(
    Guid Id,
    string Name,
    string CompetitionName,
    string CompetitionSeason,
    bool IsAdmin,
    int MemberCount,
    ScoringRulesResponse ScoringRules,
    DateTimeOffset JoinedAt,
    bool IsFinalized = false,
    DateTimeOffset? FinalizedAt = null);

public sealed record PoolDetailResponse(
    Guid Id,
    string Name,
    Guid CompetitionId,
    string CompetitionName,
    string CompetitionSeason,
    bool IsAdmin,
    string? InviteCode,
    int MemberCount,
    ScoringRulesResponse ScoringRules,
    DateTimeOffset CreatedAt,
    bool IsCustomCompetition = false,
    bool IsFinalized = false,
    DateTimeOffset? FinalizedAt = null,
    IReadOnlyList<string>? Winners = null);

public sealed record JoinPoolResponse(
    Guid PoolId,
    string PoolName,
    bool AlreadyMember);

public sealed record PoolMemberResponse(
    Guid UserId,
    string Username,
    DateTimeOffset JoinedAt,
    bool IsAdmin,
    bool IsCurrentUser);

public sealed record InviteCodeResponse(string InviteCode);
