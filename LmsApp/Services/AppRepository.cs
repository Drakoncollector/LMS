using System.Collections.ObjectModel;
using LmsApp.Models;

namespace LmsApp.Services;

public class AppRepository
{
    public event Action? DataChanged;
    public void NotifyDataChanged() => DataChanged?.Invoke();
    private readonly DataService _data;
    public ObservableCollection<Course> Courses { get; } = new();
    public ObservableCollection<Student> Students { get; } = new();
    public ObservableCollection<Enrollment> Enrollments { get; } = new();
    public ObservableCollection<Submission> Submissions { get; } = new();

    public AppRepository(DataService data) => _data = data;

    public async Task LoadAsync(CancellationToken ct = default)
    {
        var c  = await _data.LoadAsync<List<Course>>("courses.json", ct);
        var s  = await _data.LoadAsync<List<Student>>("students.json", ct);
        var e  = await _data.LoadAsync<List<Enrollment>>("enrollments.json", ct);
        var sb = await _data.LoadAsync<List<Submission>>("submissions.json", ct);

        bool seeded = false;
        if (c.Count == 0)
        {
            SeedDemo(c, s, e, sb);
            seeded = true;
        }

        Replace(Courses, c);
        Replace(Students, s);
        Replace(Enrollments, e);
        Replace(Submissions, sb);
        if (seeded)
            await SaveAllAsync(ct);
    }

    public async Task SaveAllAsync(CancellationToken ct = default)
    {
        await _data.SaveAsync("courses.json", Courses.ToList(), ct);
        await _data.SaveAsync("students.json", Students.ToList(), ct);
        await _data.SaveAsync("enrollments.json", Enrollments.ToList(), ct);
        await _data.SaveAsync("submissions.json", Submissions.ToList(), ct);
    }

    private static void Replace<T>(ObservableCollection<T> target, IEnumerable<T> source)
    {
        target.Clear();
        foreach (var x in source) target.Add(x);
    }

    private static void SeedDemo(
        List<Course> c, List<Student> s, List<Enrollment> e, List<Submission> sb)
    {
        var student = new Student { FullName = "Иван Иванов", Email = "ivan@example.com" };
        s.Add(student);

        var course = new Course { Title = "Основы C#", Teacher = "Петров П.П.",
                                  Status = CourseStatus.Published };
        var m1 = new CourseModule { Title = "Введение", OrderNumber = 1 };
        m1.Lessons.Add(new Lesson { Title = "Обзор .NET", OrderNumber = 1, DurationMinutes = 30, MaterialType = MaterialType.Text });
        m1.Lessons.Add(new Lesson { Title = "Установка SDK", OrderNumber = 2, DurationMinutes = 15, MaterialType = MaterialType.Video });
        course.Modules.Add(m1);
        course.Assignments.Add(new Assignment {
            CourseId = course.Id, Title = "Лабораторная 1",
            DueDate = DateTime.Today.AddDays(7), MaxScore = 100 });
        c.Add(course);

        e.Add(new Enrollment { CourseId = course.Id, StudentId = student.Id });
    }
}