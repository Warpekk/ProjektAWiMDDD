namespace ProjektAWiMDDD.Dtos
{
    public record StatisticsDto(
        int TotalWorkouts,
        int TotalDurationMinutes,
        int TotalSets,
        decimal TotalVolume,
        decimal AverageVolumePerWorkout,
        decimal AverageDurationMinutes,
        int CurrentMonthWorkouts,
        int PreviousMonthWorkouts,
        List<MonthlyStatisticsDto> MonthlyStatistics,
        List<MuscleGroupStatisticsDto> MuscleGroupStatistics,
        List<TopExerciseStatisticsDto> TopExercises,
        List<ExerciseRecordDto> ExerciseRecords,
        GoalStatisticsDto GoalStatistics
    );

    public record MonthlyStatisticsDto(
        string Month,
        int Workouts,
        decimal Volume
    );

    public record MuscleGroupStatisticsDto(
        string MuscleGroup,
        int Sets,
        decimal Volume
    );

    public record TopExerciseStatisticsDto(
        string ExerciseName,
        int Sets,
        decimal Volume
    );

    public record ExerciseRecordDto(
        string ExerciseName,
        decimal MaxWeight
    );

    public record GoalStatisticsDto(
        int TotalGoals,
        int AchievedGoals,
        int ActiveGoals,
        int OverdueGoals,
        decimal AverageProgress,
        decimal CompletionRate,
        List<GoalCategoryStatisticsDto> Categories,
        List<GoalProgressStatisticsDto> Goals
    );

    public record GoalCategoryStatisticsDto(
        string Category,
        int Total,
        int Achieved
    );

    public record GoalProgressStatisticsDto(
        int GoalId,
        string Description,
        string Type,
        string? ExerciseName,
        decimal CurrentValue,
        decimal TargetValue,
        decimal ProgressPercent,
        DateTime? Deadline,
        bool IsAchieved,
        bool IsOverdue,
        List<GoalHistoryPointDto> History
    );

    public record GoalHistoryPointDto(
        decimal Value,
        DateTime RecordedAt
    );
}