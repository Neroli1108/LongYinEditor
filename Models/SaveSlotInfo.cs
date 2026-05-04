namespace LongYinEditor.Models;

public class SaveSlotInfo
{
    public string Name { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public DateTime LastModified { get; set; }
    public List<string> DataFiles { get; set; } = new();
    public bool IsLatest { get; set; }

    public override string ToString()
    {
        var marker = IsLatest ? "★ " : "    ";
        return $"{marker}{Name}  —  {LastModified:yyyy-MM-dd HH:mm:ss}";
    }
}
