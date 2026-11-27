using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class CoursesViewModel : ViewModelBase, IDataErrorInfo
{
    private readonly AppRepository _repo;
    private Course? _selectedCourse;
    private object? _selectedNode;
    private string _newCourseTitle = "", _newCourseTeacher = "";
    private bool _isBusy;
    private CancellationTokenSource? _publishCts;

    public ObservableCollection<Course> Courses => _repo.Courses;
    public ObservableCollection<Student> Students => _repo.Students;

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            if (!SetProperty(ref _selectedCourse, value)) return;
            OnPropertyChanged(nameof(EnrolledStudents));
            AddModuleCommand.RaiseCanExecuteChanged();
            PublishCommand.RaiseCanExecuteChanged();
        }
    }

    public object? SelectedNode { get => _selectedNode; set => SetProperty(ref _selectedNode, value); }

    public IEnumerable<Student> EnrolledStudents =>
        _selectedCourse is null
            ? Enumerable.Empty<Student>()
            : _repo.Enrollments
                .Where(e => e.CourseId == _selectedCourse.Id)
                .Select(e => _repo.Students.FirstOrDefault(s => s.Id == e.StudentId))
                .OfType<Student>();

    public string NewCourseTitle   { get => _newCourseTitle;   set { SetProperty(ref _newCourseTitle, value);   OnPropertyChanged(nameof(Error)); AddCourseCommand.RaiseCanExecuteChanged(); } }
    public string NewCourseTeacher { get => _newCourseTeacher; set { SetProperty(ref _newCourseTeacher, value); OnPropertyChanged(nameof(Error)); AddCourseCommand.RaiseCanExecuteChanged(); } }

    public bool IsBusy { get => _isBusy; private set { SetProperty(ref _isBusy, value); PublishCommand.RaiseCanExecuteChanged(); CancelPublishCommand.RaiseCanExecuteChanged(); } }

    public RelayCommand AddCourseCommand  { get; }
    public RelayCommand AddModuleCommand  { get; }
    public RelayCommand AddLessonCommand  { get; }
    public RelayCommand EnrollStudentCommand { get; }
    public AsyncRelayCommand PublishCommand { get; }
    public RelayCommand CancelPublishCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }

    public CoursesViewModel(AppRepository repo)
    {
        _repo = repo;
        AddCourseCommand     = new RelayCommand(AddCourse,
            () => !string.IsNullOrWhiteSpace(NewCourseTitle) && !string.IsNullOrWhiteSpace(NewCourseTeacher));
        AddModuleCommand     = new RelayCommand(AddModule, () => SelectedCourse != null);
        AddLessonCommand     = new RelayCommand(AddLesson, () => SelectedNode is CourseModule);
        EnrollStudentCommand = new RelayCommand(EnrollStudent, () => SelectedCourse != null);
        PublishCommand       = new AsyncRelayCommand(PublishAsync,
            () => SelectedCourse != null && !IsBusy && SelectedCourse.Status == CourseStatus.Draft);
        CancelPublishCommand = new RelayCommand(() => _publishCts?.Cancel(), () => IsBusy);
        SaveCommand          = new AsyncRelayCommand(SaveAsync);
    }

    private void AddCourse()
    {
        var course = new Course { Title = NewCourseTitle.Trim(), Teacher = NewCourseTeacher.Trim() };
        _repo.Courses.Add(course);
        SelectedCourse = course;
        NewCourseTitle = ""; NewCourseTeacher = "";
    }

    private void AddModule()
    {
        if (SelectedCourse is null) return;
        var m = new CourseModule {
            Title = $"Модуль {SelectedCourse.Modules.Count + 1}",
            OrderNumber = SelectedCourse.Modules.Count + 1
        };
        SelectedCourse.Modules.Add(m);
        SelectedNode = m;
    }

    private void AddLesson()
    {
        if (SelectedNode is not CourseModule m) return;
        var l = new Lesson {
            Title = $"Урок {m.Lessons.Count + 1}",
            OrderNumber = m.Lessons.Count + 1,
            DurationMinutes = 20
        };
        m.Lessons.Add(l);
        SelectedNode = l;
    }

    private void EnrollStudent()
    {
        if (SelectedCourse is null) return;
        var candidate = _repo.Students.FirstOrDefault(s =>
            !_repo.Enrollments.Any(e => e.CourseId == SelectedCourse.Id && e.StudentId == s.Id));
        if (candidate is null) return;
        _repo.Enrollments.Add(new Enrollment { CourseId = SelectedCourse.Id, StudentId = candidate.Id });
        OnPropertyChanged(nameof(EnrolledStudents));
    }

    private async Task PublishAsync()
    {
        if (SelectedCourse is null) return;
        _publishCts = new CancellationTokenSource();
        try
        {
            IsBusy = true;
            await Task.Delay(1500, _publishCts.Token);
            SelectedCourse.Status = CourseStatus.Published;
            await _repo.SaveAllAsync(_publishCts.Token);
        }
        catch (OperationCanceledException) { }
        catch (Exception ex) { MessageBox.Show("Не удалось опубликовать: " + ex.Message); }
        finally { IsBusy = false; _publishCts = null; }
    }

    private async Task SaveAsync()
    {
        try { await _repo.SaveAllAsync(); }
        catch (Exception ex) { MessageBox.Show("Ошибка сохранения: " + ex.Message); }
    }

    public string Error => "";
    public string this[string column] => column switch
    {
        nameof(NewCourseTitle)   => string.IsNullOrWhiteSpace(NewCourseTitle)   ? "Введите название" : "",
        nameof(NewCourseTeacher) => string.IsNullOrWhiteSpace(NewCourseTeacher) ? "Введите преподавателя" : "",
        _ => ""
    };
}