namespace LongYinEditor.Models;

public static class GameConstants
{
    public const string ProcessName = "LongYinLiZhiZhuan";
    public const string SaveRelativePath = @"LongYinLiZhiZhuan_Data\Save";
    public const string HeroFileName = "Hero";

    // Display names for character base stats (属性)
    public static readonly Dictionary<string, string> BaseStats = new()
    {
        ["strength"] = "力道 (Strength)",
        ["dexterity"] = "灵巧 (Dexterity)",
        ["intelligence"] = "智力 (Intelligence)",
        ["willpower"] = "意志 (Willpower)",
        ["constitution"] = "体质 (Constitution)",
    };

    // Combat skills (武学)
    public static readonly Dictionary<string, string> CombatSkills = new()
    {
        ["innerArts"] = "内功 (Internal Arts)",
        ["lightness"] = "轻功 (Lightness)",
        ["specialTech"] = "绝技 (Special Tech)",
        ["fistPalm"] = "拳掌 (Fist/Palm)",
        ["sword"] = "剑法 (Sword)",
        ["saber"] = "刀法 (Saber)",
        ["polearm"] = "长兵 (Polearm)",
        ["hiddenWeapon"] = "奇门 (Hidden Weapons)",
        ["archery"] = "射术 (Archery)",
    };

    // Life skills (技艺)
    public static readonly Dictionary<string, string> LifeSkills = new()
    {
        ["medicine"] = "医术 (Medicine)",
        ["poison"] = "毒术 (Poison)",
        ["knowledge"] = "学识 (Knowledge)",
        ["eloquence"] = "口才 (Eloquence)",
        ["logging"] = "采伐 (Logging)",
        ["botany"] = "木植 (Botany)",
        ["forging"] = "锻造 (Forging)",
        ["alchemy"] = "炼药 (Alchemy)",
        ["cooking"] = "烹饪 (Cooking)",
    };

    // Sect resources (门派资源)
    public static readonly Dictionary<string, string> SectResources = new()
    {
        ["sectPrestige"] = "门派威望 (Sect Prestige)",
        ["sectMoney"] = "门派金钱 (Sect Money)",
        ["sectFood"] = "门派粮食 (Sect Food)",
        ["sectWood"] = "门派木料 (Sect Wood)",
        ["sectOre"] = "门派矿石 (Sect Ore)",
        ["sectHerbs"] = "门派药材 (Sect Herbs)",
    };
}
