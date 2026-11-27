using System.ComponentModel;
using LmsApp.Infrastructure;
using LmsApp.Models;
using LmsApp.Services;

namespace LmsApp.ViewModels;

public class SubmissionRowViewModel : ViewModelBase, IDataErrorInfo
{
    private readonly Assignment _assignment;
    private readonly Student _student;
    private readonly AppRepository _repo;
    private Submission? _submission;
    private string _scoreText;

    public SubmissionRowViewModel(Assignment a, Student s, Submission? sub, AppRepository repo)
    {
        _assignment = a;
        _student    = s;
        _submission = sub;
        _repo       = repo;
        _scoreText  = sub?.Score.ToString() ?? "";
    }

    public string StudentName => _student.FullName;
    public DateTime DueDate   => _assignment.DueDate;
    public int MaxScore       => _assignment.MaxScore;

    public SubmissionKind Kind
    {
        get
        {
            if (_submission is null)
                return _assignment.DueDate.Date < DateTime.Today
                    ? SubmissionKind.Overdue
                    : SubmissionKind.NotSubmitted;
            return _submission.SubmittedAt.Date > _assignment.DueDate.Date
                ? SubmissionKind.Late
                : SubmissionKind.Submitted;
        }
    }

    public string KindLabel => Kind switch
    {
        SubmissionKind.Submitted => "Сдано",
        SubmissionKind.Late      => "Сдано (поздно)",
        SubmissionKind.Overdue   => "Просрочено",
        _                        => "Не сдано"
    };

    public string ScoreText
    {
        get => _scoreText;
        set
        {
            if (!SetProperty(ref _scoreText, value)) return;
            OnPropertyChanged(nameof(HasErrors));
            if (!HasErrors) _ = SaveScoreAsync();
        }
    }

    public bool HasErrors => !string.IsNullOrEmpty(this[nameof(ScoreText)]);

    private async Task SaveScoreAsync()
    {
        if (!int.TryParse(_scoreText, out var score)) return;
        if (_submission is null)
        {
            _submission = new Submission
            {
                AssignmentId = _assignment.Id,
                StudentId    = _student.Id,
                Score        = score,
                SubmittedAt  = DateTime.UtcNow
            };
            _repo.Submissions.Add(_submission);
        }
        else
        {
            _submission.Score = score;
        }
        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(KindLabel));

        try { await _repo.SaveAllAsync(); } catch { }
    }

    public string Error => "";
    public string this[string column]
    {
        get
        {
            if (column != nameof(ScoreText)) return "";
            if (string.IsNullOrWhiteSpace(_scoreText)) return "";
            if (!int.TryParse(_scoreText, out var s)) return "Введите целое число";
            if (s < 0 || s > MaxScore) return $"Балл должен быть от 0 до {MaxScore}";
            return "";
        }
    }
}