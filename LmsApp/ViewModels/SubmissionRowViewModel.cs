using System.Windows;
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
    private string _commentText; // Новое поле

    public SubmissionRowViewModel(Assignment a, Student s, Submission? sub, AppRepository repo)
    {
        _assignment = a;
        _student    = s;
        _submission = sub;
        _repo       = repo;
        _scoreText  = sub?.Score.ToString() ?? "";
        _commentText = sub?.Comment ?? "";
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
            if (!HasErrors) _ = SaveAsync();
        }
    }

    // Новое свойство для комментария
    public string CommentText
    {
        get => _commentText;
        set
        {
            if (!SetProperty(ref _commentText, value)) return;
            _ = SaveAsync();
        }
    }

    public bool HasErrors => !string.IsNullOrEmpty(this[nameof(ScoreText)]);

    // Переименовали SaveScoreAsync в SaveAsync, так как теперь сохраняем и балл, и комментарий
    private async Task SaveAsync()
    {
        bool isNew = _submission is null;
        
        if (isNew)
        {
            // Если балл еще не введен, не создаем сдачу просто из-за комментария
            if (!int.TryParse(_scoreText, out var score)) return;
            
            _submission = new Submission
            {
                AssignmentId = _assignment.Id,
                StudentId    = _student.Id,
                Score        = score,
                SubmittedAt  = DateTime.UtcNow,
                Comment      = _commentText
            };
            _repo.Submissions.Add(_submission);
        }
        else
        {
            if (int.TryParse(_scoreText, out var score))
                _submission.Score = score;
                
            _submission.Comment = _commentText;
        }

        OnPropertyChanged(nameof(Kind));
        OnPropertyChanged(nameof(KindLabel));
        _repo.NotifyDataChanged();

        try { await _repo.SaveAllAsync(); } catch (Exception ex)
{
    MessageBox.Show("Ошибка сохранения: " + ex.Message,
                    "Ошибка", MessageBoxButton.OK, MessageBoxImage.Error);
}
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