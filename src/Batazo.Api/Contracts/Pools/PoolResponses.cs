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
    DateTimeOffset JoinedAt);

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
    DateTimeOffset CreatedAt);

public sealed record JoinPoolResponse(
    Guid PoolId,
    string PoolName,
    bool AlreadyMember);
