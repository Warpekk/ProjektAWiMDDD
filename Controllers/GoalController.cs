using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ProjektAWiMDDD.Data;
using ProjektAWiMDDD.Dtos;
using ProjektAWiMDDD.Models;
using ProjektAWiMDDD.Models.Enums;

namespace ProjektAWiMDDD.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize]
    public class GoalsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public GoalsController(AppDbContext db)
        {
            _db = db;
        }

        private string? CurrentUserId =>
            User.FindFirstValue(ClaimTypes.NameIdentifier);

        [HttpGet]
        public async Task<ActionResult<List<GoalDto>>> GetAll()
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            var goals = await _db.Goals
                .AsNoTracking()
                .Include(g => g.Exercise)
                .Where(g => g.UserId == userId)
                .OrderBy(g => g.IsAchieved)
                .ThenBy(g => g.Deadline)
                .ToListAsync();

            var result = new List<GoalDto>();

            foreach (var goal in goals)
            {
                var current = await CalculateCurrentValue(goal, userId);
                var achieved = IsGoalAchieved(goal.Type, current, goal.TargetValue);
                var percent = CalculateProgress(goal.Type, current, goal.TargetValue);

                result.Add(new GoalDto(
                    goal.Id,
                    goal.Type,
                    goal.ExerciseId,
                    goal.Exercise?.Name,
                    goal.Description,
                    current,
                    goal.TargetValue,
                    goal.Deadline,
                    achieved,
                    Math.Round(percent, 1)
                ));
            }

            return Ok(result);
        }

        [HttpGet("{id:int}")]
        public async Task<ActionResult<GoalDto>> GetById(int id)
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            var goal = await _db.Goals
                .Include(g => g.Exercise)
                .FirstOrDefaultAsync(g =>
                    g.Id == id && g.UserId == userId);

            if (goal == null)
                return NotFound();

            var current = await CalculateCurrentValue(goal, userId);
            var achieved = IsGoalAchieved(goal.Type, current, goal.TargetValue);
            var percent = CalculateProgress(goal.Type, current, goal.TargetValue);

            return Ok(new GoalDto(
                goal.Id,
                goal.Type,
                goal.ExerciseId,
                goal.Exercise?.Name,
                goal.Description,
                current,
                goal.TargetValue,
                goal.Deadline,
                achieved,
                goal.TargetValue > 0
                    ? Math.Round(Math.Min(100m, current / goal.TargetValue * 100m), 1)
                    : 0
            ));
        }

        [HttpPost]
        public async Task<ActionResult<GoalDto>> Create(GoalRequest request)
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            if (!Enum.IsDefined(typeof(GoalType), request.Type))
                return BadRequest("Nieprawidłowy typ celu.");

            if (request.Type == GoalType.ExerciseWeight)
            {
                if (!request.ExerciseId.HasValue)
                    return BadRequest("Wybierz ćwiczenie dla celu dotyczącego ciężaru.");

                var exerciseExists = await _db.Exercises
                    .AnyAsync(e => e.Id == request.ExerciseId.Value);

                if (!exerciseExists)
                    return BadRequest("Wybrane ćwiczenie nie istnieje.");
            }
            else if (request.ExerciseId.HasValue)
            {
                return BadRequest("Ćwiczenie można przypisać tylko do celu ciężarowego.");
            }

            if (request.Type == GoalType.WorkoutsPerWeek &&
                request.TargetValue > 7)
            {
                return BadRequest("Cel treningów tygodniowo nie może przekraczać 7.");
            }

            var goal = new Goal
            {
                UserId = userId,
                Type = request.Type,
                ExerciseId = request.ExerciseId,
                Description = request.Description.Trim(),
                CurrentValue = request.CurrentValue,
                TargetValue = request.TargetValue,
                Deadline = request.Deadline?.Date,
                IsAchieved = false
            };

            _db.Goals.Add(goal);
            await _db.SaveChangesAsync();

            var initialValue = await CalculateCurrentValue(goal, userId);

            _db.GoalProgressHistory.Add(new GoalProgressHistory
            {
                GoalId = goal.Id,
                Value = initialValue,
                RecordedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = goal.Id },
                new GoalDto(
                    goal.Id,
                    goal.Type,
                    goal.ExerciseId,
                    null,
                    goal.Description,
                    goal.CurrentValue,
                    goal.TargetValue,
                    goal.Deadline,
                    false,
                    0
                ));
        }

        [HttpPut("{id:int}")]
        public async Task<IActionResult> Update(int id, GoalRequest request)
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            var goal = await _db.Goals.FirstOrDefaultAsync(g =>
                g.Id == id && g.UserId == userId);

            if (goal == null)
                return NotFound();

            if (!Enum.IsDefined(typeof(GoalType), request.Type))
                return BadRequest("Nieprawidłowy typ celu.");

            if (request.Type == GoalType.ExerciseWeight)
            {
                if (!request.ExerciseId.HasValue ||
                    !await _db.Exercises.AnyAsync(e => e.Id == request.ExerciseId.Value))
                    return BadRequest("Wybierz istniejące ćwiczenie.");
            }
            else if (request.ExerciseId.HasValue)
            {
                return BadRequest("Ćwiczenie można przypisać tylko do celu ciężarowego.");
            }

            if (request.Type == GoalType.WorkoutsPerWeek &&
                request.TargetValue > 7)
                return BadRequest("Cel treningów tygodniowo nie może przekraczać 7.");

            goal.Type = request.Type;
            goal.ExerciseId = request.ExerciseId;
            goal.Description = request.Description.Trim();
            goal.CurrentValue = request.CurrentValue;
            goal.TargetValue = request.TargetValue;
            goal.Deadline = request.Deadline?.Date;
            goal.IsAchieved = false;

            await _db.SaveChangesAsync();
            _db.GoalProgressHistory.Add(new GoalProgressHistory
            {
                GoalId = goal.Id,
                Value = goal.CurrentValue,
                RecordedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();

            return NoContent();
        }

        [HttpPut("{id:int}/progress")]
        public async Task<IActionResult> UpdateProgress(
            int id,
            GoalProgressRequest request)
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            var goal = await _db.Goals.FirstOrDefaultAsync(g =>
                g.Id == id && g.UserId == userId);

            if (goal == null)
                return NotFound();

            if (goal.Type == GoalType.ExerciseWeight ||
                goal.Type == GoalType.WorkoutsPerWeek)
                return BadRequest("Postęp tego celu jest obliczany automatycznie.");

            goal.CurrentValue = request.CurrentValue;
            goal.IsAchieved = IsGoalAchieved(goal.Type, request.CurrentValue, goal.TargetValue);

            var currentValue = await CalculateCurrentValue(goal, userId);

            _db.GoalProgressHistory.Add(new GoalProgressHistory
            {
                GoalId = goal.Id,
                Value = currentValue,
                RecordedAt = DateTime.UtcNow
            });

            await _db.SaveChangesAsync();
            return NoContent();
        }

        [HttpDelete("{id:int}")]
        public async Task<IActionResult> Delete(int id)
        {
            var userId = CurrentUserId;
            if (userId == null)
                return Unauthorized();

            var goal = await _db.Goals.FirstOrDefaultAsync(g =>
                g.Id == id && g.UserId == userId);

            if (goal == null)
                return NotFound();

            _db.Goals.Remove(goal);
            await _db.SaveChangesAsync();

            return NoContent();
        }

        private async Task<decimal> CalculateCurrentValue(
            Goal goal,
            string userId)
        {
            switch (goal.Type)
            {
                case GoalType.ExerciseWeight:
                    if (!goal.ExerciseId.HasValue)
                        return 0;

                    return await _db.WorkoutSets
                        .Where(s =>
                            s.ExerciseId == goal.ExerciseId.Value &&
                            s.WorkoutSession.UserId == userId &&
                            s.WorkoutSession.DurationMinutes != null)
                        .Select(s => (decimal?)s.Weight)
                        .MaxAsync() ?? 0m;

                case GoalType.WorkoutsPerWeek:
                    var today = DateTime.UtcNow.Date;
                    var monday = today.AddDays(
                        -(((int)today.DayOfWeek + 6) % 7));
                    var nextMonday = monday.AddDays(7);

                    return await _db.WorkoutSessions
                        .CountAsync(s =>
                            s.UserId == userId &&
                            s.DurationMinutes != null &&
                            s.Date >= monday &&
                            s.Date < nextMonday);

                case GoalType.BodyWeight:
                case GoalType.Custom:
                default:
                    return goal.CurrentValue;
            }
        }
        private static bool IsGoalAchieved(GoalType type, decimal current, decimal target)
        {
            return type == GoalType.BodyWeight ? current <= target : current >= target;
        }

        private static decimal CalculateProgress(GoalType type, decimal current, decimal target)
        {
            if (current <= 0 || target <= 0)
                return 0;

            var progress = type == GoalType.BodyWeight ? target / current * 100m : current / target * 100m;

            return Math.Round(Math.Min(100m, progress), 1);
        }
    }
}