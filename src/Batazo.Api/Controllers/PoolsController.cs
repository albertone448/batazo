using System.Security.Claims;
using Batazo.Api.Contracts.Pools;
using Batazo.Api.Errors;
using Batazo.Api.Security;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

namespace Batazo.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/pools")]
public sealed class PoolsController(
    BatazoDbContext db,
    TimeProvider timeProvider) : ControllerBase
{
    private const int MaxInviteCodeAttempts = 5;

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PoolSummaryResponse>>> ListMine(
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();

        var items = await (
                from pm in db.PoolMembers.AsNoTracking()
                join p in db.Pools.AsNoTracking() on pm.PoolId equals p.Id
                join c in db.Competitions.AsNoTracking() on p.CompetitionId equals c.Id
                where pm.UserId == userId
                orderby pm.JoinedAt descending
                select new PoolSummaryResponse(
                    p.Id,
                    p.Name,
                    c.Name,
                    c.Season,
                    p.AdminUserId == userId,
                    db.PoolMembers.Count(m => m.PoolId == p.Id),
                    new ScoringRulesResponse(
                        p.ScoringRules.ExactPoints,
                        p.ScoringRules.DifferencePoints,
                        p.ScoringRules.OutcomePoints),
                    pm.JoinedAt,
                    p.FinalizedAt != null,
                    p.FinalizedAt))
            .ToListAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{poolId:guid}")]
    public async Task<IActionResult> GetById(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();

        var detail = await (
                from p in db.Pools.AsNoTracking()
                join c in db.Competitions.AsNoTracking() on p.CompetitionId equals c.Id
                where p.Id == poolId
                select new PoolDetailResponse(
                    p.Id,
                    p.Name,
                    c.Id,
                    c.Name,
                    c.Season,
                    access.IsPoolAdmin,
                    access.IsPoolAdmin && p.FinalizedAt == null ? p.InviteCode : null,
                    db.PoolMembers.Count(m => m.PoolId == p.Id),
                    new ScoringRulesResponse(
                        p.ScoringRules.ExactPoints,
                        p.ScoringRules.DifferencePoints,
                        p.ScoringRules.OutcomePoints),
                    p.CreatedAt,
                    c.IsCustom,
                    p.FinalizedAt != null,
                    p.FinalizedAt,
                    p.FinalizedAt == null
                        ? null
                        : db.PoolFinalStandings
                            .Where(s => s.PoolId == p.Id && s.Position == 1)
                            .OrderBy(s => s.Username)
                            .Select(s => s.Username)
                            .ToList()))
            .SingleOrDefaultAsync(cancellationToken);

        if (detail is null)
        {
            return PoolErrors.PoolNotFound.ToProblemResult(HttpContext);
        }

        return Ok(detail);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        CreatePoolRequest request,
        CancellationToken cancellationToken)
    {
        var userId = GetCurrentUserId();
        var now = timeProvider.GetUtcNow();

        var scoringRules = ScoringRules.Create(
            request.ExactPoints,
            request.DifferencePoints,
            request.OutcomePoints);

        if (scoringRules.IsFailure)
        {
            return scoringRules.Error!.ToProblemResult(HttpContext);
        }

        Guid competitionId;
        string competitionName;
        string competitionSeason;
        Competition? customCompetition = null;

        if (request.IsCustom)
        {
            var customName = string.IsNullOrWhiteSpace(request.CustomCompetitionName)
                ? request.Name.Trim()
                : request.CustomCompetitionName.Trim();
            var createdComp = Competition.Create(
                customName,
                now.Year.ToString(System.Globalization.CultureInfo.InvariantCulture),
                CompetitionSource.Manual,
                now,
                isCustom: true);

            if (createdComp.IsFailure)
            {
                return createdComp.Error!.ToProblemResult(HttpContext);
            }

            customCompetition = createdComp.Value;
            competitionId = customCompetition.Id;
            competitionName = customCompetition.Name;
            competitionSeason = customCompetition.Season;
        }
        else
        {
            if (!request.CompetitionId.HasValue || request.CompetitionId.Value == Guid.Empty)
            {
                return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
            }

            var competition = await db.Competitions
                .AsNoTracking()
                .Where(c => c.Id == request.CompetitionId.Value && !c.IsCustom)
                .Select(c => new { c.Id, c.Name, c.Season, c.IsArchived })
                .SingleOrDefaultAsync(cancellationToken);

            if (competition is null)
            {
                return CompetitionErrors.CompetitionNotFound.ToProblemResult(HttpContext);
            }

            if (competition.IsArchived)
            {
                return PoolErrors.CompetitionArchived.ToProblemResult(HttpContext);
            }

            competitionId = competition.Id;
            competitionName = competition.Name;
            competitionSeason = competition.Season;
        }

        for (var attempt = 0; attempt < MaxInviteCodeAttempts; attempt++)
        {
            var inviteCode = InviteCodeGenerator.Generate();
            var created = Pool.Create(
                request.Name,
                competitionId,
                userId,
                inviteCode,
                scoringRules.Value,
                now);

            if (created.IsFailure)
            {
                return created.Error!.ToProblemResult(HttpContext);
            }

            var pool = created.Value;
            var membership = new PoolMember(pool.Id, userId, now);

            if (customCompetition is not null)
            {
                db.Competitions.Add(customCompetition);
            }

            db.Pools.Add(pool);
            db.PoolMembers.Add(membership);

            try
            {
                await db.SaveChangesAsync(cancellationToken);

                var response = new PoolDetailResponse(
                    pool.Id,
                    pool.Name,
                    competitionId,
                    competitionName,
                    competitionSeason,
                    IsAdmin: true,
                    pool.InviteCode,
                    MemberCount: 1,
                    new ScoringRulesResponse(
                        pool.ScoringRules.ExactPoints,
                        pool.ScoringRules.DifferencePoints,
                        pool.ScoringRules.OutcomePoints),
                    pool.CreatedAt,
                    IsCustomCompetition: customCompetition is not null);

                return Created($"/api/pools/{pool.Id}", response);
            }
            catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex, "ix_pools_invite_code"))
            {
                db.ChangeTracker.Clear();
            }
        }

        return PoolErrors.InviteCodeGenerationFailed.ToProblemResult(HttpContext);
    }

    [HttpPost("join")]
    [EnableRateLimiting(RateLimitPolicies.PoolJoin)]
    public async Task<IActionResult> Join(
        JoinPoolRequest request,
        CancellationToken cancellationToken)
    {
        var normalizedCode = new string((request.InviteCode ?? string.Empty).Where(char.IsDigit).ToArray());
        if (!InviteCodeGenerator.IsValid(normalizedCode))
        {
            return PoolErrors.InvalidInviteCode.ToProblemResult(HttpContext);
        }

        var pool = await db.Pools
            .AsNoTracking()
            .Where(p => p.InviteCode == normalizedCode)
            .Select(p => new { p.Id, p.Name, p.FinalizedAt })
            .SingleOrDefaultAsync(cancellationToken);

        if (pool is null)
        {
            return PoolErrors.InvalidInviteCode.ToProblemResult(HttpContext);
        }

        if (pool.FinalizedAt.HasValue)
        {
            return PoolErrors.PoolFinalized.ToProblemResult(HttpContext);
        }

        var userId = GetCurrentUserId();
        var alreadyMember = await db.PoolMembers
            .AsNoTracking()
            .AnyAsync(pm => pm.PoolId == pool.Id && pm.UserId == userId, cancellationToken);

        if (alreadyMember)
        {
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: true));
        }

        db.PoolMembers.Add(new PoolMember(pool.Id, userId, timeProvider.GetUtcNow()));

        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: false));
        }
        catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex))
        {
            return Ok(new JoinPoolResponse(pool.Id, pool.Name, AlreadyMember: true));
        }
    }

    [HttpGet("{poolId:guid}/members")]
    public async Task<ActionResult<IReadOnlyList<PoolMemberResponse>>> ListMembers(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();

        var members = await (
                from pm in db.PoolMembers.AsNoTracking()
                join u in db.Users.AsNoTracking() on pm.UserId equals u.Id
                where pm.PoolId == poolId
                orderby pm.UserId == access.AdminUserId descending, pm.JoinedAt
                select new PoolMemberResponse(
                    u.Id,
                    u.UserName ?? string.Empty,
                    pm.JoinedAt,
                    pm.UserId == access.AdminUserId,
                    pm.UserId == access.CurrentUserId))
            .ToListAsync(cancellationToken);

        return Ok(members);
    }

    [HttpPost("{poolId:guid}/invite-code/regenerate")]
    [RequirePoolAdmin]
    public async Task<IActionResult> RegenerateInviteCode(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        for (var attempt = 0; attempt < MaxInviteCodeAttempts; attempt++)
        {
            var pool = await db.Pools.SingleOrDefaultAsync(p => p.Id == poolId, cancellationToken);
            if (pool is null)
            {
                return PoolErrors.PoolNotFound.ToProblemResult(HttpContext);
            }

            if (pool.IsFinalized)
            {
                return PoolErrors.PoolFinalized.ToProblemResult(HttpContext);
            }

            var newCode = InviteCodeGenerator.Generate();
            if (string.Equals(newCode, pool.InviteCode, StringComparison.Ordinal))
            {
                continue;
            }

            var updated = pool.RegenerateInviteCode(newCode);
            if (updated.IsFailure)
            {
                return updated.Error!.ToProblemResult(HttpContext);
            }

            try
            {
                await db.SaveChangesAsync(cancellationToken);
                return Ok(new InviteCodeResponse(pool.InviteCode));
            }
            catch (DbUpdateException ex) when (PostgresErrorHelper.IsUniqueViolation(ex, "ix_pools_invite_code"))
            {
                db.ChangeTracker.Clear();
            }
        }

        return PoolErrors.InviteCodeGenerationFailed.ToProblemResult(HttpContext);
    }

    [HttpDelete("{poolId:guid}/members/{userId:guid}")]
    [RequirePoolAdmin]
    public async Task<IActionResult> RemoveMember(
        Guid poolId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        if (userId == access.AdminUserId)
        {
            return PoolErrors.AdminCannotLeave.ToProblemResult(HttpContext);
        }

        var member = await db.PoolMembers
            .SingleOrDefaultAsync(pm => pm.PoolId == poolId && pm.UserId == userId, cancellationToken);

        if (member is null)
        {
            return PoolErrors.MemberNotFound.ToProblemResult(HttpContext);
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Predictions
            .Where(p => p.PoolId == poolId && p.UserId == userId)
            .ExecuteDeleteAsync(cancellationToken);

        db.PoolMembers.Remove(member);
        db.PoolMembershipAudits.Add(new PoolMembershipAudit(
            poolId,
            userId,
            PoolMembershipAuditAction.Removed,
            access.CurrentUserId,
            timeProvider.GetUtcNow()));

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{poolId:guid}/leave")]
    public async Task<IActionResult> Leave(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        if (access.IsPoolAdmin)
        {
            return PoolErrors.AdminCannotLeave.ToProblemResult(HttpContext);
        }

        var member = await db.PoolMembers
            .SingleOrDefaultAsync(pm => pm.PoolId == poolId && pm.UserId == access.CurrentUserId, cancellationToken);

        if (member is null)
        {
            return PoolErrors.PoolNotFound.ToProblemResult(HttpContext);
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.Predictions
            .Where(p => p.PoolId == poolId && p.UserId == access.CurrentUserId)
            .ExecuteDeleteAsync(cancellationToken);

        db.PoolMembers.Remove(member);
        db.PoolMembershipAudits.Add(new PoolMembershipAudit(
            poolId,
            access.CurrentUserId,
            PoolMembershipAuditAction.Left,
            access.CurrentUserId,
            timeProvider.GetUtcNow()));

        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);
        return NoContent();
    }

    [HttpPost("{poolId:guid}/finalize")]
    [RequirePoolAdmin]
    public async Task<IActionResult> FinalizePool(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var access = HttpContext.GetPoolAccess();
        var pool = await db.Pools.SingleOrDefaultAsync(p => p.Id == poolId, cancellationToken);
        if (pool is null)
        {
            return PoolErrors.PoolNotFound.ToProblemResult(HttpContext);
        }

        if (pool.IsFinalized)
        {
            return PoolErrors.PoolFinalized.ToProblemResult(HttpContext);
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        var filteredPredictions =
            from p in db.Predictions.AsNoTracking()
            join m in db.Matches.AsNoTracking() on p.MatchId equals m.Id
            where p.PoolId == poolId && m.CompetitionId == access.CompetitionId
            select new { p.UserId, p.Points, p.HitType };

        var rawEntries = await (
                from pm in db.PoolMembers.AsNoTracking()
                join u in db.Users.AsNoTracking() on pm.UserId equals u.Id
                where pm.PoolId == poolId
                select new StandingEntryInput(
                    pm.UserId,
                    u.UserName ?? string.Empty,
                    filteredPredictions
                        .Where(p => p.UserId == pm.UserId && p.Points != null)
                        .Sum(p => (int?)p.Points) ?? 0,
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId && p.HitType == PredictionHitType.Exact),
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId && p.HitType == PredictionHitType.Difference),
                    filteredPredictions
                        .Count(p => p.UserId == pm.UserId)))
            .ToListAsync(cancellationToken);

        var ranked = StandingsCalculator.Rank(rawEntries);
        foreach (var row in ranked)
        {
            db.PoolFinalStandings.Add(new PoolFinalStanding(
                poolId,
                row.UserId,
                row.Position,
                row.Username,
                row.Points,
                row.ExactCount,
                row.DifferenceCount,
                row.PredictedCount));
        }

        pool.Finalize(timeProvider.GetUtcNow());
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        var winners = ranked.Where(r => r.Position == 1).Select(r => r.Username).ToList();
        return Ok(new { pool.FinalizedAt, Winners = winners });
    }

    [HttpPost("{poolId:guid}/reopen")]
    [RequirePoolAdmin]
    public async Task<IActionResult> ReopenPool(
        Guid poolId,
        CancellationToken cancellationToken)
    {
        var pool = await db.Pools.SingleOrDefaultAsync(p => p.Id == poolId, cancellationToken);
        if (pool is null)
        {
            return PoolErrors.PoolNotFound.ToProblemResult(HttpContext);
        }

        if (!pool.IsFinalized)
        {
            return NoContent();
        }

        await using var tx = await db.Database.BeginTransactionAsync(cancellationToken);

        await db.PoolFinalStandings
            .Where(s => s.PoolId == poolId)
            .ExecuteDeleteAsync(cancellationToken);

        pool.Reopen();
        await db.SaveChangesAsync(cancellationToken);
        await tx.CommitAsync(cancellationToken);

        return NoContent();
    }

    private Guid GetCurrentUserId() =>
        Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
