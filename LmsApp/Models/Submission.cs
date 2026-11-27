namespace LmsApp.Models;
public class Submission
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid AssignmentId { get; set; }
    public Guid StudentId { get; set; }
    public int Score { get; set; }
    public string Comment { get; set; } = "";
    public DateTime SubmittedAt { get; set; } = DateTime.UtcNow;
}