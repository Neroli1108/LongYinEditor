# LongYinEditor / 龙胤立志传编辑器

[English](#english) | [中文](#中文)

---

## English

A save file and Steam-achievement editor for **龙胤立志传 (Long Yin Li Zhi Zhuan)**, built with WPF (.NET 8, x64).

### Features

#### Save File Editor
- **Auto-detect** game installation via Steam registry, library folders, and common drive scans
- **Structured value grid** with localized categories: Currency, Vitals, Attributes, Combat Skills, Life Skills, Kungfu Skills, EXP Rates, Battle Bonuses, Potentials, Fame, Talents, Contributions, Sect Resources, World, Character Info
- **Show All Fields** toggle — flips the grid into a full tree-walk view with every scalar leaf in the player's hero JSON, dynamically populating the category dropdown from the discovered top-level keys (`itemListData`, `kungfuSkills`, `baseAddData`, …)
- **Save slot dropdown** sorts by most recent data-file write time (not folder mtime, which the game leaves stale) and marks the latest with ★
- **Raw JSON editor** auto-refreshes after every quick-action so you see the change reflected in both panes
- **Automatic `.bak` backups** before each save

#### Quick Actions (grouped panels)
- **Stats & Combat** — Max Attri → 120 · Attributes +20 · Combat Cap → 120 · Combat Skills +20 · Life Cap → 120 · Life Skills +20 · **Heal Full** (HP/Power/Mana → max + clear injuries) · **Max Potentials** (14 codes → 999)
- **Experience** — EXP ×10 · BookExp ×5 · PracticeExp +1000 · FightExp +1000 · **Kungfu EXP +5000** (fightExp + bookExp) · **Max Kungfu Lv** (lv = 10 on every learned kungfu)
- **Wealth & Carry** — Money +10 000 · Money +100 k · MaxWeight +1000 · **Sect Resources Max** (fills `resourceStore[i]` to `resourceStoreMax[i]` for your sect)
- **Talents** — Talent +10 · Talent Slot +1 · Remove Talent (by tagID) · Reset Talents (clears `leftTime == -1 && sourceHero == null` entries and refunds points)
- **Social & Steam** — NPC Favor +10 · NPC Favor → Max · Fame +1000 · **Unlock Steam Achievements** (all 40 achievements via Steamworks API)

#### Language Support
- English / 中文 toggle in the title bar
- All UI text, buttons, status messages, and dialogs are bilingual

### Requirements

- Windows 10/11 (x64)
- .NET 8.0 Desktop Runtime
- Steam client running and ownership of 龙胤立志传 (only required for the Steam achievement button)

### Setup

The Steamworks redistributable (`steam_api64.dll`) is **not committed** to the repo — its license restricts redistribution. Copy it from your local game install before building:

```text
D:\Steam\steamapps\common\LongYinLiZhiZhuan\LongYinLiZhiZhuan_Data\Plugins\x86_64\steam_api64.dll
```

Drop it into the project root (next to `LongYinEditor.csproj`). The csproj has a `Content` entry that copies it (and `steam_appid.txt`) to the build output automatically.

### Build & Run

```bash
dotnet build LongYinEditor.csproj
dotnet run  --project LongYinEditor.csproj
```

### Usage

1. Launch the editor
2. **Auto Detect** or **Browse** to locate your save folder
3. Pick a save slot (★ marks the most recently written) → **Load**
4. Edit fields in the grid, click any quick-action button, or paste JSON in the right pane
5. **Save Changes** — a `.bak` is created on the first save of each file

### Project Structure

```
LongYinEditor/
├── Models/                       # EditableValue, SaveSlotInfo, GameConstants
├── Services/                     # Save IO, locator, i18n, Steam achievements
│   ├── SaveFileService.cs
│   ├── GameLocatorService.cs
│   ├── LanguageService.cs
│   └── SteamAchievementService.cs
├── Views/SaveEditorView.xaml(.cs) # Main editor surface
├── ViewModels/                   # MVVM base
├── Converters/                   # BoolToVisibility etc.
├── MainWindow.xaml               # Shell + title bar lang toggle
├── App.xaml                      # Dark theme resources
├── steam_appid.txt               # Steam app ID (3202030)
└── steam_api64.dll               # gitignored — copy from game install
```

---

## 中文

**龙胤立志传** 存档与 Steam 成就编辑器，基于 WPF (.NET 8, x64) 开发。

### 功能特性

#### 存档编辑器
- **自动检测** 游戏安装路径（Steam 注册表、库文件夹、常见盘符扫描）
- **结构化数值表**，分类本地化：货币、生命值、属性、武学、技艺、武功、经验倍率、战斗加成、潜力、名声、天赋、贡献、门派资源、世界、角色信息
- **显示全部字段** 开关 — 切换到全字段视图，递归列出玩家角色 JSON 中的每个标量叶节点；分类下拉根据观察到的顶层键（`itemListData`、`kungfuSkills`、`baseAddData` 等）动态填充
- **存档槽位** 按数据文件最近写入时间排序（而非游戏不会更新的文件夹 mtime），最新槽位加 ★ 标记
- **原始 JSON 编辑器** 在每次快捷操作后自动刷新，使两个面板始终一致
- **自动 `.bak` 备份**：每次保存前对原文件创建备份

#### 快捷操作（分组折叠）
- **属性与武学** — 属性上限 → 120 · 属性 +20 · 武学上限 → 120 · 武学 +20 · 技艺上限 → 120 · 技艺 +20 · **回满状态**（HP/体力/内力满 + 清除外伤/内伤/中毒）· **潜力满级**（14 项潜力 → 999）
- **经验** — 经验倍率 ×10 · 秘籍经验 ×5 · 修炼经验 +1000 · 实战经验 +1000 · **武学经验 +5000**（fightExp + bookExp）· **武功满级**（已学武功 lv = 10）
- **金钱与负重** — 银两 +10 000 · 金钱 +100 k · 负重 +1000 · **门派资源回满**（按 `resourceStoreMax[i]` 填满 `resourceStore[i]`）
- **天赋** — 天赋点 +10 · 天赋槽位 +1 · 取消天赋（按 tagID）· 重置天赋（清除 `leftTime == -1 且 sourceHero == null` 的条目并退还天赋点）
- **社交与 Steam** — NPC 好感 +10 · NPC 好感 → 满 · 声望 +1000 · **解锁全部成就**（通过 Steamworks API 一键解锁全部 40 个成就）

#### 语言支持
- 标题栏一键切换中英文
- 全部界面、按钮、状态、对话框均已双语化

### 系统要求

- Windows 10/11（x64）
- .NET 8.0 桌面运行时
- 解锁 Steam 成就时需要：Steam 客户端正在运行，且账号拥有《龙胤立志传》

### 部署准备

Steamworks SDK 的 `steam_api64.dll` **未** 包含在仓库中（其许可协议限制再分发）。请在编译前从本地游戏安装目录复制到项目根目录：

```text
D:\Steam\steamapps\common\LongYinLiZhiZhuan\LongYinLiZhiZhuan_Data\Plugins\x86_64\steam_api64.dll
```

放到 `LongYinEditor.csproj` 同级目录即可，csproj 内的 `Content` 配置会在构建时把它（和 `steam_appid.txt`）自动复制到输出目录。

### 编译与运行

```bash
dotnet build LongYinEditor.csproj
dotnet run  --project LongYinEditor.csproj
```

### 使用步骤

1. 启动编辑器
2. 点击 **自动检测** 或 **浏览** 定位存档目录
3. 选择存档槽位（★ 表示最新）→ **加载**
4. 在数值表中编辑、点击快捷按钮、或在右侧粘贴 JSON
5. **保存修改** — 文件首次被改动时会自动写入 `.bak` 备份

### 项目结构

```
LongYinEditor/
├── Models/                       # EditableValue、SaveSlotInfo、GameConstants
├── Services/                     # 存档 IO、路径定位、本地化、Steam 成就
│   ├── SaveFileService.cs
│   ├── GameLocatorService.cs
│   ├── LanguageService.cs
│   └── SteamAchievementService.cs
├── Views/SaveEditorView.xaml(.cs) # 主编辑界面
├── ViewModels/                   # MVVM 基类
├── Converters/                   # 值转换器
├── MainWindow.xaml               # 外壳 + 中英切换
├── App.xaml                      # 暗色主题资源
├── steam_appid.txt               # Steam 应用 ID（3202030）
└── steam_api64.dll               # 已 gitignore — 需自行从游戏目录复制
```

---

## License

MIT. The Steamworks redistributable shipped *outside* this repository remains under Valve's Steamworks SDK Agreement.
