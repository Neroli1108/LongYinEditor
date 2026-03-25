using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace LongYinEditor.Models;

public class MemoryEntry : INotifyPropertyChanged
{
    private string _currentValue = "?";
    private string _newValue = string.Empty;
    private bool _isLocked;

    public string DisplayName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;

    /// <summary>Address offsets for pointer chain scanning. Empty if using AOB scan.</summary>
    public long[]? Offsets { get; set; }

    /// <summary>The resolved address in memory, 0 if not yet found.</summary>
    public nint Address { get; set; }

    /// <summary>Data type: Int32, Single, Int64, Double</summary>
    public Type ValueType { get; set; } = typeof(int);

    public string CurrentValue
    {
        get => _currentValue;
        set { _currentValue = value; OnPropertyChanged(); }
    }

    public string NewValue
    {
        get => _newValue;
        set { _newValue = value; OnPropertyChanged(); }
    }

    public bool IsLocked
    {
        get => _isLocked;
        set { _isLocked = value; OnPropertyChanged(); }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? name = null)
        => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
