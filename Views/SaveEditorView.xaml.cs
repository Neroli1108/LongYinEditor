using System.Collections.ObjectModel;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using LongYinEditor.Models;
using LongYinEditor.Services;

namespace LongYinEditor.Views;

public partial class SaveEditorView : UserControl
{
    private readonly SaveFileService _saveService = new();
    private string _gamePath = string.Empty;
    private string _saveDir = string.Empty;
    private string _currentSlotPath = string.Empty;
    private ObservableCollection<EditableValue> _allValues = new();
    private ObservableCollection<EditableValue> _filteredValues = new();
    private bool _rawJsonEditedByUser;
    private bool _showAllFields;

    // Category filter keys in order — used to map index to internal category name
    private static readonly string[] CategoryKeys =
    {
        "cat.all", "cat.currency", "cat.vitals", "cat.attributes", "cat.combat",
        "cat.life", "cat.kungfu", "cat.exp", "cat.battle", "cat.potential",
        "cat.utility", "cat.fame", "cat.talents", "cat.contribution", "cat.sect",
        "cat.world", "cat.charinfo"
    };

    // Internal category values used by EditableValue.Category (always English)
    private static readonly string[] CategoryValues =
    {
        "All", "Currency", "Vitals", "Attributes", "CombatSkills",
        "LifeSkills", "KungfuSkills", "ExpRate", "BattleBonus", "Potential",
        "Utility", "Fame", "Talents", "Contribution", "SectResources",
        "World", "CharInfo"
    };

    public SaveEditorView()
    {
        InitializeComponent();
        ValuesGrid.ItemsSource = _filteredValues;
        LanguageService.LanguageChanged += ApplyLanguage;
        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        var L = (string key) => LanguageService.Get(key);

        // Headers & labels
        GameLocationHeader.Text = L("save.game_location");
        PathLabel.Text = L("save.path");
        BrowseButton.Content = L("save.browse");
        AutoDetectButton.Content = L("save.auto_detect");
        SaveSlotLabel.Text = L("save.save_slot");
        LoadButton.Content = L("save.load");
        QuickActionsHeader.Text = L("save.quick_actions");
        EditableValuesHeader.Text = L("save.editable_values");
        FilterLabel.Text = L("save.filter");
        CategoryLabel.Text = L("save.category");
        RawJsonHeader.Text = L("save.raw_json");
        FileLabel.Text = L("save.file");
        ReloadButton.Content = L("save.reload");
        SaveChangesButton.Content = L("save.save_changes");

        // Quick action buttons
        BtnMaxAttri.Content = L("btn.max_attri");
        BtnAttriPlus.Content = L("btn.attri_plus");
        BtnCombatCap.Content = L("btn.combat_cap");
        BtnLifeCap.Content = L("btn.life_cap");
        BtnCombatPlus.Content = L("btn.combat_plus");
        BtnLifePlus.Content = L("btn.life_plus");
        BtnTalentPlus.Content = L("btn.talent_plus");
        BtnExp10x.Content = L("btn.exp_10x");
        BtnMoneyPlus.Content = L("btn.money_plus");
        BtnMoneyPlus100k.Content = L("btn.money_plus_100k");
        BtnMaxWeightPlus.Content = L("btn.weight_plus");
        BtnFavorPlus.Content = L("btn.favor_plus");
        BtnFavorMax.Content = L("btn.favor_max");
        BtnBookExp5x.Content = L("btn.book_exp_5x");
        BtnPracticeExpPlus.Content = L("btn.practice_exp_plus");
        BtnFightExpPlus.Content = L("btn.fight_exp_plus");
        BtnKungfuExpPlus.Content = L("btn.kungfu_exp_plus");
        BtnTalentSlotPlus.Content = L("btn.talent_slot_plus");
        BtnTalentRemove.Content = L("btn.talent_remove");
        BtnTalentReset.Content = L("btn.talent_reset");
        BtnUnlockAchievements.Content = L("btn.unlock_achievements");
        BtnHealFull.Content = L("btn.heal_full");
        BtnMaxPotentials.Content = L("btn.max_potentials");
        BtnMaxKungfuLv.Content = L("btn.max_kungfu_lv");
        BtnSectResMax.Content = L("btn.sect_res_max");
        BtnFamePlus.Content = L("btn.fame_plus");

        // Expander headers
        GroupStats.Header = L("group.stats");
        GroupExp.Header = L("group.exp");
        GroupWealth.Header = L("group.wealth");
        GroupTalents.Header = L("group.talents");
        GroupSocial.Header = L("group.social");

        // Show All Fields checkbox
        ShowAllFieldsCheck.Content = L("save.show_all_fields");

        // DataGrid column headers
        ColCategory.Header = L("save.col_category");
        ColField.Header = L("save.col_field");
        ColValue.Header = L("save.col_value");
        ColPath.Header = L("save.col_path");

        RebuildCategoryFilter();
    }

    /// <summary>
    /// Rebuild the category filter dropdown.
    /// Curated mode: localized fixed categories. All-fields mode: distinct categories
    /// observed in _allValues (the JSON's actual top-level keys). Selection preserved
    /// by tag if possible, otherwise resets to "All".
    /// </summary>
    private void RebuildCategoryFilter()
    {
        if (CategoryFilter == null) return;
        var L = (string key) => LanguageService.Get(key);
        var prevTag = (CategoryFilter.SelectedItem as ComboBoxItem)?.Tag?.ToString();

        CategoryFilter.Items.Clear();

        if (_showAllFields)
        {
            CategoryFilter.Items.Add(new ComboBoxItem { Content = L("cat.all"), Tag = "All" });
            foreach (var c in _allValues.Select(v => v.Category).Distinct().OrderBy(x => x))
                CategoryFilter.Items.Add(new ComboBoxItem { Content = c, Tag = c });
        }
        else
        {
            for (int i = 0; i < CategoryKeys.Length; i++)
            {
                var item = new ComboBoxItem { Content = L(CategoryKeys[i]), Tag = CategoryValues[i] };
                CategoryFilter.Items.Add(item);
            }
        }

        if (!string.IsNullOrEmpty(prevTag))
        {
            foreach (ComboBoxItem item in CategoryFilter.Items)
            {
                if (item.Tag?.ToString() == prevTag)
                {
                    CategoryFilter.SelectedItem = item;
                    return;
                }
            }
        }
        CategoryFilter.SelectedIndex = 0;
    }

    private void ShowAllFields_Toggle(object sender, RoutedEventArgs e)
    {
        _showAllFields = ShowAllFieldsCheck.IsChecked == true;
        if (!_saveService.IsLoaded) return;
        RefreshEditorValues();
    }

    private void AutoDetect_Click(object sender, RoutedEventArgs e)
    {
        SetStatus(LanguageService.Get("status.searching"));

        var (gamePath, saveDir, diagnostics) = GameLocatorService.AutoDetect();

        if (gamePath != null && saveDir != null)
        {
            _gamePath = gamePath;
            _saveDir = saveDir;
            GamePathBox.Text = saveDir;
            LoadSaveSlots();
            SetStatus(string.Format(LanguageService.Get("status.found_game"), gamePath));
        }
        else
        {
            var diagText = string.Join("\n", diagnostics);
            MessageBox.Show(
                string.Format(LanguageService.Get("dlg.auto_detect_msg"), diagText),
                LanguageService.Get("dlg.auto_detect_title"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            SetStatus(LanguageService.Get("status.auto_detect_failed"));
        }
    }

    private void BrowseGamePath_Click(object sender, RoutedEventArgs e)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog
        {
            Title = LanguageService.Get("dlg.browse_title"),
            Filter = "All files (*.*)|*.*|Game exe (*.exe)|*.exe|Save files (*)|*",
            CheckFileExists = true
        };

        if (dialog.ShowDialog() != true) return;

        var selectedDir = Path.GetDirectoryName(dialog.FileName) ?? dialog.FileName;

        var (gamePath, saveDir) = GameLocatorService.FindFromUserPath(selectedDir);

        if (saveDir != null)
        {
            _gamePath = gamePath ?? selectedDir;
            _saveDir = saveDir;
            GamePathBox.Text = saveDir;
            LoadSaveSlots();
            SetStatus(string.Format(LanguageService.Get("status.save_dir_found"), saveDir));
        }
        else
        {
            _gamePath = selectedDir;
            GamePathBox.Text = selectedDir;

            var contents = "Contents of selected folder:\n";
            try
            {
                foreach (var d in Directory.GetDirectories(selectedDir))
                    contents += $"  [DIR] {Path.GetFileName(d)}\n";
                foreach (var f in Directory.GetFiles(selectedDir))
                    contents += $"  [FILE] {Path.GetFileName(f)}\n";
            }
            catch { contents += "  (unable to list)"; }

            MessageBox.Show(
                $"No save slots found from: {selectedDir}\n\n{contents}\n" +
                "Try browsing to a file inside the Save folder,\n" +
                "or inside the game's root installation folder.",
                LanguageService.Get("dlg.no_slots_title"),
                MessageBoxButton.OK, MessageBoxImage.Information);
            SetStatus(LanguageService.Get("status.no_saves"));
        }
    }

    private void LoadSaveSlots()
    {
        SaveSlotCombo.Items.Clear();

        var slots = GameLocatorService.GetSaveSlots(_saveDir);

        foreach (var slot in slots)
            SaveSlotCombo.Items.Add(slot);

        if (slots.Count > 0)
        {
            SaveSlotCombo.SelectedIndex = 0;
            SetStatus(string.Format(LanguageService.Get("status.found_slots"), slots.Count, _saveDir));
        }
        else
        {
            SetStatus(string.Format(LanguageService.Get("status.no_slots_in"), _saveDir));
        }
    }

    private void SaveSlotCombo_SelectionChanged(object sender, SelectionChangedEventArgs e) { }

    private async void LoadSaveSlot_Click(object sender, RoutedEventArgs e)
    {
        if (SaveSlotCombo.SelectedItem is not SaveSlotInfo slot) return;

        _currentSlotPath = slot.FolderPath;
        SetStatus(string.Format(LanguageService.Get("status.loading"), slot.Name));

        var loaded = await _saveService.LoadSaveSlot(slot.FolderPath);

        if (loaded)
        {
            var values = _showAllFields
                ? _saveService.BuildAllEditableValues()
                : _saveService.BuildEditableValues();
            _allValues = new ObservableCollection<EditableValue>(values);
            if (_showAllFields) RebuildCategoryFilter();
            ApplyFilter();

            JsonFileCombo.Items.Clear();
            foreach (var name in _saveService.GetLoadedFileNames())
                JsonFileCombo.Items.Add(name);
            if (JsonFileCombo.Items.Count > 0)
                JsonFileCombo.SelectedIndex = 0;

            SetStatus(string.Format(LanguageService.Get("status.loaded"),
                slot.Name, values.Count, _saveService.GetLoadedFileNames().Count));
        }
        else
        {
            var fileList = string.Join(", ", slot.DataFiles);
            MessageBox.Show(
                string.Format(LanguageService.Get("dlg.load_failed_msg"), fileList),
                LanguageService.Get("dlg.load_failed_title"),
                MessageBoxButton.OK, MessageBoxImage.Warning);
            SetStatus(LanguageService.Get("status.load_failed"));
        }
    }

    private void JsonFileCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (JsonFileCombo.SelectedItem is string fileName)
        {
            _rawJsonEditedByUser = false;
            var json = _saveService.GetRawJson(fileName);
            RawJsonEditor.Text = json ?? string.Empty;
            _rawJsonEditedByUser = false;
        }
    }

    private void RawJsonEditor_TextChanged(object sender, TextChangedEventArgs e)
    {
        _rawJsonEditedByUser = true;
    }

    private void FilterBox_TextChanged(object sender, TextChangedEventArgs e) => ApplyFilter();
    private void CategoryFilter_SelectionChanged(object sender, SelectionChangedEventArgs e) => ApplyFilter();

    private void ApplyFilter()
    {
        _filteredValues.Clear();
        var filterText = FilterBox?.Text?.ToLowerInvariant() ?? string.Empty;

        // Get internal category value from Tag
        var selectedItem = CategoryFilter?.SelectedItem as ComboBoxItem;
        var category = selectedItem?.Tag?.ToString() ?? "All";

        foreach (var val in _allValues)
        {
            if (category != "All" && val.Category != category)
                continue;
            if (!string.IsNullOrEmpty(filterText) &&
                !val.DisplayName.ToLowerInvariant().Contains(filterText) &&
                !val.JsonPath.ToLowerInvariant().Contains(filterText))
                continue;
            _filteredValues.Add(val);
        }
    }

    private void MaxAttri120_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }

        int changed = 0;
        for (int i = 0; i < 6; i++)
        {
            var path = $"[0].maxAttri[{i}]";
            var cur = _saveService.GetValue(path);
            if (cur != null && double.TryParse(cur, out var val) && val < 120)
            {
                _saveService.SetValue(path, "120");
                changed++;
            }
        }

        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.set_max_attri"), changed));
    }

    private void AttriPlus20_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = IncreaseSkillsIfNotMax("baseAttri", "maxAttri", 6, 20);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.inc_attri"), changed));
    }

    private void MaxCombatCap120_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = SetSkillCaps("maxFightSkill", 9, 120);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.set_combat_cap"), changed));
    }

    private void MaxLifeCap120_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = SetSkillCaps("maxLivingSkill", 9, 120);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.set_life_cap"), changed));
    }

    private int SetSkillCaps(string maxField, int count, double target)
    {
        int changed = 0;
        for (int i = 0; i < count; i++)
        {
            var path = $"[0].{maxField}[{i}]";
            var cur = _saveService.GetValue(path);
            if (cur != null && double.TryParse(cur, out var val) && val < target)
            {
                _saveService.SetValue(path, target.ToString());
                changed++;
            }
        }
        return changed;
    }

    private void CombatSkillsPlus20_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = IncreaseSkillsIfNotMax("baseFightSkill", "maxFightSkill", 9, 20);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.inc_combat"), changed));
    }

    private void LifeSkillsPlus20_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = IncreaseSkillsIfNotMax("baseLivingSkill", "maxLivingSkill", 9, 20);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.inc_life"), changed));
    }

    private void TalentPlus10_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var cur = _saveService.GetValue("[0].heroTagPoint");
        if (cur != null && double.TryParse(cur, out var val))
        {
            _saveService.SetValue("[0].heroTagPoint", (val + 10).ToString());
            RefreshEditorValues();
            SetStatus(string.Format(LanguageService.Get("status.talent"), val, val + 10));
        }
    }

    private void AllExp10x_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }

        var codes = new[] { "72", "176", "177", "178",
            "179", "180", "181", "182", "183", "184", "185", "186", "187",
            "188", "189", "190", "191", "192", "193", "194", "195", "196" };

        foreach (var code in codes)
            _saveService.SetValue($"SpeData:{code}", "10");

        RefreshEditorValues();
        SetStatus(LanguageService.Get("status.exp_10x"));
    }

    private void MoneyPlus10k_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var cur = _saveService.GetValue("[0].itemListData.money");
        if (cur != null && long.TryParse(cur, out var val))
        {
            _saveService.SetValue("[0].itemListData.money", (val + 10000).ToString());
            RefreshEditorValues();
            SetStatus(string.Format(LanguageService.Get("status.money"), val, val + 10000));
        }
    }

    private void MoneyPlus100k_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var cur = _saveService.GetValue("[0].itemListData.money");
        if (cur != null && long.TryParse(cur, out var val))
        {
            _saveService.SetValue("[0].itemListData.money", (val + 100000).ToString());
            RefreshEditorValues();
            SetStatus(string.Format(LanguageService.Get("status.money"), val, val + 100000));
        }
    }

    private void MaxWeightPlus_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var cur = _saveService.GetValue("[0].itemListData.maxWeight");
        if (cur != null && double.TryParse(cur, out var val))
        {
            var newVal = val + 1000;
            _saveService.SetValue("[0].itemListData.maxWeight", newVal.ToString());
            RefreshEditorValues();
            SetStatus(string.Format(LanguageService.Get("status.weight"), val, newVal));
        }
    }

    private void NpcFavorPlus10_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.IncreaseAllNpcFavor(10, 100);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.favor_inc"), changed));
    }

    private void NpcFavorMax_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.MaxAllNpcFavor(100);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.favor_max"), changed));
    }

    private void BookExp5x_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.MultiplyBookExp(5);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.book_exp_5x"), changed));
    }

    private void PracticeExpPlus1k_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.IncreaseMaxPracticeExp(1000);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.practice_exp_plus"), changed));
    }

    private void FightExpPlus1k_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.IncreaseFightExp(1000);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.fight_exp_plus"), changed));
    }

    private void KungfuExpPlus_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.IncreaseAllKungfuExp(5000);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.kungfu_exp_plus"), changed));
    }

    private void HealFull_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int written = _saveService.HealFull();
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.heal_full"), written));
    }

    private void MaxPotentials_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        // SpeData potential codes match the AddSpeData entries in BuildEditableValues:
        // 33-37, 39-47 (38 is intentionally skipped — it's not a player-facing potential).
        var codes = new[] { "33", "34", "35", "36", "37", "39", "40", "41", "42", "43", "44", "45", "46", "47" };
        foreach (var code in codes)
            _saveService.SetValue($"SpeData:{code}", "999");
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.max_potentials"), codes.Length));
    }

    private void MaxKungfuLevels_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int changed = _saveService.SetAllKungfuLevels(10);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.max_kungfu_lv"), changed));
    }

    private void SectResourcesMax_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var (filled, name) = _saveService.MaxSectResources();
        RefreshEditorValues();
        if (string.IsNullOrEmpty(name))
            SetStatus(LanguageService.Get("status.no_sect"));
        else
            SetStatus(string.Format(LanguageService.Get("status.sect_resources"), name, filled));
    }

    private void FamePlus1k_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        var cur = _saveService.GetValue("[0].fame");
        if (cur != null && double.TryParse(cur, out var val))
        {
            var newVal = val + 1000;
            _saveService.SetValue("[0].fame", newVal.ToString());
            RefreshEditorValues();
            SetStatus(string.Format(LanguageService.Get("status.fame"), val, newVal));
        }
    }

    private void TalentSlotPlus_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int currentCount = _saveService.GetTalentCount();

        // Ask user for tagID
        var input = Microsoft.VisualBasic.Interaction.InputBox(
            string.Format(LanguageService.Get("dlg.talent_slot_msg"), currentCount),
            LanguageService.Get("dlg.talent_slot_title"),
            "0");

        if (string.IsNullOrWhiteSpace(input)) return;
        if (!int.TryParse(input, out var tagId)) return;

        var (oldCount, newCount) = _saveService.AddTalentSlots(1, tagId);
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.talent_slot"), oldCount, newCount, tagId));
    }

    private void TalentRemove_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }
        int currentCount = _saveService.GetTalentCount();

        var input = Microsoft.VisualBasic.Interaction.InputBox(
            string.Format(LanguageService.Get("dlg.talent_remove_msg"), currentCount),
            LanguageService.Get("dlg.talent_remove_title"),
            "0");

        if (string.IsNullOrWhiteSpace(input)) return;
        if (!int.TryParse(input, out var tagId)) return;

        var (removed, newCount, refundedTo) = _saveService.RemoveTalentByTagId(tagId);
        RefreshEditorValues();
        SetStatus(removed
            ? string.Format(LanguageService.Get("status.talent_removed"), tagId, newCount, refundedTo)
            : string.Format(LanguageService.Get("status.talent_not_found"), tagId));
    }

    private void TalentReset_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded) { SetStatus(LanguageService.Get("status.load_first")); return; }

        var confirm = MessageBox.Show(
            LanguageService.Get("dlg.talent_reset_msg"),
            LanguageService.Get("dlg.talent_reset_title"),
            MessageBoxButton.YesNo, MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes) return;

        var (removed, refundedTo) = _saveService.ResetChosenTalents();
        RefreshEditorValues();
        SetStatus(string.Format(LanguageService.Get("status.talent_reset"), removed, refundedTo));
    }

    private async void UnlockAchievements_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            LanguageService.Get("dlg.achievements_msg"),
            LanguageService.Get("dlg.achievements_title"),
            MessageBoxButton.YesNo, MessageBoxImage.Warning);
        if (confirm != MessageBoxResult.Yes) return;

        BtnUnlockAchievements.IsEnabled = false;
        SetStatus(LanguageService.Get("status.achievements_running"));

        var result = await Task.Run(() => SteamAchievementService.UnlockAll());

        BtnUnlockAchievements.IsEnabled = true;

        if (result.ok)
        {
            SetStatus(string.Format(LanguageService.Get("status.achievements_done"), result.unlocked, result.total));
        }
        else
        {
            MessageBox.Show(
                result.error ?? "Unknown Steam error.",
                LanguageService.Get("dlg.achievements_failed_title"),
                MessageBoxButton.OK, MessageBoxImage.Error);
            SetStatus(LanguageService.Get("status.achievements_failed"));
        }
    }

    private int IncreaseSkillsIfNotMax(string baseField, string maxField, int count, double increment)
    {
        int changed = 0;
        for (int i = 0; i < count; i++)
        {
            var basePath = $"[0].{baseField}[{i}]";
            var maxPath = $"[0].{maxField}[{i}]";
            var baseStr = _saveService.GetValue(basePath);
            var maxStr = _saveService.GetValue(maxPath);

            if (baseStr == null || maxStr == null) continue;
            if (!double.TryParse(baseStr, out var baseVal)) continue;
            if (!double.TryParse(maxStr, out var maxVal)) continue;

            if (baseVal >= maxVal) continue;

            var newVal = Math.Min(baseVal + increment, maxVal);
            _saveService.SetValue(basePath, newVal.ToString());
            changed++;
        }
        return changed;
    }

    private void RefreshEditorValues()
    {
        var values = _showAllFields
            ? _saveService.BuildAllEditableValues()
            : _saveService.BuildEditableValues();
        _allValues = new ObservableCollection<EditableValue>(values);

        // In all-fields mode, the available categories depend on the actual JSON keys
        // (different per save), so rebuild the dropdown options. Curated mode uses
        // a fixed localized list, refreshed only via ApplyLanguage.
        if (_showAllFields) RebuildCategoryFilter();

        ApplyFilter();

        // Right pane shows a textual snapshot loaded on file selection — quick-action
        // edits mutate the in-memory JToken but never re-render this text. Re-pull it
        // here so the user sees their change reflected. Skip when the user is mid-edit
        // in the raw JSON box, otherwise we'd silently discard their typing.
        if (!_rawJsonEditedByUser && JsonFileCombo.SelectedItem is string fileName)
        {
            RawJsonEditor.Text = _saveService.GetRawJson(fileName) ?? string.Empty;
            _rawJsonEditedByUser = false;
        }
    }

    private void ValuesGrid_CellEditEnding(object sender, DataGridCellEditEndingEventArgs e)
    {
        if (e.EditAction == DataGridEditAction.Commit && e.EditingElement is TextBox tb)
        {
            if (e.Row.Item is EditableValue editableValue)
            {
                _saveService.SetValue(editableValue.JsonPath, tb.Text);
            }
        }
    }

    private async void SaveChanges_Click(object sender, RoutedEventArgs e)
    {
        if (!_saveService.IsLoaded)
        {
            SetStatus(LanguageService.Get("status.no_data"));
            return;
        }

        if (_rawJsonEditedByUser && JsonFileCombo.SelectedItem is string fileName && !string.IsNullOrEmpty(_currentSlotPath))
        {
            var rawJson = RawJsonEditor.Text;
            try
            {
                Newtonsoft.Json.Linq.JToken.Parse(rawJson);
                await _saveService.SetRawJsonAndSave(fileName, rawJson, _currentSlotPath);
            }
            catch (Newtonsoft.Json.JsonReaderException ex)
            {
                MessageBox.Show(
                    string.Format(LanguageService.Get("dlg.json_error_msg"), ex.Message),
                    LanguageService.Get("dlg.json_error_title"),
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            _rawJsonEditedByUser = false;
        }

        var saved = await _saveService.Save();
        SaveStatusText.Text = saved ? "Saved!" : "Failed!";
        SetStatus(saved ? LanguageService.Get("status.saved") : LanguageService.Get("status.save_failed"));
    }

    private async void Reload_Click(object sender, RoutedEventArgs e)
    {
        if (!string.IsNullOrEmpty(_currentSlotPath))
        {
            await _saveService.LoadSaveSlot(_currentSlotPath);
            var values = _showAllFields
                ? _saveService.BuildAllEditableValues()
                : _saveService.BuildEditableValues();
            _allValues = new ObservableCollection<EditableValue>(values);
            if (_showAllFields) RebuildCategoryFilter();
            ApplyFilter();

            if (JsonFileCombo.SelectedItem is string fileName)
                RawJsonEditor.Text = _saveService.GetRawJson(fileName) ?? string.Empty;

            SetStatus(LanguageService.Get("status.reloaded"));
        }
    }

    private void SetStatus(string message)
    {
        if (Window.GetWindow(this) is MainWindow mainWindow)
            mainWindow.SetStatus(message);
    }
}
