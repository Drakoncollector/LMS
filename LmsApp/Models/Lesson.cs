using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LmsApp.Models;

public class Lesson : INotifyPropertyChanged
{
    private string _title = "";
    private int _orderNumber, _durationMinutes;
    private MaterialType _materialType;

    public Guid Id { get; set; } = Guid.NewGuid();
    public string Title { get => _title; set => Set(ref _title, value); }
    public int OrderNumber { get => _orderNumber; set => Set(ref _orderNumber, value); }
    public int DurationMinutes { get => _durationMinutes; set => Set(ref _durationMinutes, value); }
    public MaterialType MaterialType { get => _materialType; set => Set(ref _materialType, value); }

    public event PropertyChangedEventHandler? PropertyChanged;
    private void Set<T>(ref T f, T v, [CallerMemberName] string? n = null)
    {
        if (EqualityComparer<T>.Default.Equals(f, v)) return;
        f = v; PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(n));
    }
}