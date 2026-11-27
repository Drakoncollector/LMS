using System.Globalization;
using System.Windows.Data;
using System.Windows.Media;
using LmsApp.Models;

namespace LmsApp.Converters;

public class ProgressToColorConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) =>
        v is double d
            ? d < 30 ? Brushes.IndianRed
            : d < 70 ? Brushes.Orange
            :          Brushes.SeaGreen
            : Brushes.Gray;
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

public class ProgressToTextConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) =>
        v is double d ? $"{d:0.#}%" : "0%";
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

public class DueDateToStatusConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c)
    {
        if (v is not DateTime due) return "";
        var days = (due.Date - DateTime.Today).Days;
        return days switch
        {
            < 0 => $"Просрочено {-days} дн.",
            0   => "Сегодня",
            _   => $"Осталось {days} дн."
        };
    }
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}

public class SubmissionStatusToColorConverter : IValueConverter
{
    public object Convert(object v, Type t, object p, CultureInfo c) => v switch
    {
        SubmissionKind.Submitted => Brushes.SeaGreen,
        SubmissionKind.Late      => Brushes.DarkOrange,
        SubmissionKind.Overdue   => Brushes.IndianRed,
        _                        => Brushes.Gray
    };
    public object ConvertBack(object v, Type t, object p, CultureInfo c) => throw new NotImplementedException();
}