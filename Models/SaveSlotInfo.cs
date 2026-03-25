namespace LongYinEditor.Models;

public class SaveSlotInfo
{
    public string Name { get; set; } = string.Empty;
    public string FolderPath { get; set; } = string.Empty;
    public DateTime LastModified { get; set; }
    public List<string> DataFiles { get; set; } = new();

    public override string ToString() => $"{Name} ({LastModified:yyyy-MM-dd HH:mm:ss})";
}
