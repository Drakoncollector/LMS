using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LmsApp.Models;

public class Course : INotifyPropertyChanged
{
    private Guid _id = Guid.NewGuid();
    private string _title = "";
    private string _teacher = "";
    private CourseStatus _status = CourseStatus.Draft;

    public Guid Id { get => _id; set => Set(ref _id, value); }
    public string Title { get => _title; set => Set(ref _title, value); }
    public string Teacher { get => _teacher; set => Set(ref _teacher, value); }
    public CourseStatus Status { get => _status; set => Set(ref _status, value); }

    public ObservableCollection<CourseModule> Modules { get; set; } = new();
    public ObservableCollection<Assignment> Assignments { get; set; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T f, T v, [CallerMemberName] string? n = null)
    {
        if (EqualityComparer<T>.Default.Equals(f, v)) return;
        f = v; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}