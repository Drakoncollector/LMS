using System.Collections.ObjectModel;

namespace LmsApp.Models;
public class Enrollment
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public Guid CourseId { get; set; }
    public Guid StudentId { get; set; }
    public DateTime EnrolledAt { get; set; } = DateTime.UtcNow;
    public ObservableCollection<Guid> CompletedLessonIds { get; set; } = new();
}