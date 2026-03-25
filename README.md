# LongYinEditor / 龙胤立志传编辑器

[English](#english) | [中文](#中文)

---

## English

A save file & memory editor for **龙胤立志传 (Long Yin Li Zhi Zhuan)**, built with WPF (.NET 8).

### Features

#### Save File Editor
- **Auto-detect** game installation via Steam registry, library folders, and common paths
- **Structured editor** with categorized fields: Currency, Vitals, Attributes, Combat Skills, Life Skills, Kung Fu Skills, EXP Rates, Battle Bonuses, Potentials, Fame, Talents, Contributions, Sect Resources, World, and Character Info
- **Quick action buttons**:
  - Max Attri → 120 / Attributes +20
  - Combat Cap → 120 / Combat Skills +20
  - Life Cap → 120 / Life Skills +20
  - Talent +10 / EXP ×10
  - Money +10000
  - NPC Favor +10 / NPC Favor → Max
- **Raw JSON editor** for advanced manual editing
- **Automatic backups** (.bak) before saving

#### Memory Editor
- Attach to running game process
- Scan for Int32 / Float values in memory
- Refine scan results with subsequent scans
- Manual hex address entry
- Value locking (freeze values in real-time)
- Write values directly to game memory

#### Language Support
- English / Chinese toggle button in the title bar
- All UI text, buttons, status messages, and dialogs are fully translated

### Requirements

- Windows 10/11
- .NET 8.0 Runtime (Windows Desktop)

### Build

```bash
dotnet build
```

### Usage

1. Launch the editor
2. Click **Auto Detect** or **Browse** to locate your game save files
3. Select a save slot and click **Load**
4. Edit values in the structured editor or use quick action buttons
5. Click **Save Changes** (a .bak backup is created automatically)

### Project Structure

```
LongYinEditor/
├── Models/           # Data models (EditableValue, MemoryEntry, SaveSlotInfo)
├── Services/         # Core logic (SaveFileService, MemoryEditorService, GameLocatorService, LanguageService)
├── Views/            # WPF views (SaveEditorView, MemoryEditorView)
├── ViewModels/       # MVVM base classes
├── Converters/       # WPF value converters
├── MainWindow.xaml   # Main application window
└── App.xaml          # Application resources & dark theme
```

---

## 中文

**龙胤立志传** 存档与内存编辑器，基于 WPF (.NET 8) 开发。

### 功能特性

#### 存档编辑器
- **自动检测** 游戏安装路径（通过 Steam 注册表、库文件夹及常见路径）
- **结构化编辑器** 支持分类字段：货币、生命值、属性、武学、技艺、武功、经验倍率、战斗加成、潜力、名声、天赋、贡献、门派资源、世界、角色信息
- **快捷操作按钮**：
  - 属性上限 → 120 / 属性 +20
  - 武学上限 → 120 / 武学 +20
  - 技艺上限 → 120 / 技艺 +20
  - 天赋点 +10 / 经验倍率 ×10
  - 银两 +10000
  - NPC好感 +10 / NPC好感 → 满
- **原始 JSON 编辑器** 用于高级手动编辑
- **自动备份**（.bak），保存前自动创建

#### 内存编辑器
- 连接运行中的游戏进程
- 扫描内存中的 Int32 / Float 数值
- 多次扫描逐步精确定位
- 手动输入十六进制地址
- 数值锁定（实时冻结数值）
- 直接写入游戏内存

#### 语言支持
- 标题栏中英文切换按钮
- 所有界面文字、按钮、状态信息和对话框均已完整翻译

### 系统要求

- Windows 10/11
- .NET 8.0 运行时（Windows Desktop）

### 编译

```bash
dotnet build
```

### 使用方法

1. 启动编辑器
2. 点击 **自动检测** 或 **浏览** 定位游戏存档文件
3. 选择存档槽位并点击 **加载**
4. 在结构化编辑器中修改数值，或使用快捷操作按钮
5. 点击 **保存修改**（自动创建 .bak 备份）

### 项目结构

```
LongYinEditor/
├── Models/           # 数据模型（EditableValue, MemoryEntry, SaveSlotInfo）
├── Services/         # 核心逻辑（SaveFileService, MemoryEditorService, GameLocatorService, LanguageService）
├── Views/            # WPF 视图（SaveEditorView, MemoryEditorView）
├── ViewModels/       # MVVM 基类
├── Converters/       # WPF 值转换器
├── MainWindow.xaml   # 主窗口
└── App.xaml          # 应用资源与暗色主题
```

---

## License

MIT
