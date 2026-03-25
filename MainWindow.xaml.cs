using System.Windows;
using LongYinEditor.Services;

namespace LongYinEditor;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        LanguageService.LanguageChanged += ApplyLanguage;
        ApplyLanguage();
    }

    private void LangToggle_Click(object sender, RoutedEventArgs e)
    {
        LanguageService.Toggle();
    }

    private void ApplyLanguage()
    {
        Title = LanguageService.Get("main.title");
        TitlePrefix.Text = LanguageService.Get("main.title_prefix");
        TitleSuffix.Text = " " + LanguageService.Get("main.title_suffix");
        LangButton.Content = LanguageService.Get("main.lang_button");
        StatusText.Text = LanguageService.Get("main.status_ready");
        BackupWarning.Text = LanguageService.Get("main.backup_warning");
        TabSave.Header = LanguageService.Get("main.tab_save");
        TabMemory.Header = LanguageService.Get("main.tab_memory");
    }

    public void SetStatus(string message)
    {
        Dispatcher.Invoke(() => StatusText.Text = message);
    }
}
