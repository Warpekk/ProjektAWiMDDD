using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using ProjektAWiMDDD.Models.Enums;

namespace ProjektAWiMDDD.Dtos
{
    public record GoalDto(
        int Id,
        GoalType Type,
        int? ExerciseId,
        string? ExerciseName,
        string Description,
        decimal CurrentValue,
        decimal TargetValue,
        DateTime? Deadline,
        bool IsAchieved,
        decimal ProgressPercent
    );

    public class GoalRequest
    {
        [JsonConverter(typeof(JsonStringEnumConverter))]
        public GoalType Type { get; set; }
        public int? ExerciseId { get; set; }
        [Required, MaxLength(200)]
        public string Description { get; set; } = "";
        [Range(0, 999999)]
        public decimal CurrentValue { get; set; }
        [Range(0.01, 999999)]
        public decimal TargetValue { get; set; }
        public DateTime? Deadline { get; set; }
    }

    public class GoalProgressRequest
    {
        [Range(0, 999999)]
        public decimal CurrentValue { get; set; }
    }
}