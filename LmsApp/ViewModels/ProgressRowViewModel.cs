using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class ProgressRowViewModel : ViewModelBase
{
    private readonly Course _course;
    private readonly Enrollment _enr;
    private readonly AppRepository _repo;
    private readonly Student _student;

    public ProgressRowViewModel(Course c, Student s, Enrollment e, AppRepository r)
    { _course = c; _student = s; _enr = e; _repo = r; }

    public string StudentName => _student.FullName;

    public double CompletedPercent
    {
        get
        {
            var total = _course.Modules.Sum(m => m.Lessons.Count);
            if (total == 0) return 0;
            var done = _course.Modules.SelectMany(m => m.Lessons)
                                       .Count(l => _enr.CompletedLessonIds.Contains(l.Id));
            return 100.0 * done / total;
        }
    }

    public double AverageScore
    {
        get
        {
            var ids = _course.Assignments.Select(a => a.Id).ToHashSet();
            var scores = _repo.Submissions
                .Where(x => ids.Contains(x.AssignmentId) && x.StudentId == _student.Id)
                .Select(x => (double)x.Score).ToList();
            return scores.Count == 0 ? 0 : scores.Average();
        }
    }

    public string ProgressText => $"{CompletedPercent:0.#}% ({_enr.CompletedLessonIds.Count} уроков)";
    public string AverageText  => $"{AverageScore:0.#} из {_course.Assignments.Sum(a => a.MaxScore)}";
}