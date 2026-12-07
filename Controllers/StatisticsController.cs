using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjektAWiMDDD.Data;
using ProjektAWiMDDD.Dtos;
using ProjektAWiMDDD.Models.Enums;
using System.Security.Claims;

namespace ProjektAWiMDDD.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/[controller]")]
    public class StatisticsController(AppDbContext db) : ControllerBase
    {
        [HttpGet]
        public async Task<ActionResult<StatisticsDto>> GetStatistics()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
                return Unauthorized();

            var sessions = await db.WorkoutSessions
                .AsNoTracking()
                .Where(s => s.UserId == userId &&
                            s.DurationMinutes != null)
                .Select(s => new
                {
                    s.Id,
                    s.Date,
                    Duration = s.DurationMinutes!.Value
                })
                .ToListAsync();

            var sessionIds = sessions.Select(s => s.Id).ToList();

            var sets = await db.WorkoutSets
                .AsNoTracking()
                .Where(s => sessionIds.Contains(s.WorkoutSessionId))
                .Select(s => new
                {
                    s.WorkoutSessionId,
                    s.ExerciseId,
                    ExerciseName = s.Exercise.Name,
                    MuscleGroup = s.Exercise.MuscleGroup.ToString(),
                    s.Reps,
                    s.Weight,
                    Volume = s.Weight * s.Reps
                })
                .ToListAsync();

            var totalWorkouts = sessions.Count;
            var totalDuration = sessions.Sum(s => s.Duration);
            var totalSets = sets.Count;
            var totalVolume = sets.Sum(s => s.Volume);

            var now = DateTime.UtcNow;
            var currentMonth = new DateTime(now.Year, now.Month, 1);
            var previousMonth = currentMonth.AddMonths(-1);

            var currentMonthWorkouts = sessions.Count(s =>
                s.Date >= currentMonth &&
                s.Date < currentMonth.AddMonths(1));

            var previousMonthWorkouts = sessions.Count(s =>
                s.Date >= previousMonth &&
                s.Date < currentMonth);

            var monthlyStatistics = sessions
                .GroupBy(s => new
                {
                    s.Date.Year,
                    s.Date.Month
                })
                .OrderBy(g => g.Key.Year)
                .ThenBy(g => g.Key.Month)
                .Select(g =>
                {
                    var monthSessionIds = g.Select(s => s.Id).ToHashSet();

                    var monthVolume = sets
                        .Where(s => monthSessionIds.Contains(s.WorkoutSessionId))
                        .Sum(s => s.Volume);

                    return new MonthlyStatisticsDto(
                        $"{g.Key.Month:D2}/{g.Key.Year}",
                        g.Count(),
                        monthVolume
                    );
                })
                .ToList();

            var muscleGroupStatistics = sets
                .GroupBy(s => s.MuscleGroup)
                .Select(g => new MuscleGroupStatisticsDto(
                    g.Key,
                    g.Count(),
                    g.Sum(s => s.Volume)
                ))
                .OrderByDescending(g => g.Volume)
                .ToList();

            var topExercises = sets
                .GroupBy(s => s.ExerciseName)
                .Select(g => new TopExerciseStatisticsDto(
                    g.Key,
                    g.Count(),
                    g.Sum(s => s.Volume)
                ))
                .OrderByDescending(g => g.Sets)
                .Take(5)
                .ToList();

            var exerciseRecords = sets
                .GroupBy(s => s.ExerciseName)
                .Select(g => new ExerciseRecordDto(
                    g.Key,
                    g.Max(s => s.Weight)
                ))
                .OrderByDescending(g => g.MaxWeight)
                .Take(10)
                .ToList();

            var goals = await db.Goals
                            .AsNoTracking()
                            .Include(g => g.Exercise)
                            .Where(g => g.UserId == userId)
                            .OrderBy(g => g.Deadline)
                            .ToListAsync();

            var today = DateTime.UtcNow.Date;
            var monday = today.AddDays(
                -(((int)today.DayOfWeek + 6) % 7));
            var nextMonday = monday.AddDays(7);

            var goalResults = new List<GoalProgressStatisticsDto>();

            foreach (var goal in goals)
            {
                decimal currentValue;

                switch (goal.Type)
                {
                    case GoalType.ExerciseWeight:
                        currentValue = goal.ExerciseId.HasValue
                            ? await db.WorkoutSets
                                .Where(s =>
                                    s.ExerciseId == goal.ExerciseId.Value &&
                                    s.WorkoutSession.UserId == userId &&
                                    s.WorkoutSession.DurationMinutes != null)
                                .Select(s => (decimal?)s.Weight)
                                .MaxAsync() ?? 0m
                            : 0m;
                        break;

                    case GoalType.WorkoutsPerWeek:
                        currentValue = await db.WorkoutSessions
                            .CountAsync(s =>
                                s.UserId == userId &&
                                s.DurationMinutes != null &&
                                s.Date >= monday &&
                                s.Date < nextMonday);
                        break;

                    case GoalType.BodyWeight:
                    case GoalType.Custom:
                    default:
                        currentValue = goal.CurrentValue;
                        break;
                }

                var isAchieved = goal.Type == GoalType.BodyWeight
                    ? currentValue <= goal.TargetValue
                    : currentValue >= goal.TargetValue;

                decimal progress = 0;

                if (currentValue > 0 && goal.TargetValue > 0)
                {
                    progress = goal.Type == GoalType.BodyWeight
                        ? goal.TargetValue / currentValue * 100m
                        : currentValue / goal.TargetValue * 100m;
                }

                progress = Math.Round(Math.Clamp(progress, 0m, 100m), 1);

                var isOverdue =
                    !isAchieved &&
                    goal.Deadline.HasValue &&
                    goal.Deadline.Value.Date < today;

                var history = await db.GoalProgressHistory
                    .AsNoTracking()
                    .Where(h => h.GoalId == goal.Id)
                    .OrderBy(h => h.RecordedAt)
                    .Select(h => new GoalHistoryPointDto(
                        h.Value,
                        h.RecordedAt
                    ))
                    .ToListAsync();

                goalResults.Add(new GoalProgressStatisticsDto(
                    goal.Id,
                    goal.Description,
                    goal.Type.ToString(),
                    goal.Exercise?.Name,
                    currentValue,
                    goal.TargetValue,
                    progress,
                    goal.Deadline,
                    isAchieved,
                    isOverdue,
                    history
                ));
            }

            var totalGoals = goalResults.Count;
            var achievedGoals = goalResults.Count(g => g.IsAchieved);
            var activeGoals = totalGoals - achievedGoals;
            var overdueGoals = goalResults.Count(g => g.IsOverdue);

            var averageProgress = totalGoals > 0
                ? Math.Round(goalResults.Average(g => g.ProgressPercent), 1)
                : 0m;

            var completionRate = totalGoals > 0
                ? Math.Round((decimal)achievedGoals / totalGoals * 100m, 1)
                : 0m;

            var categories = goalResults
                .GroupBy(g => g.Type)
                .Select(g => new GoalCategoryStatisticsDto(
                    g.Key,
                    g.Count(),
                    g.Count(x => x.IsAchieved)
                ))
                .OrderByDescending(g => g.Total)
                .ToList();

            var goalStatistics = new GoalStatisticsDto(
                totalGoals,
                achievedGoals,
                activeGoals,
                overdueGoals,
                averageProgress,
                completionRate,
                categories,
                goalResults
            );

            var result = new StatisticsDto(
                totalWorkouts,
                totalDuration,
                totalSets,
                totalVolume,
                totalWorkouts > 0 ? totalVolume / totalWorkouts : 0,
                totalWorkouts > 0 ? (decimal)totalDuration / totalWorkouts : 0,
                currentMonthWorkouts,
                previousMonthWorkouts,
                monthlyStatistics,
                muscleGroupStatistics,
                topExercises,
                exerciseRecords,
                goalStatistics
            );


            return Ok(result);
        }
    }
}
