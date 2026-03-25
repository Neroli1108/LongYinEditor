namespace LongYinEditor.Services;

public enum AppLanguage { English, Chinese }

public static class LanguageService
{
    public static AppLanguage Current { get; private set; } = AppLanguage.English;
    public static event Action? LanguageChanged;

    public static void Toggle()
    {
        Current = Current == AppLanguage.English ? AppLanguage.Chinese : AppLanguage.English;
        LanguageChanged?.Invoke();
    }

    public static string Get(string key)
    {
        var dict = Current == AppLanguage.Chinese ? Cn : En;
        return dict.TryGetValue(key, out var val) ? val : key;
    }

    private static readonly Dictionary<string, string> En = new()
    {
        // MainWindow
        ["main.title"] = "Long Yin Li Zhi Zhuan - Game Editor",
        ["main.title_prefix"] = "Long Yin Li Zhi Zhuan",
        ["main.title_suffix"] = "Game Editor",
        ["main.tab_save"] = "Save File Editor",
        ["main.status_ready"] = "Ready",
        ["main.backup_warning"] = "Always backup your saves!",
        ["main.lang_button"] = "中文",

        // SaveEditorView
        ["save.game_location"] = "Game Save Location",
        ["save.path"] = "Path:",
        ["save.browse"] = "Browse",
        ["save.auto_detect"] = "Auto Detect",
        ["save.save_slot"] = "Save Slot:",
        ["save.load"] = "Load",
        ["save.quick_actions"] = "Quick Actions",
        ["save.editable_values"] = "Editable Values",
        ["save.filter"] = "Filter:",
        ["save.category"] = "Category:",
        ["save.raw_json"] = "Raw JSON Editor",
        ["save.file"] = "File:",
        ["save.reload"] = "Reload",
        ["save.save_changes"] = "Save Changes",
        ["save.col_category"] = "Category",
        ["save.col_field"] = "Field",
        ["save.col_value"] = "Value",
        ["save.col_path"] = "Path",

        // Quick action buttons
        ["btn.max_attri"] = "Max Attri → 120",
        ["btn.attri_plus"] = "Attributes +20",
        ["btn.combat_cap"] = "Combat Cap → 120",
        ["btn.life_cap"] = "Life Cap → 120",
        ["btn.combat_plus"] = "Combat Skills +20",
        ["btn.life_plus"] = "Life Skills +20",
        ["btn.talent_plus"] = "Talent +10",
        ["btn.exp_10x"] = "EXP ×10",
        ["btn.money_plus"] = "Money +10000",
        ["btn.favor_plus"] = "NPC Favor +10",
        ["btn.favor_max"] = "NPC Favor → Max",

        // Category filter items
        ["cat.all"] = "All",
        ["cat.currency"] = "Currency",
        ["cat.vitals"] = "Vitals",
        ["cat.attributes"] = "Attributes",
        ["cat.combat"] = "CombatSkills",
        ["cat.life"] = "LifeSkills",
        ["cat.kungfu"] = "KungfuSkills",
        ["cat.exp"] = "ExpRate",
        ["cat.battle"] = "BattleBonus",
        ["cat.potential"] = "Potential",
        ["cat.utility"] = "Utility",
        ["cat.fame"] = "Fame",
        ["cat.talents"] = "Talents",
        ["cat.contribution"] = "Contribution",
        ["cat.sect"] = "SectResources",
        ["cat.world"] = "World",
        ["cat.charinfo"] = "CharInfo",

        // Status messages
        ["status.searching"] = "Searching for game installation...",
        ["status.found_game"] = "Found game at: {0}",
        ["status.auto_detect_failed"] = "Auto-detect failed. Please browse manually.",
        ["status.save_dir_found"] = "Save directory found: {0}",
        ["status.no_saves"] = "No save slots found at selected location.",
        ["status.found_slots"] = "Found {0} save slot(s) in {1}",
        ["status.no_slots_in"] = "No save slots found in {0}",
        ["status.loading"] = "Loading {0}...",
        ["status.loaded"] = "Loaded {0} — {1} editable fields, {2} file(s).",
        ["status.load_failed"] = "Failed to load save slot.",
        ["status.load_first"] = "Load a save first.",
        ["status.set_max_attri"] = "Set {0} max attribute(s) to 120.",
        ["status.inc_attri"] = "Increased {0} attribute(s) by 20.",
        ["status.set_combat_cap"] = "Set {0} combat skill cap(s) to 120.",
        ["status.set_life_cap"] = "Set {0} life skill cap(s) to 120.",
        ["status.inc_combat"] = "Increased {0} combat skill(s) by 20.",
        ["status.inc_life"] = "Increased {0} life skill(s) by 20.",
        ["status.exp_10x"] = "All EXP rates set to 10x.",
        ["status.no_data"] = "No save data loaded.",
        ["status.saved"] = "Changes saved. Backup (.bak) created.",
        ["status.save_failed"] = "Failed to save changes.",
        ["status.reloaded"] = "Save data reloaded.",
        ["status.money"] = "Money: {0} → {1}",
        ["status.favor_inc"] = "Increased favor by 10 for {0} NPC(s). (cap=100)",
        ["status.favor_max"] = "Set favor to 100 for {0} NPC(s).",
        ["status.talent"] = "Talent: {0} → {1}",

        // Dialogs
        ["dlg.auto_detect_title"] = "Auto Detect Failed",
        ["dlg.auto_detect_msg"] = "Could not auto-detect game save files.\n\nPaths checked:\n{0}\n\nPlease use Browse to select the game folder or Save folder directly.",
        ["dlg.browse_title"] = "Select any file inside the game folder or Save folder",
        ["dlg.no_slots_title"] = "No Save Slots Found",
        ["dlg.load_failed_title"] = "Load Failed",
        ["dlg.load_failed_msg"] = "Failed to load save slot.\n\nFiles found: {0}\n\nThe save files might not be in JSON format, or the 'Hero' file is missing.",
        ["dlg.json_error_title"] = "JSON Error",
        ["dlg.json_error_msg"] = "Raw JSON syntax error:\n{0}\n\nFix the JSON or click Reload to discard raw edits.",
    };

    private static readonly Dictionary<string, string> Cn = new()
    {
        // MainWindow
        ["main.title"] = "龙胤立志传 - 游戏编辑器",
        ["main.title_prefix"] = "龙胤立志传",
        ["main.title_suffix"] = "游戏编辑器",
        ["main.tab_save"] = "存档编辑器",
        ["main.status_ready"] = "就绪",
        ["main.backup_warning"] = "请务必备份存档！",
        ["main.lang_button"] = "EN",

        // SaveEditorView
        ["save.game_location"] = "游戏存档位置",
        ["save.path"] = "路径：",
        ["save.browse"] = "浏览",
        ["save.auto_detect"] = "自动检测",
        ["save.save_slot"] = "存档槽位：",
        ["save.load"] = "加载",
        ["save.quick_actions"] = "快捷操作",
        ["save.editable_values"] = "可编辑数值",
        ["save.filter"] = "筛选：",
        ["save.category"] = "分类：",
        ["save.raw_json"] = "原始 JSON 编辑器",
        ["save.file"] = "文件：",
        ["save.reload"] = "重新加载",
        ["save.save_changes"] = "保存修改",
        ["save.col_category"] = "分类",
        ["save.col_field"] = "字段",
        ["save.col_value"] = "数值",
        ["save.col_path"] = "路径",

        // Quick action buttons
        ["btn.max_attri"] = "属性上限 → 120",
        ["btn.attri_plus"] = "属性 +20",
        ["btn.combat_cap"] = "武学上限 → 120",
        ["btn.life_cap"] = "技艺上限 → 120",
        ["btn.combat_plus"] = "武学 +20",
        ["btn.life_plus"] = "技艺 +20",
        ["btn.talent_plus"] = "天赋点 +10",
        ["btn.exp_10x"] = "经验倍率 ×10",
        ["btn.money_plus"] = "银两 +10000",
        ["btn.favor_plus"] = "NPC好感 +10",
        ["btn.favor_max"] = "NPC好感 → 满",

        // Category filter items
        ["cat.all"] = "全部",
        ["cat.currency"] = "货币",
        ["cat.vitals"] = "生命值",
        ["cat.attributes"] = "属性",
        ["cat.combat"] = "武学",
        ["cat.life"] = "技艺",
        ["cat.kungfu"] = "武功",
        ["cat.exp"] = "经验倍率",
        ["cat.battle"] = "战斗加成",
        ["cat.potential"] = "潜力",
        ["cat.utility"] = "实用",
        ["cat.fame"] = "名声",
        ["cat.talents"] = "天赋",
        ["cat.contribution"] = "贡献",
        ["cat.sect"] = "门派资源",
        ["cat.world"] = "世界",
        ["cat.charinfo"] = "角色信息",

        // Status messages
        ["status.searching"] = "正在搜索游戏安装路径...",
        ["status.found_game"] = "找到游戏：{0}",
        ["status.auto_detect_failed"] = "自动检测失败，请手动浏览。",
        ["status.save_dir_found"] = "找到存档目录：{0}",
        ["status.no_saves"] = "所选位置未找到存档。",
        ["status.found_slots"] = "在 {1} 找到 {0} 个存档槽位",
        ["status.no_slots_in"] = "在 {0} 中未找到存档槽位",
        ["status.loading"] = "正在加载 {0}...",
        ["status.loaded"] = "已加载 {0} — {1} 个可编辑字段，{2} 个文件。",
        ["status.load_failed"] = "加载存档失败。",
        ["status.load_first"] = "请先加载存档。",
        ["status.set_max_attri"] = "已将 {0} 个属性上限设为 120。",
        ["status.inc_attri"] = "已将 {0} 个属性增加 20。",
        ["status.set_combat_cap"] = "已将 {0} 个武学上限设为 120。",
        ["status.set_life_cap"] = "已将 {0} 个技艺上限设为 120。",
        ["status.inc_combat"] = "已将 {0} 个武学增加 20。",
        ["status.inc_life"] = "已将 {0} 个技艺增加 20。",
        ["status.exp_10x"] = "所有经验倍率已设为 10 倍。",
        ["status.no_data"] = "未加载存档数据。",
        ["status.saved"] = "修改已保存。已创建备份（.bak）。",
        ["status.save_failed"] = "保存失败。",
        ["status.reloaded"] = "存档数据已重新加载。",
        ["status.money"] = "银两：{0} → {1}",
        ["status.favor_inc"] = "已将 {0} 个NPC好感增加 10。（上限=100）",
        ["status.favor_max"] = "已将 {0} 个NPC好感设为 100。",
        ["status.talent"] = "天赋点：{0} → {1}",

        // Dialogs
        ["dlg.auto_detect_title"] = "自动检测失败",
        ["dlg.auto_detect_msg"] = "无法自动检测游戏存档。\n\n已检查的路径：\n{0}\n\n请使用浏览按钮手动选择游戏目录或存档目录。",
        ["dlg.browse_title"] = "选择游戏目录或存档目录中的任意文件",
        ["dlg.no_slots_title"] = "未找到存档",
        ["dlg.load_failed_title"] = "加载失败",
        ["dlg.load_failed_msg"] = "加载存档失败。\n\n找到的文件：{0}\n\n存档文件可能不是 JSON 格式，或缺少 Hero 文件。",
        ["dlg.json_error_title"] = "JSON 错误",
        ["dlg.json_error_msg"] = "原始 JSON 语法错误：\n{0}\n\n请修复 JSON 或点击重新加载放弃修改。",
    };
}
