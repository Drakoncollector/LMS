using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class AssignmentsViewModel : ViewModelBase, IDataErrorInfo
{
    public enum FilterMode { All, Submitted, Overdue, NotSubmitted }

    private readonly AppRepository _repo;
    private FilterMode _filter = FilterMode.All;
    private Assignment? _selected;
    
    // Поля для формы создания задания
    private Course? _selectedCourse;
    private string _newTitle = "";
    private DateTime _newDueDate = DateTime.Today.AddDays(7);
    private string _newMaxScore = "100";

    public ObservableCollection<Course> Courses => _repo.Courses;
    public ObservableCollection<Assignment> Assignments { get; } = new();
    public ObservableCollection<SubmissionRowViewModel> Rows { get; } = new();
    public ICollectionView RowsView { get; }

    public Course? SelectedCourse
    {
        get => _selectedCourse;
        set
        {
            if (SetProperty(ref _selectedCourse, value))
            {
                AddAssignmentCommand.RaiseCanExecuteChanged();
            }
        }
    }

    public Assignment? SelectedAssignment
    {
        get => _selected;
        set { if (SetProperty(ref _selected, value)) RebuildRows(); }
    }

    public FilterMode CurrentFilter
    {
        get => _filter;
        set { if (SetProperty(ref _filter, value)) { RowsView.Refresh(); UpdateCounts(); } }
    }

    // Свойства формы с вызовом валидации
    public string NewTitle 
    { 
        get => _newTitle; 
        set { if (SetProperty(ref _newTitle, value)) { OnPropertyChanged(nameof(HasFormErrors)); AddAssignmentCommand.RaiseCanExecuteChanged(); } } 
    }
    
    public DateTime NewDueDate 
    { 
        get => _newDueDate; 
        set { if (SetProperty(ref _newDueDate, value)) { OnPropertyChanged(nameof(HasFormErrors)); AddAssignmentCommand.RaiseCanExecuteChanged(); } } 
    }
    
    public string NewMaxScore 
    { 
        get => _newMaxScore; 
        set { if (SetProperty(ref _newMaxScore, value)) { OnPropertyChanged(nameof(HasFormErrors)); AddAssignmentCommand.RaiseCanExecuteChanged(); } } 
    }

    public RelayCommand SetFilterAllCommand          { get; }
    public RelayCommand SetFilterSubmittedCommand    { get; }
    public RelayCommand SetFilterOverdueCommand      { get; }
    public RelayCommand SetFilterNotSubmittedCommand { get; }
    public RelayCommand AddAssignmentCommand         { get; }

    public int SubmittedCount    { get; private set; }
    public int OverdueCount      { get; private set; }
    public int NotSubmittedCount { get; private set; }

    public AssignmentsViewModel(AppRepository repo)
    {
        _repo = repo;

        RowsView = CollectionViewSource.GetDefaultView(Rows);
        RowsView.Filter = FilterRow;
        RowsView.SortDescriptions.Add(
            new SortDescription(nameof(SubmissionRowViewModel.DueDate), ListSortDirection.Ascending));

        if (RowsView is ICollectionViewLiveShaping live)
        {
            live.IsLiveFiltering = true;
            live.LiveFilteringProperties.Add(nameof(SubmissionRowViewModel.Kind));
        }

        SetFilterAllCommand          = new RelayCommand(() => CurrentFilter = FilterMode.All);
        SetFilterSubmittedCommand    = new RelayCommand(() => CurrentFilter = FilterMode.Submitted);
        SetFilterOverdueCommand      = new RelayCommand(() => CurrentFilter = FilterMode.Overdue);
        SetFilterNotSubmittedCommand = new RelayCommand(() => CurrentFilter = FilterMode.NotSubmitted);
        
        AddAssignmentCommand = new RelayCommand(AddAssignment, () => !HasFormErrors && SelectedCourse != null);

        _repo.Courses.CollectionChanged     += (_, _) => Reload();
        _repo.Enrollments.CollectionChanged += (_, _) => RebuildRows();
        _repo.Students.CollectionChanged    += (_, _) => RebuildRows();
        
        Reload();
        SelectedCourse ??= _repo.Courses.FirstOrDefault();
    }

    private void Reload()
    {
        Assignments.Clear();
        foreach (var c in _repo.Courses)
            foreach (var a in c.Assignments)
                Assignments.Add(a);
        SelectedAssignment ??= Assignments.FirstOrDefault();
    }

    private void AddAssignment()
    {
        if (SelectedCourse == null) return;

        var a = new Assignment
        {
            CourseId = SelectedCourse.Id,
            Title = NewTitle.Trim(),
            DueDate = NewDueDate,
            MaxScore = int.Parse(NewMaxScore)
        };

        // Добавляем в модель курса и в локальную коллекцию
        SelectedCourse.Assignments.Add(a);
        Assignments.Add(a);
        
        // Выделяем новое задание
        SelectedAssignment = a;

        // Сбрасываем форму
        NewTitle = ""; 
        NewDueDate = DateTime.Today.AddDays(7); 
        NewMaxScore = "100";

        _ = SaveAsync(); 
    }

    private async Task SaveAsync()
    {
        try { await _repo.SaveAllAsync(); }
        catch (Exception ex) { System.Windows.MessageBox.Show("Ошибка сохранения: " + ex.Message); }
    }


    private void RebuildRows()
    {
        Rows.Clear();
        if (SelectedAssignment is null) { UpdateCounts(); return; }

        var course = _repo.Courses.FirstOrDefault(c => c.Id == SelectedAssignment.CourseId);
        if (course is null) { UpdateCounts(); return; }

        foreach (var enr in _repo.Enrollments.Where(e => e.CourseId == course.Id))
        {
            var student = _repo.Students.FirstOrDefault(s => s.Id == enr.StudentId);
            if (student is null) continue;
            var sub = _repo.Submissions.FirstOrDefault(s =>
                s.AssignmentId == SelectedAssignment.Id && s.StudentId == enr.StudentId);
            Rows.Add(new SubmissionRowViewModel(SelectedAssignment, student, sub, _repo));
        }
        UpdateCounts();
    }

    private bool FilterRow(object o)
    {
        if (o is not SubmissionRowViewModel r) return false;
        return CurrentFilter switch
        {
            FilterMode.Submitted    => r.Kind is SubmissionKind.Submitted or SubmissionKind.Late,
            FilterMode.Overdue      => r.Kind == SubmissionKind.Overdue,
            FilterMode.NotSubmitted => r.Kind == SubmissionKind.NotSubmitted,
            _ => true
        };
    }

    private void UpdateCounts()
    {
        SubmittedCount    = Rows.Count(r => r.Kind is SubmissionKind.Submitted or SubmissionKind.Late);
        OverdueCount      = Rows.Count(r => r.Kind == SubmissionKind.Overdue);
        NotSubmittedCount = Rows.Count(r => r.Kind == SubmissionKind.NotSubmitted);
        OnPropertyChanged(nameof(SubmittedCount));
        OnPropertyChanged(nameof(OverdueCount));
        OnPropertyChanged(nameof(NotSubmittedCount));
    }

    // --- IDataErrorInfo ---
    public string Error => "";
    
    public string this[string column]
    {
        get
        {
            if (column == nameof(NewTitle) && string.IsNullOrWhiteSpace(NewTitle)) 
                return "Введите название";
                
            if (column == nameof(NewDueDate) && NewDueDate.Date < DateTime.Today) 
                return "Срок не может быть в прошлом";
                
            if (column == nameof(NewMaxScore) && (!int.TryParse(NewMaxScore, out var s) || s <= 0)) 
                return "Макс. балл должен быть > 0";
                
            return "";
        }
    }

    // Вспомогательное свойство для блокировки кнопки добавления
    public bool HasFormErrors => 
        !string.IsNullOrEmpty(this[nameof(NewTitle)]) || 
        !string.IsNullOrEmpty(this[nameof(NewDueDate)]) || 
        !string.IsNullOrEmpty(this[nameof(NewMaxScore)]);
}
