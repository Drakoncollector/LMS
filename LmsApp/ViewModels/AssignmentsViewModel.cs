using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows.Data;
using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class AssignmentsViewModel : ViewModelBase
{
    public enum FilterMode { All, Submitted, Overdue, NotSubmitted }

    private readonly AppRepository _repo;
    private FilterMode _filter = FilterMode.All;
    private Assignment? _selected;

    public ObservableCollection<Assignment> Assignments { get; } = new();
    public ObservableCollection<SubmissionRowViewModel> Rows { get; } = new();
    public ICollectionView RowsView { get; }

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

    public RelayCommand SetFilterAllCommand          { get; }
    public RelayCommand SetFilterSubmittedCommand    { get; }
    public RelayCommand SetFilterOverdueCommand      { get; }
    public RelayCommand SetFilterNotSubmittedCommand { get; }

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

        _repo.Courses.CollectionChanged     += (_, _) => Reload();
        _repo.Enrollments.CollectionChanged += (_, _) => RebuildRows();
        _repo.Students.CollectionChanged    += (_, _) => RebuildRows();
        Reload();
    }

    private void Reload()
    {
        Assignments.Clear();
        foreach (var c in _repo.Courses)
            foreach (var a in c.Assignments)
                Assignments.Add(a);
        SelectedAssignment ??= Assignments.FirstOrDefault();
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
}