using System.IO;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using LongYinEditor.Models;

namespace LongYinEditor.Services;

public class SaveFileService
{
    // All loaded file data: fileName -> JToken (can be JObject or JArray)
    private readonly Dictionary<string, JToken> _files = new();
    private readonly Dictionary<string, string> _filePaths = new();

    /// <summary>Player hero data (first element of Hero array).</summary>
    public JToken? PlayerHero { get; private set; }
    public JToken? HeroArray { get; private set; }
    public bool IsLoaded => PlayerHero != null;

    // Known structure of player hero's indexed arrays
    private static readonly string[] AttriNames = { "力道 Strength", "灵巧 Dexterity", "根骨 Constitution", "智力 Intelligence", "意志 Willpower", "经脉 Meridians" };
    private static readonly string[] FightSkillNames = { "内功 InternalArts", "轻功 Lightness", "绝技 SpecialTech", "拳掌 Fist", "剑法 Sword", "刀法 Saber", "长兵 Polearm", "奇门 HiddenWeapon", "射术 Archery" };
    private static readonly string[] LivingSkillNames = { "医术 Medicine", "毒术 Poison", "学识 Knowledge", "口才 Eloquence", "采伐 Logging", "木植 Botany", "锻造 Forging", "炼药 Alchemy", "烹饪 Cooking" };
    private static readonly string[] SectResourceNames = { "银两 Money", "粮食 Food", "木料 Wood", "矿石 Ore", "药材 Herbs", "特殊 Special" };

    public async Task<bool> LoadSaveSlot(string slotPath)
    {
        _files.Clear();
        _filePaths.Clear();
        PlayerHero = null;
        HeroArray = null;

        if (!Directory.Exists(slotPath))
            return false;

        foreach (var file in Directory.GetFiles(slotPath))
        {
            var fileName = Path.GetFileName(file);
            // Skip non-data files
            if (fileName.EndsWith(".dat") || fileName.EndsWith(".vdf") || fileName.EndsWith(".bak"))
                continue;

            try
            {
                var content = await File.ReadAllTextAsync(file);
                var json = JToken.Parse(content); // Handles both JObject and JArray
                var name = Path.GetFileNameWithoutExtension(file);
                _files[name] = json;
                _filePaths[name] = file;
            }
            catch (JsonReaderException) { }
            catch (OutOfMemoryException) { }
        }

        // Extract player hero (index 0 of Hero array)
        if (_files.TryGetValue("Hero", out var heroToken))
        {
            HeroArray = heroToken;
            if (heroToken is JArray arr && arr.Count > 0)
                PlayerHero = arr[0];
            else if (heroToken is JObject obj)
                PlayerHero = obj; // Fallback if format is different
        }

        return PlayerHero != null || _files.Count > 0;
    }

    /// <summary>
    /// Walk every scalar leaf under PlayerHero ([0]) and emit one EditableValue per leaf.
    /// Used by the "Show All Fields" toggle so users can edit anything in the hero,
    /// not just curated quick-edit fields.
    /// </summary>
    public List<EditableValue> BuildAllEditableValues()
    {
        var values = new List<EditableValue>();
        if (PlayerHero is not JObject playerObj) return values;

        void Walk(JToken token, string path, string topCategory)
        {
            switch (token.Type)
            {
                case JTokenType.Object:
                    foreach (var prop in ((JObject)token).Properties())
                    {
                        var newPath = $"{path}.{prop.Name}";
                        var category = string.IsNullOrEmpty(topCategory) ? prop.Name : topCategory;
                        Walk(prop.Value, newPath, category);
                    }
                    break;
                case JTokenType.Array:
                    var arr = (JArray)token;
                    for (int i = 0; i < arr.Count; i++)
                        Walk(arr[i], $"{path}[{i}]", topCategory);
                    break;
                case JTokenType.Integer:
                case JTokenType.Float:
                case JTokenType.String:
                case JTokenType.Boolean:
                    var strVal = token.Type == JTokenType.Float
                        ? ((double)token).ToString("G")
                        : token.ToString();
                    values.Add(new EditableValue
                    {
                        Key = path,
                        DisplayName = path,
                        JsonPath = path,
                        Category = string.IsNullOrEmpty(topCategory) ? "_root" : topCategory,
                        OriginalValue = strVal,
                        Value = strVal
                    });
                    break;
            }
        }

        // Walk player object directly (skip the [0] wrapper since we know which hero we want).
        foreach (var prop in playerObj.Properties())
        {
            Walk(prop.Value, $"[0].{prop.Name}", prop.Name);
        }
        return values;
    }

    /// <summary>
    /// Build the list of editable values for the player hero with proper labels.
    /// </summary>
    public List<EditableValue> BuildEditableValues()
    {
        var values = new List<EditableValue>();
        if (PlayerHero == null) return values;

        // --- Currency ---
        AddValue(values, "Currency", "银两 Money", "[0].itemListData.money");
        AddValue(values, "Currency", "仓库银两 Storage Money", "[0].selfStorage.money");
        AddValue(values, "Currency", "薪俸 Salary", "[0].salary");

        // --- Vitals ---
        AddValue(values, "Vitals", "HP", "[0].hp");
        AddValue(values, "Vitals", "最大HP MaxHP", "[0].maxhp");
        AddValue(values, "Vitals", "真实最大HP RealMaxHP", "[0].realMaxHp");
        AddValue(values, "Vitals", "体力 Power", "[0].power");
        AddValue(values, "Vitals", "最大体力 MaxPower", "[0].maxPower");
        AddValue(values, "Vitals", "真实最大体力 RealMaxPower", "[0].realMaxPower");
        AddValue(values, "Vitals", "内力 Mana", "[0].mana");
        AddValue(values, "Vitals", "最大内力 MaxMana", "[0].maxMana");
        AddValue(values, "Vitals", "真实最大内力 RealMaxMana", "[0].realMaxMana");
        AddValue(values, "Vitals", "护甲 Armor", "[0].armor");
        AddValue(values, "Vitals", "外伤 ExtInjury", "[0].externalInjury");
        AddValue(values, "Vitals", "内伤 IntInjury", "[0].internalInjury");
        AddValue(values, "Vitals", "中毒 Poison", "[0].poisonInjury");

        // --- Base Attributes ---
        for (int i = 0; i < AttriNames.Length && i < 6; i++)
        {
            AddValue(values, "Attributes", $"基础 {AttriNames[i]}", $"[0].baseAttri[{i}]");
            AddValue(values, "Attributes", $"上限 {AttriNames[i]}", $"[0].maxAttri[{i}]");
        }

        // --- Combat Skills ---
        for (int i = 0; i < FightSkillNames.Length && i < 9; i++)
        {
            AddValue(values, "CombatSkills", $"基础 {FightSkillNames[i]}", $"[0].baseFightSkill[{i}]");
            AddValue(values, "CombatSkills", $"上限 {FightSkillNames[i]}", $"[0].maxFightSkill[{i}]");
        }

        // --- Life Skills ---
        for (int i = 0; i < LivingSkillNames.Length && i < 9; i++)
        {
            AddValue(values, "LifeSkills", $"基础 {LivingSkillNames[i]}", $"[0].baseLivingSkill[{i}]");
            AddValue(values, "LifeSkills", $"上限 {LivingSkillNames[i]}", $"[0].maxLivingSkill[{i}]");
        }

        // --- Fame & Reputation ---
        AddValue(values, "Fame", "声望 Fame", "[0].fame");
        AddValue(values, "Fame", "恶名 BadFame", "[0].badFame");
        AddValue(values, "Fame", "门派功绩 ForceContribution", "[0].forceContribution");
        AddValue(values, "Fame", "官府功绩 GovernContribution", "[0].governContribution");
        AddValue(values, "Fame", "忠诚 Loyal", "[0].loyal");
        AddValue(values, "Fame", "善恶 Evil", "[0].evil");
        AddValue(values, "Fame", "混乱 Chaos", "[0].chaos");

        // --- Talents ---
        AddValue(values, "Talents", "天赋点 TalentPoints", "[0].heroTagPoint");
        AddValue(values, "Talents", "自宅加成 SelfHouseAdd", "[0].selfHouseTotalAdd");

        // --- EXP Multipliers (heroSpeAddData codes) ---
        // These are in baseAddData.heroSpeAddData — modifying base is safest
        AddSpeData(values, "ExpRate", "经验获取% GeneralEXP", "72");
        AddSpeData(values, "ExpRate", "实战经验% CombatEXP", "176");
        AddSpeData(values, "ExpRate", "理论经验% BookEXP", "177");
        AddSpeData(values, "ExpRate", "技艺经验% LifeSkillEXP", "178");
        // Per martial art EXP
        AddSpeData(values, "ExpRate", "内功经验% InternalArtsEXP", "179");
        AddSpeData(values, "ExpRate", "轻功经验% LightnessEXP", "180");
        AddSpeData(values, "ExpRate", "绝技经验% SpecialTechEXP", "181");
        AddSpeData(values, "ExpRate", "掌法经验% PalmEXP", "182");
        AddSpeData(values, "ExpRate", "剑法经验% SwordEXP", "183");
        AddSpeData(values, "ExpRate", "刀法经验% SaberEXP", "184");
        AddSpeData(values, "ExpRate", "长兵经验% PolearmEXP", "185");
        AddSpeData(values, "ExpRate", "奇门经验% HiddenWeaponEXP", "186");
        AddSpeData(values, "ExpRate", "射术经验% ArcheryEXP", "187");
        // Per life skill EXP
        AddSpeData(values, "ExpRate", "医术经验% MedicineEXP", "188");
        AddSpeData(values, "ExpRate", "毒术经验% PoisonEXP", "189");
        AddSpeData(values, "ExpRate", "学识经验% KnowledgeEXP", "190");
        AddSpeData(values, "ExpRate", "口才经验% EloquenceEXP", "191");
        AddSpeData(values, "ExpRate", "采伐经验% LoggingEXP", "192");
        AddSpeData(values, "ExpRate", "木植经验% BotanyEXP", "193");
        AddSpeData(values, "ExpRate", "锻造经验% ForgingEXP", "194");
        AddSpeData(values, "ExpRate", "炼丹经验% AlchemyEXP", "195");
        AddSpeData(values, "ExpRate", "烹饪经验% CookingEXP", "196");

        // --- Battle Bonuses (heroSpeAddData) ---
        AddSpeData(values, "BattleBonus", "伤害加成 DamageBonus", "60");
        AddSpeData(values, "BattleBonus", "速度% Speed", "63");
        AddSpeData(values, "BattleBonus", "命中% HitRate", "64");
        AddSpeData(values, "BattleBonus", "闪避% Evasion", "65");
        AddSpeData(values, "BattleBonus", "暴击率% CritRate", "66");
        AddSpeData(values, "BattleBonus", "连击% Combo", "70");
        AddSpeData(values, "BattleBonus", "反击% Counter", "68");
        AddSpeData(values, "BattleBonus", "护甲率% ArmorRate", "62");
        AddSpeData(values, "BattleBonus", "恢复效率% Recovery", "73");
        AddSpeData(values, "BattleBonus", "负面抗性% DebuffResist", "76");

        // --- Potentials (codes 33-56, mirror of 0-23) ---
        AddSpeData(values, "Potential", "力道潜力 StrPotential", "33");
        AddSpeData(values, "Potential", "灵巧潜力 DexPotential", "34");
        AddSpeData(values, "Potential", "智力潜力 IntPotential", "35");
        AddSpeData(values, "Potential", "意志潜力 WilPotential", "36");
        AddSpeData(values, "Potential", "体质潜力 ConPotential", "37");
        AddSpeData(values, "Potential", "内功潜力 InternalPotential", "39");
        AddSpeData(values, "Potential", "轻功潜力 LightPotential", "40");
        AddSpeData(values, "Potential", "绝技潜力 SpecialPotential", "41");
        AddSpeData(values, "Potential", "掌法潜力 PalmPotential", "42");
        AddSpeData(values, "Potential", "剑法潜力 SwordPotential", "43");
        AddSpeData(values, "Potential", "刀法潜力 SaberPotential", "44");
        AddSpeData(values, "Potential", "长兵潜力 PolearmPotential", "45");
        AddSpeData(values, "Potential", "奇门潜力 HiddenWpnPotential", "46");
        AddSpeData(values, "Potential", "射术潜力 ArcheryPotential", "47");

        // --- Utility ---
        AddSpeData(values, "Utility", "声望获取% ReputationGain", "172");
        AddSpeData(values, "Utility", "贡献获取% ContribGain", "173");
        AddSpeData(values, "Utility", "大地图移速% MapSpeed", "174");
        AddSpeData(values, "Utility", "好感获取% AffinityGain", "212");

        // --- Character Info ---
        AddValue(values, "CharInfo", "姓名 Name", "[0].heroName");
        AddValue(values, "CharInfo", "姓 FamilyName", "[0].heroFamilyName");
        AddValue(values, "CharInfo", "年龄 Age", "[0].age");
        AddValue(values, "CharInfo", "最大负重 MaxWeight", "[0].itemListData.maxWeight");
        AddValue(values, "CharInfo", "人口 Population", "[0].population");

        // --- Contribution ---
        AddValue(values, "Contribution", "本月贡献 MonthContrib", "[0].thisMonthContribution");
        AddValue(values, "Contribution", "上月贡献 LastMonthContrib", "[0].lastMonthContribution");
        AddValue(values, "Contribution", "今年贡献 YearContrib", "[0].thisYearContribution");
        AddValue(values, "Contribution", "去年贡献 LastYearContrib", "[0].lastYearContribution");

        // --- Kungfu Skills (武功) ---
        if (HeroArray?.SelectToken("[0].kungfuSkills") is JArray kungfuArr)
        {
            for (int i = 0; i < kungfuArr.Count; i++)
            {
                var skill = kungfuArr[i];
                var skillId = skill["skillID"]?.ToString() ?? "?";
                var equipped = skill["equiped"]?.Value<bool>() == true ? " [E]" : "";
                var label = $"武功#{i} ID={skillId}{equipped}";

                AddValue(values, "KungfuSkills", $"{label} 等级Lv", $"[0].kungfuSkills[{i}].lv");
                AddValue(values, "KungfuSkills", $"{label} 战斗经验FightExp", $"[0].kungfuSkills[{i}].fightExp");
                AddValue(values, "KungfuSkills", $"{label} 读书经验BookExp", $"[0].kungfuSkills[{i}].bookExp");
            }
        }

        // --- Skill Max Practice Exp ---
        if (HeroArray?.SelectToken("[0].skillMaxPracticeExpData") is JArray practiceArr)
        {
            for (int i = 0; i < practiceArr.Count; i++)
            {
                var skillId = practiceArr[i]["skillID"]?.ToString() ?? "?";
                AddValue(values, "KungfuSkills", $"武功ID={skillId} 最大修炼经验", $"[0].skillMaxPracticeExpData[{i}].maxPracticeExp");
            }
        }

        // --- Sect Resources (from Save file) ---
        if (_files.TryGetValue("Save", out var saveToken))
        {
            var forceId = PlayerHero?["belongForceID"]?.Value<int>() ?? -1;
            if (forceId >= 0)
            {
                var forceName = saveToken.SelectToken($"Forces[{forceId}].forceName")?.ToString() ?? "Sect";
                for (int i = 0; i < SectResourceNames.Length; i++)
                {
                    AddSaveValue(values, "SectResources", $"{forceName} {SectResourceNames[i]}", $"Forces[{forceId}].resourceStore[{i}]");
                    AddSaveValue(values, "SectResources", $"{forceName} {SectResourceNames[i]} 上限Max", $"Forces[{forceId}].resourceStoreMax[{i}]");
                }
                AddSaveValue(values, "SectResources", $"{forceName} 门派金库 ForceMoney", $"Forces[{forceId}].forceStorage.money");
                AddSaveValue(values, "SectResources", $"{forceName} 总薪俸 TotalSalary", $"Forces[{forceId}].totalSalary");
                AddSaveValue(values, "SectResources", $"{forceName} 总人口 TotalPopulation", $"Forces[{forceId}].totalPopulation");
                AddSaveValue(values, "SectResources", $"{forceName} 威望 ForceLv", $"Forces[{forceId}].forceLv");
            }

            // World time
            AddSaveValue(values, "World", "年 Year", "worldTime.year");
            AddSaveValue(values, "World", "月 Month", "worldTime.month");
            AddSaveValue(values, "World", "日 Day", "worldTime.day");
            AddSaveValue(values, "World", "游戏难度 Difficulty", "gameDifficulty");
        }

        return values;
    }

    private void AddSpeData(List<EditableValue> values, string category, string displayName, string code)
    {
        // Read from baseAddData.heroSpeAddData (base values the player has)
        var basePath = $"[0].baseAddData.heroSpeAddData.{code}";
        var totalPath = $"[0].totalAddData.heroSpeAddData.{code}";
        var baseToken = HeroArray?.SelectToken(basePath);
        var totalToken = HeroArray?.SelectToken(totalPath);

        // Show total as reference, edit base
        var baseVal = baseToken != null
            ? (baseToken.Type == JTokenType.Float ? ((double)baseToken).ToString("G") : baseToken.ToString())
            : "0";
        var totalVal = totalToken != null
            ? (totalToken.Type == JTokenType.Float ? ((double)totalToken).ToString("G") : totalToken.ToString())
            : "0";

        values.Add(new EditableValue
        {
            Key = $"SpeData:{code}",
            DisplayName = $"{displayName} (total:{totalVal})",
            JsonPath = $"SpeData:{code}",
            Category = category,
            OriginalValue = baseVal,
            Value = baseVal
        });
    }

    private void AddSaveValue(List<EditableValue> values, string category, string displayName, string jsonPath)
    {
        if (!_files.TryGetValue("Save", out var saveToken)) return;
        var token = saveToken.SelectToken(jsonPath);
        if (token == null) return;

        var strVal = token.Type == JTokenType.Float
            ? ((double)token).ToString("G")
            : token.ToString();

        values.Add(new EditableValue
        {
            Key = "Save:" + jsonPath,
            DisplayName = displayName,
            JsonPath = "Save:" + jsonPath,
            Category = category,
            OriginalValue = strVal,
            Value = strVal
        });
    }

    private void AddValue(List<EditableValue> values, string category, string displayName, string jsonPath)
    {
        var token = HeroArray?.SelectToken(jsonPath);
        if (token == null) return;

        var strVal = token.Type == JTokenType.Float
            ? ((double)token).ToString("G")
            : token.ToString();

        values.Add(new EditableValue
        {
            Key = jsonPath,
            DisplayName = displayName,
            JsonPath = jsonPath,
            Category = category,
            OriginalValue = strVal,
            Value = strVal
        });
    }

    /// <summary>
    /// Get a value using JSON path. Paths prefixed with "Save:" read from the Save file.
    /// </summary>
    public string? GetValue(string jsonPath)
    {
        var (source, path) = ResolvePath(jsonPath);
        var token = source?.SelectToken(path);
        return token?.ToString();
    }

    /// <summary>
    /// Set a value using JSON path.
    /// </summary>
    public bool SetValue(string jsonPath, string value)
    {
        // Special handling for SpeData — may need to create the key
        if (jsonPath.StartsWith("SpeData:"))
            return SetSpeDataValue(jsonPath.Substring(8), value);

        var (source, path) = ResolvePath(jsonPath);
        var token = source?.SelectToken(path);
        if (token == null) return false;

        switch (token.Type)
        {
            case JTokenType.Integer:
                if (long.TryParse(value, out var longVal))
                    token.Replace(new JValue(longVal));
                else return false;
                break;
            case JTokenType.Float:
                if (double.TryParse(value, out var dblVal))
                    token.Replace(new JValue(dblVal));
                else return false;
                break;
            case JTokenType.String:
                token.Replace(new JValue(value));
                break;
            case JTokenType.Boolean:
                if (bool.TryParse(value, out var boolVal))
                    token.Replace(new JValue(boolVal));
                else return false;
                break;
            default:
                token.Replace(new JValue(value));
                break;
        }

        return true;
    }

    /// <summary>
    /// Save all modified files back to disk. Creates .bak backups.
    /// </summary>
    public async Task<bool> Save()
    {
        try
        {
            foreach (var (name, token) in _files)
            {
                if (!_filePaths.TryGetValue(name, out var filePath)) continue;

                // Create backup
                var backupPath = filePath + ".bak";
                if (!File.Exists(backupPath))
                    File.Copy(filePath, backupPath);

                var json = token.ToString(Formatting.None); // Keep compact like original
                await File.WriteAllTextAsync(filePath, json);
            }
            return true;
        }
        catch
        {
            return false;
        }
    }

    private (JToken? source, string path) ResolvePath(string jsonPath)
    {
        if (jsonPath.StartsWith("Save:"))
        {
            _files.TryGetValue("Save", out var saveToken);
            return (saveToken, jsonPath.Substring(5));
        }
        if (jsonPath.StartsWith("SpeData:"))
        {
            var code = jsonPath.Substring(8);
            return (HeroArray, $"[0].baseAddData.heroSpeAddData.{code}");
        }
        return (HeroArray, jsonPath);
    }

    /// <summary>
    /// Set a SpeData value, creating the key in heroSpeAddData if it doesn't exist.
    /// </summary>
    private bool SetSpeDataValue(string code, string value)
    {
        if (HeroArray == null || !double.TryParse(value, out var dblVal)) return false;

        var baseData = HeroArray.SelectToken("[0].baseAddData.heroSpeAddData") as JObject;
        var totalData = HeroArray.SelectToken("[0].totalAddData.heroSpeAddData") as JObject;

        if (baseData == null) return false;

        // Set or create in baseAddData
        baseData[code] = dblVal;

        // Also create in totalAddData if missing (game recalculates total on load)
        if (totalData != null && totalData[code] == null)
            totalData[code] = dblVal;

        return true;
    }

    /// <summary>
    /// Increase favor by <paramref name="increment"/> for all met NPCs (favor &gt; -999999), capped at <paramref name="cap"/>.
    /// Skips index 0 (player).
    /// </summary>
    public int IncreaseAllNpcFavor(double increment, double cap)
    {
        if (HeroArray is not JArray arr) return 0;
        int changed = 0;
        for (int i = 1; i < arr.Count; i++)
        {
            if (arr[i] is not JObject hero) continue;
            var favorToken = hero["favor"];
            if (favorToken == null) continue;
            var favor = favorToken.Value<double>();
            if (favor <= -999999) continue; // Not met
            if (favor >= cap) continue;
            hero["favor"] = new JValue(Math.Min(favor + increment, cap));
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Set favor to <paramref name="cap"/> for all met NPCs (favor &gt; -999999).
    /// Skips index 0 (player).
    /// </summary>
    public int MaxAllNpcFavor(double cap)
    {
        if (HeroArray is not JArray arr) return 0;
        int changed = 0;
        for (int i = 1; i < arr.Count; i++)
        {
            if (arr[i] is not JObject hero) continue;
            var favorToken = hero["favor"];
            if (favorToken == null) continue;
            var favor = favorToken.Value<double>();
            if (favor <= -999999) continue; // Not met
            if (favor >= cap) continue;
            hero["favor"] = new JValue(cap);
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Multiply bookExp by <paramref name="multiplier"/> for all kungfu skills that have bookExp &gt; 0.
    /// Skips skills already at cap (bookExp &gt;= maxPracticeExp).
    /// </summary>
    public int MultiplyBookExp(double multiplier)
    {
        if (HeroArray?.SelectToken("[0].kungfuSkills") is not JArray kungfuArr) return 0;

        // Build skillID -> maxPracticeExp map
        var capMap = new Dictionary<int, double>();
        if (HeroArray?.SelectToken("[0].skillMaxPracticeExpData") is JArray practiceArr)
        {
            foreach (var p in practiceArr)
            {
                var sid = p["skillID"]?.Value<int>() ?? -1;
                var mpe = p["maxPracticeExp"]?.Value<double>() ?? 0;
                if (sid >= 0 && mpe > 0)
                    capMap[sid] = mpe;
            }
        }

        int changed = 0;
        for (int i = 0; i < kungfuArr.Count; i++)
        {
            var skill = kungfuArr[i];
            var bookExp = skill["bookExp"]?.Value<double>() ?? 0;
            if (bookExp <= 0) continue;

            var skillId = skill["skillID"]?.Value<int>() ?? -1;
            if (capMap.TryGetValue(skillId, out var cap) && bookExp >= cap)
                continue; // Already at cap

            var newVal = bookExp * multiplier;
            if (capMap.TryGetValue(skillId, out var maxExp) && maxExp > 0)
                newVal = Math.Min(newVal, maxExp);

            skill["bookExp"] = new JValue(newVal);
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Add <paramref name="increment"/> to maxPracticeExp for all skills in skillMaxPracticeExpData.
    /// </summary>
    public int IncreaseMaxPracticeExp(double increment)
    {
        if (HeroArray?.SelectToken("[0].skillMaxPracticeExpData") is not JArray practiceArr) return 0;

        int changed = 0;
        for (int i = 0; i < practiceArr.Count; i++)
        {
            var token = practiceArr[i]["maxPracticeExp"];
            if (token == null) continue;
            var cur = token.Value<double>();
            practiceArr[i]["maxPracticeExp"] = new JValue(cur + increment);
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Add <paramref name="increment"/> to fightExp for all kungfu skills.
    /// </summary>
    public int IncreaseFightExp(double increment)
    {
        if (HeroArray?.SelectToken("[0].kungfuSkills") is not JArray kungfuArr) return 0;

        int changed = 0;
        for (int i = 0; i < kungfuArr.Count; i++)
        {
            var token = kungfuArr[i]["fightExp"];
            if (token == null) continue;
            var cur = token.Value<double>();
            kungfuArr[i]["fightExp"] = new JValue(cur + increment);
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Add <paramref name="increment"/> to BOTH fightExp and bookExp for all kungfu skills.
    /// bookExp is capped at the per-skill maxPracticeExp from skillMaxPracticeExpData.
    /// Represents 武学经验 — the combined martial-arts experience pool.
    /// </summary>
    public int IncreaseAllKungfuExp(double increment)
    {
        if (HeroArray?.SelectToken("[0].kungfuSkills") is not JArray kungfuArr) return 0;

        var capMap = new Dictionary<int, double>();
        if (HeroArray?.SelectToken("[0].skillMaxPracticeExpData") is JArray practiceArr)
        {
            foreach (var p in practiceArr)
            {
                var sid = p["skillID"]?.Value<int>() ?? -1;
                var mpe = p["maxPracticeExp"]?.Value<double>() ?? 0;
                if (sid >= 0 && mpe > 0)
                    capMap[sid] = mpe;
            }
        }

        int changed = 0;
        for (int i = 0; i < kungfuArr.Count; i++)
        {
            var skill = kungfuArr[i];
            var skillId = skill["skillID"]?.Value<int>() ?? -1;
            bool touched = false;

            var fightToken = skill["fightExp"];
            if (fightToken != null)
            {
                var cur = fightToken.Value<double>();
                skill["fightExp"] = new JValue(cur + increment);
                touched = true;
            }

            var bookToken = skill["bookExp"];
            if (bookToken != null)
            {
                var cur = bookToken.Value<double>();
                var newVal = cur + increment;
                if (capMap.TryGetValue(skillId, out var cap) && cap > 0)
                    newVal = Math.Min(newVal, cap);
                skill["bookExp"] = new JValue(newVal);
                touched = true;
            }

            if (touched) changed++;
        }
        return changed;
    }

    /// <summary>
    /// Get current talent count and add more talent slots to heroTagData.
    /// Uses tagID=0 as placeholder (user can edit in raw JSON).
    /// Returns (oldCount, newCount).
    /// </summary>
    public (int oldCount, int newCount) AddTalentSlots(int slotsToAdd, int tagId)
    {
        if (HeroArray?.SelectToken("[0].heroTagData") is not JArray tagArr) return (0, 0);
        int oldCount = tagArr.Count;
        for (int i = 0; i < slotsToAdd; i++)
        {
            tagArr.Add(JObject.FromObject(new
            {
                tagID = tagId,
                leftTime = -1.0,
                sourceHero = (object?)null
            }));
        }
        return (oldCount, tagArr.Count);
    }

    public int GetTalentCount()
    {
        return HeroArray?.SelectToken("[0].heroTagData") is JArray arr ? arr.Count : 0;
    }

    /// <summary>
    /// Set hp/power/mana to their respective max and zero out external/internal/poison injuries.
    /// Returns the number of fields successfully written.
    /// </summary>
    public int HealFull()
    {
        if (HeroArray?[0] is not JObject hero) return 0;

        int written = 0;
        var pairs = new (string cur, string max)[]
        {
            ("hp", "maxhp"),
            ("power", "maxPower"),
            ("mana", "maxMana"),
        };
        foreach (var (cur, max) in pairs)
        {
            var maxToken = hero[max];
            if (maxToken == null) continue;
            hero[cur] = maxToken.DeepClone();
            written++;
        }

        foreach (var inj in new[] { "externalInjury", "internalInjury", "poisonInjury" })
        {
            if (hero[inj] == null) continue;
            hero[inj] = 0;
            written++;
        }
        return written;
    }

    /// <summary>
    /// Set every learned kungfu's lv to <paramref name="level"/>. Returns count modified.
    /// </summary>
    public int SetAllKungfuLevels(int level)
    {
        if (HeroArray?.SelectToken("[0].kungfuSkills") is not JArray arr) return 0;
        int changed = 0;
        for (int i = 0; i < arr.Count; i++)
        {
            if (arr[i] is not JObject kf) continue;
            if (kf["lv"] == null) continue;
            kf["lv"] = level;
            changed++;
        }
        return changed;
    }

    /// <summary>
    /// Fill the player's sect resource store to its cap. Returns (filledCount, sectName).
    /// Empty sectName means the player has no sect (belongForceID < 0).
    /// </summary>
    public (int filled, string sectName) MaxSectResources()
    {
        if (!_files.TryGetValue("Save", out var saveToken)) return (0, "");
        var forceId = PlayerHero?["belongForceID"]?.Value<int>() ?? -1;
        if (forceId < 0) return (0, "");

        var force = saveToken.SelectToken($"Forces[{forceId}]");
        if (force == null) return (0, "");
        var name = force["forceName"]?.ToString() ?? "Sect";

        if (force["resourceStore"] is not JArray store) return (0, name);
        if (force["resourceStoreMax"] is not JArray max) return (0, name);

        int filled = 0;
        int n = Math.Min(store.Count, max.Count);
        for (int i = 0; i < n; i++)
        {
            var maxVal = max[i].Value<double>();
            var curVal = store[i].Value<double>();
            if (curVal < maxVal)
            {
                store[i] = new JValue(maxVal);
                filled++;
            }
        }
        return (filled, name);
    }

    /// <summary>
    /// Remove the first heroTagData entry whose tagID matches.
    /// Refunds 1 talent point on success. Returns (removed, newCount, refundedTo).
    /// </summary>
    public (bool removed, int newCount, int refundedTo) RemoveTalentByTagId(int tagId)
    {
        if (HeroArray?.SelectToken("[0].heroTagData") is not JArray tagArr) return (false, 0, 0);
        if (HeroArray?[0] is not JObject heroObj) return (false, tagArr.Count, 0);

        for (int i = 0; i < tagArr.Count; i++)
        {
            var entryId = tagArr[i]["tagID"]?.Value<int>() ?? -1;
            if (entryId != tagId) continue;

            tagArr.RemoveAt(i);
            var curPoint = heroObj["heroTagPoint"]?.Value<int>() ?? 0;
            var newPoint = curPoint + 1;
            heroObj["heroTagPoint"] = newPoint;
            return (true, tagArr.Count, newPoint);
        }
        return (false, tagArr.Count, heroObj["heroTagPoint"]?.Value<int>() ?? 0);
    }

    /// <summary>
    /// Remove every heroTagData entry that looks like a player-chosen talent
    /// (leftTime == -1 AND sourceHero == null). Refunds 1 point per removal so
    /// buffs/debuffs/innate traits with a duration or a source hero are preserved.
    /// Returns (removedCount, refundedTo).
    /// </summary>
    public (int removed, int refundedTo) ResetChosenTalents()
    {
        if (HeroArray?.SelectToken("[0].heroTagData") is not JArray tagArr) return (0, 0);
        if (HeroArray?[0] is not JObject heroObj) return (0, 0);

        int removed = 0;
        for (int i = tagArr.Count - 1; i >= 0; i--)
        {
            var entry = tagArr[i];
            var leftTime = entry["leftTime"]?.Value<double>() ?? 0;
            var sourceHero = entry["sourceHero"];
            bool isChosen = leftTime == -1.0 && (sourceHero == null || sourceHero.Type == JTokenType.Null);

            if (isChosen)
            {
                tagArr.RemoveAt(i);
                removed++;
            }
        }

        var curPoint = heroObj["heroTagPoint"]?.Value<int>() ?? 0;
        var newPoint = curPoint + removed;
        heroObj["heroTagPoint"] = newPoint;
        return (removed, newPoint);
    }

    public List<string> GetLoadedFileNames() => _files.Keys.ToList();

    public string? GetRawJson(string fileName)
    {
        return _files.TryGetValue(fileName, out var token)
            ? token.ToString(Formatting.Indented)
            : null;
    }

    public async Task<bool> SetRawJsonAndSave(string fileName, string json, string slotPath)
    {
        try
        {
            var parsed = JToken.Parse(json);

            if (!_filePaths.TryGetValue(fileName, out var filePath))
                filePath = Path.Combine(slotPath, fileName);

            // Backup
            if (File.Exists(filePath))
            {
                var backupPath = filePath + ".bak";
                if (!File.Exists(backupPath))
                    File.Copy(filePath, backupPath);
            }

            _files[fileName] = parsed;
            if (fileName == "Hero")
            {
                HeroArray = parsed;
                if (parsed is JArray arr && arr.Count > 0)
                    PlayerHero = arr[0];
            }

            await File.WriteAllTextAsync(filePath, parsed.ToString(Formatting.None));
            return true;
        }
        catch
        {
            return false;
        }
    }
}
