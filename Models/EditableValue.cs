using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LongYinEditor.Models;

public class EditableValue : INotifyPropertyChanged
{
    private string _value = string.Empty;
    private bool _isModified;

    public string Key { get; set; } = string.Empty;
    public string DisplayName { get; set; } = string.Empty;
    public string JsonPath { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string OriginalValue { get; set; } = string.Empty;

    public string Value
    {
        get => _value;
        set
        {
            if (_value != value)
            {
                _value = value;
                IsModified = _value != OriginalValue;
                OnPropertyChanged();
            }
        }
    }

    public bool IsModified
    {
        get => _isModified;
        set { _isModified = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
