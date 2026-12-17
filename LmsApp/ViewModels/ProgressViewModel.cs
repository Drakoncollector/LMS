using System.Collections.ObjectModel;
using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class ProgressViewModel : ViewModelBase
{
    private readonly AppRepository _repo;
    private Course? _selectedCourse;

    public ObservableCollection<Course> Courses => _repo.Courses;
    public ObservableCollection<ProgressRowViewModel> Rows { get; } = new();

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set { if (SetProperty(ref _selectedCourse, value)) Rebuild(); }
    }

    public ProgressViewModel(AppRepository repo)
    {
        _repo = repo;
        _repo.Enrollments.CollectionChanged += (_, _) => Rebuild();
        _repo.Submissions.CollectionChanged += (_, _) => Rebuild();
        _repo.DataChanged += Rebuild;
        SelectedCourse ??= _repo.Courses.FirstOrDefault();
    }

    // Добавлен публичный метод для принудительного обновления
    public void Refresh() => Rebuild();

    private void Rebuild()
    {
        Rows.Clear();
        if (SelectedCourse is null) return;
        foreach (var e in _repo.Enrollments.Where(x => x.CourseId == SelectedCourse.Id))
        {
            var s = _repo.Students.FirstOrDefault(x => x.Id == e.StudentId);
            if (s != null) Rows.Add(new ProgressRowViewModel(SelectedCourse, s, e, _repo));
        }
    }
}