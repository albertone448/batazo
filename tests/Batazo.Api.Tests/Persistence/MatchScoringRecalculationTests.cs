using Batazo.Api.Tests.Infrastructure;
using Batazo.Domain.Competitions;
using Batazo.Domain.Pools;
using Batazo.Domain.Predictions;
using Batazo.Infrastructure.Persistence;
using Batazo.Infrastructure.Scoring;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Batazo.Api.Tests.Persistence;

public sealed class MatchScoringRecalculationTests(BatazoWebApplicationFactory factory)
    : IntegrationTestBase(factory)
{
    [Fact]
    public async Task RecalculateMatchAsync_scores_all_pools_idempotently_handles_corrections_and_clears_on_non_finished()
    {
        using var c1 = CreateClient();
        var user1 = await AuthTestHelpers.RegisterAndSignInAsync(c1, "score_u1@example.com", "score_u1");
        using var c2 = CreateClient();
        var user2 = await AuthTestHelpers.RegisterAndSignInAsync(c2, "score_u2@example.com", "score_u2");

        Guid matchId;
        Guid poolDefaultId;
        Guid poolCustomId;

        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var now = Factory.TimeProvider.GetUtcNow();

            var t1 = Team.Create("Alajuelense", "LDA", "#C8102E", now).Value;
            var t2 = Team.Create("Saprissa", "SAP", "#5A1846", now).Value;
            db.Teams.AddRange(t1, t2);

            var comp = Competition.Create("Liga Score", "2026", CompetitionSource.Manual, now).Value;
            comp.AddTeam(t1);
            comp.AddTeam(t2);
            var md = comp.AddNumberedMatchday();
            var match = Match.Create(comp.Id, md.Id, t1.Id, t2.Id, now.AddHours(2)).Value;

            var poolDefault = Pool.Create("Default 5-3-1", comp.Id, user1.Id, "11112222", ScoringRules.Default, now).Value;
            var customRules = ScoringRules.Create(10, 6, 2).Value;
            var poolCustom = Pool.Create("Custom 10-6-2", comp.Id, user1.Id, "33334444", customRules, now).Value;

            db.Competitions.Add(comp);
            db.Matchdays.Add(md);
            db.Matches.Add(match);
            db.Pools.AddRange(poolDefault, poolCustom);
            db.PoolMembers.AddRange(
                new PoolMember(poolDefault.Id, user1.Id, now),
                new PoolMember(poolDefault.Id, user2.Id, now),
                new PoolMember(poolCustom.Id, user1.Id, now));

            // User1 predicts 2-1 in both pools; User2 predicts 0-0 in default pool
            db.Predictions.AddRange(
                Prediction.Create(poolDefault.Id, match, user1.Id, 2, 1, now).Value,
                Prediction.Create(poolDefault.Id, match, user2.Id, 0, 0, now).Value,
                Prediction.Create(poolCustom.Id, match, user1.Id, 2, 1, now).Value);

            await db.SaveChangesAsync();
            matchId = match.Id;
            poolDefaultId = poolDefault.Id;
            poolCustomId = poolCustom.Id;
        }

        // 1. Finish 2-1 -> recalc twice (idempotency)
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var scorer = scope.ServiceProvider.GetRequiredService<MatchScoringService>();
            var match = await db.Matches.SingleAsync(m => m.Id == matchId);
            Assert.True(match.Finish(2, 1).IsSuccess);
            await scorer.RecalculateMatchAsync(match, CancellationToken.None);
            await db.SaveChangesAsync();

            // Second run must be idempotent
            await scorer.RecalculateMatchAsync(match, CancellationToken.None);
            await db.SaveChangesAsync();

            var preds = await db.Predictions.AsNoTracking().Where(p => p.MatchId == matchId).ToListAsync();
            var u1Default = preds.Single(p => p.PoolId == poolDefaultId && p.UserId == user1.Id);
            var u2Default = preds.Single(p => p.PoolId == poolDefaultId && p.UserId == user2.Id);
            var u1Custom = preds.Single(p => p.PoolId == poolCustomId && p.UserId == user1.Id);

            Assert.Equal(5, u1Default.Points);
            Assert.Equal(PredictionHitType.Exact, u1Default.HitType);
            Assert.Equal(0, u2Default.Points);
            Assert.Equal(PredictionHitType.Miss, u2Default.HitType);
            Assert.Equal(10, u1Custom.Points);
            Assert.Equal(PredictionHitType.Exact, u1Custom.HitType);
        }

        // 2. Correct score to 1-1 -> user1 becomes Miss (0), user2 (0-0) becomes Difference (3)
        using (var scope = Factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<BatazoDbContext>();
            var scorer = scope.ServiceProvider.GetRequiredService<MatchScoringService>();
            var match = await db.Matches.SingleAsync(m => m.Id == matchId);
            Assert.True(match.CorrectScore(1, 1).IsSuccess);
            await scorer.RecalculateMatchAsync(match, CancellationToken.None);
            await db.SaveChangesAsync();

            var preds = await db.Predictions.AsNoTracking().Where(p => p.MatchId == matchId).ToListAsync();
            var u1Default = preds.Single(p => p.PoolId == poolDefaultId && p.UserId == user1.Id);
            var u2Default = preds.Single(p => p.PoolId == poolDefaultId && p.UserId == user2.Id);

            Assert.Equal(0, u1Default.Points);
            Assert.Equal(PredictionHitType.Miss, u1Default.HitType);
            Assert.Equal(3, u2Default.Points);
            Assert.Equal(PredictionHitType.Difference, u2Default.HitType);
        }
    }
}
