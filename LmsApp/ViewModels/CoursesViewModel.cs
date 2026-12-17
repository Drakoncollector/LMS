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
    
    private Student? _selectedEnrolledStudent;
    private Student? _selectedStudentToEnroll;

    public ObservableCollection<Course> Courses => _repo.Courses;
    public ObservableCollection<Student> Students => _repo.Students;
    public ObservableCollection<Student> EnrolledStudents { get; } = new();

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            if (!SetProperty(ref _selectedCourse, value)) return;
            AddModuleCommand.RaiseCanExecuteChanged();
            PublishCommand.RaiseCanExecuteChanged();
            EnrollStudentCommand.RaiseCanExecuteChanged();
            ToggleLessonCommand.RaiseCanExecuteChanged();
            DeleteCourseCommand.RaiseCanExecuteChanged(); // Обновляем кнопку удаления
            RebuildEnrolledStudents();
        }
    }

    public Student? SelectedEnrolledStudent
    {
        get => _selectedEnrolledStudent;
        set
        {
            if (SetProperty(ref _selectedEnrolledStudent, value))
                ToggleLessonCommand.RaiseCanExecuteChanged();
        }
    }

    public Student? SelectedStudentToEnroll
    {
        get => _selectedStudentToEnroll;
        set
        {
            if (SetProperty(ref _selectedStudentToEnroll, value))
                EnrollStudentCommand.RaiseCanExecuteChanged();
        }
    }

    public object? SelectedNode 
    { 
        get => _selectedNode; 
        set 
        { 
            if (SetProperty(ref _selectedNode, value)) 
                ToggleLessonCommand.RaiseCanExecuteChanged(); 
        } 
    }

    public string NewCourseTitle   { get => _newCourseTitle;   set { SetProperty(ref _newCourseTitle, value);   OnPropertyChanged(nameof(Error)); AddCourseCommand.RaiseCanExecuteChanged(); } }
    public string NewCourseTeacher { get => _newCourseTeacher; set { SetProperty(ref _newCourseTeacher, value); OnPropertyChanged(nameof(Error)); AddCourseCommand.RaiseCanExecuteChanged(); } }

    public bool IsBusy { get => _isBusy; private set { SetProperty(ref _isBusy, value); PublishCommand.RaiseCanExecuteChanged(); CancelPublishCommand.RaiseCanExecuteChanged(); } }

    public RelayCommand AddCourseCommand  { get; }
    public RelayCommand DeleteCourseCommand { get; } // Новая команда
    public RelayCommand AddModuleCommand  { get; }
    public RelayCommand AddLessonCommand  { get; }
    public RelayCommand EnrollStudentCommand { get; }
    public AsyncRelayCommand PublishCommand { get; }
    public RelayCommand CancelPublishCommand { get; }
    public AsyncRelayCommand SaveCommand { get; }
    public RelayCommand ToggleLessonCommand { get; }

    public CoursesViewModel(AppRepository repo)
    {
        _repo = repo;
        AddCourseCommand     = new RelayCommand(AddCourse,
            () => !string.IsNullOrWhiteSpace(NewCourseTitle) && !string.IsNullOrWhiteSpace(NewCourseTeacher));
        DeleteCourseCommand  = new RelayCommand(DeleteCourse, () => SelectedCourse != null);
        AddModuleCommand     = new RelayCommand(AddModule, () => SelectedCourse != null);
        AddLessonCommand     = new RelayCommand(AddLesson, () => SelectedNode is CourseModule);
        EnrollStudentCommand = new RelayCommand(EnrollStudent, () => SelectedCourse != null && SelectedStudentToEnroll != null);
        PublishCommand       = new AsyncRelayCommand(PublishAsync,
            () => SelectedCourse != null && !IsBusy && SelectedCourse.Status == CourseStatus.Draft);
        CancelPublishCommand = new RelayCommand(() => _publishCts?.Cancel(), () => IsBusy);
        SaveCommand          = new AsyncRelayCommand(SaveAsync);
        ToggleLessonCommand  = new RelayCommand(ToggleLesson, () => SelectedNode is Lesson && SelectedEnrolledStudent != null && SelectedCourse != null);

        _repo.Enrollments.CollectionChanged += (_, _) => RebuildEnrolledStudents();
    }

    private void RebuildEnrolledStudents()
    {
        EnrolledStudents.Clear();
        if (SelectedCourse == null) return;
        foreach (var enr in _repo.Enrollments.Where(e => e.CourseId == SelectedCourse.Id))
        {
            var s = _repo.Students.FirstOrDefault(x => x.Id == enr.StudentId);
            if (s != null) EnrolledStudents.Add(s);
        }
    }

    private void AddCourse()
    {
        var course = new Course { Title = NewCourseTitle.Trim(), Teacher = NewCourseTeacher.Trim() };
        _repo.Courses.Add(course);
        SelectedCourse = course;
        NewCourseTitle = ""; NewCourseTeacher = "";
        _ = SaveAsync();
    }

    private void DeleteCourse()
    {
        if (SelectedCourse is null) return;

        var result = MessageBox.Show($"Вы уверены, что хотите удалить курс '{SelectedCourse.Title}' и все связанные с ним данные?", 
                                     "Подтверждение удаления", MessageBoxButton.YesNo, MessageBoxImage.Warning);
        
        if (result != MessageBoxResult.Yes) return;

        var courseToDelete = SelectedCourse;

        // 1. Удаляем сдачи заданий этого курса
        var assignmentIds = courseToDelete.Assignments.Select(a => a.Id).ToHashSet();
        var submissionsToRemove = _repo.Submissions.Where(s => assignmentIds.Contains(s.AssignmentId)).ToList();
        foreach (var sub in submissionsToRemove)
            _repo.Submissions.Remove(sub);

        // 2. Удаляем записи на курс (enrollments)
        var enrollmentsToRemove = _repo.Enrollments.Where(e => e.CourseId == courseToDelete.Id).ToList();
        foreach (var enr in enrollmentsToRemove)
            _repo.Enrollments.Remove(enr);

        // 3. Удаляем сам курс
        _repo.Courses.Remove(courseToDelete);

        SelectedCourse = null;
        _ = SaveAsync();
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
        _ = SaveAsync();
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
        _ = SaveAsync();
    }

    private void EnrollStudent()
    {
        if (SelectedCourse is null || SelectedStudentToEnroll is null) return;
        if (_repo.Enrollments.Any(e => e.CourseId == SelectedCourse.Id && e.StudentId == SelectedStudentToEnroll.Id)) return;
        
        _repo.Enrollments.Add(new Enrollment { CourseId = SelectedCourse.Id, StudentId = SelectedStudentToEnroll.Id });
        SelectedStudentToEnroll = null;
        _ = SaveAsync();
    }

    private void ToggleLesson()
    {
        if (SelectedNode is not Lesson lesson || SelectedEnrolledStudent is null || SelectedCourse is null) return;
        
        var enr = _repo.Enrollments.FirstOrDefault(e => e.CourseId == SelectedCourse.Id && e.StudentId == SelectedEnrolledStudent.Id);
        if (enr is null) return;

        if (enr.CompletedLessonIds.Contains(lesson.Id))
            enr.CompletedLessonIds.Remove(lesson.Id);
        else
            _repo.NotifyDataChanged();
            enr.CompletedLessonIds.Add(lesson.Id);

        _ = SaveAsync();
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