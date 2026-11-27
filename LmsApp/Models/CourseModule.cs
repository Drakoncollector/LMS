using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LmsApp.Models;

public class CourseModule : INotifyPropertyChanged
{
    private string _title = "";
    private int _orderNumber;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get => _title; set => Set(ref _title, value); }
    public int OrderNumber { get => _orderNumber; set => Set(ref _orderNumber, value); }
    public ObservableCollection<Lesson> Lessons { get; set; } = new();

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T f, T v, [CallerMemberName] string? n = null)
    {
        if (EqualityComparer<T>.Default.Equals(f, v)) return;
        f = v; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}