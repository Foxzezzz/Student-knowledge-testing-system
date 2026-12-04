using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace KnowledgeTesting.Desktop.Models;

public abstract class ObservableBase : INotifyPropertyChanged
{
    public event PropertyChangedEventHandler? PropertyChanged;

    protected void Set<T>(ref T field, T value, [CallerMemberName] string? name = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
            return;
        field = value;
        Raise(name);
    }

    protected void Raise(string? name)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
    }
}

public class OptionVm : ObservableBase
{
    private string text = "";
    private bool isCorrect;

    public OptionVm(QuestionVm owner, string text, bool isCorrect)
    {
        Owner = owner;
        this.text = text;
        this.isCorrect = isCorrect;
    }

    public QuestionVm Owner { get; }
    public string Group => Owner.Group;

    public string Text
    {
        get => text;
        set => Set(ref text, value);
    }

    public bool IsCorrect
    {
        get => isCorrect;
        set => Set(ref isCorrect, value);
    }
}

public class QuestionVm : ObservableBase
{
    private string text = "";
    private int number;

    public QuestionVm(int number, string text)
    {
        this.number = number;
        this.text = text;
    }

    public string Group { get; } = "group-" + Guid.NewGuid().ToString("N");
    public ObservableCollection<OptionVm> Options { get; } = new();

    public string Text
    {
        get => text;
        set => Set(ref text, value);
    }

    public int Number
    {
        get => number;
        set
        {
            Set(ref number, value);
            Raise(nameof(Title));
        }
    }

    public string Title => $"Вопрос {Number}";

    public OptionVm AddOption(string optionText = "", bool isCorrect = false)
    {
        var option = new OptionVm(this, optionText, isCorrect);
        Options.Add(option);
        return option;
    }
}
