namespace LmsApp.Models;
public class Assignment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CourseId { get; set; }
    public string Title { get; set; } = "";
    public DateTime DueDate { get; set; } = DateTime.Today.AddDays(7);
    public int MaxScore { get; set; } = 100;
}