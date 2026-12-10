namespace ProjektAWiMDDD.Models
{
    public class GoalProgressHistory
    {
        public int Id { get; set; }
        public int GoalId { get; set; }
        public Goal Goal { get; set; } = null!;
        public decimal Value { get; set; }
        public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
    }
}