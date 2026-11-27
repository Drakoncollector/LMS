using System.Windows.Input;
using LmsApp.Infrastructure;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class MainViewModel : ViewModelBase
{
    private ViewModelBase? _current;
    public ViewModelBase? CurrentViewModel { get => _current; set => SetProperty(ref _current, value); }

    public CoursesViewModel    Courses    { get; }
    public AssignmentsViewModel Assignments { get; }
    public ProgressViewModel   Progress   { get; }

    public ICommand ShowCoursesCommand     { get; }
    public ICommand ShowAssignmentsCommand { get; }
    public ICommand ShowProgressCommand    { get; }

    public MainViewModel(AppRepository repo)
    {
        Courses     = new CoursesViewModel(repo);
        Assignments = new AssignmentsViewModel(repo);
        Progress    = new ProgressViewModel(repo);

        ShowCoursesCommand     = new RelayCommand(() => CurrentViewModel = Courses);
        ShowAssignmentsCommand = new RelayCommand(() => CurrentViewModel = Assignments);
        ShowProgressCommand    = new RelayCommand(() => CurrentViewModel = Progress);

        CurrentViewModel = Courses;
    }
}