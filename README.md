# 游匣 · YouXia

一款免安装的 Windows 本地游戏启动器。把散落在同一个盘里的游戏收进一张列表，按类型和标签筛选，双击即可启动。

**[下载 Windows 免安装版](https://github.com/MAKIrbq/YouXia/releases/latest/download/YouXia-Windows.zip)** · [版本说明与 SHA-256](https://github.com/MAKIrbq/YouXia/releases/latest) · [反馈问题](https://github.com/MAKIrbq/YouXia/issues)

![游匣游戏库界面。左侧按分类和标签筛选，右侧可收藏、编辑或启动游戏。图中均为模拟数据。](docs/preview.png)

## 第一次使用

1. 下载并解压 `YouXia-Windows.zip`，将 `YouXia.exe` 放到游戏所在的本地磁盘。例如，游戏在 `D:\Games` 时，可以将程序放在 `D:\Tools\YouXia.exe`。
2. 双击运行。游匣首次启动时会**扫描程序所在的整个盘**，跳过系统、隐藏、链接和部分资源目录。文件较多时，首次扫描可能需要一点时间。
3. 在列表里双击启动游戏。找不到游戏时，点击右上角的「添加」手动选择 EXE。以后装了新游戏，按 **F5** 刷新。

建议每款游戏单独放在一个文件夹内。游匣会优先识别 `游戏`、`Games`、`steamapps\common` 等目录中的程序，并尝试根据引擎文件识别其他目录中的游戏。请先核对启动路径，只运行自己信任的程序。

## 整理游戏库

| 想做什么 | 操作 |
| --- | --- |
| 找一款还没玩的 RPG | 左侧依次选「RPG」和「待玩」，或搜索 `RPG 待玩` |
| 修正自动分类 | 点击彩色分类，勾选一种或多种类型。手动修改会在刷新后保留 |
| 批量标记已通关 | 点击「批量分类」，选中多款游戏，再点「编辑所选」。横线表示只有部分游戏带有该标记 |
| 选择不同的启动程序 | 点击铅笔图标，从同一目录的候选程序中选择，也可以顺便改名 |
| 暂时收起一个游戏 | 在编辑窗口勾选「隐藏此游戏」，需要时从「已隐藏」恢复。游戏文件会保留 |

**Ctrl + F** 聚焦搜索框，可以用空格组合游戏名、文件名、路径、分类和标签。**Enter** 启动选中项，**Esc** 依次退出多选、清空搜索、清除筛选。

## 本地数据与备份

游匣无需账号，游戏清单、收藏、分类、标签和最近启动时间都保存在本机。每个盘符对应一份游戏库，例如 D 盘的数据文件是 `%LOCALAPPDATA%\YouXiaGameMenu\library-D.xml`，上次保存的副本带有 `.bak` 后缀。

备份前请退出游匣。移动游戏目录或更换盘符后，原有条目可能无法自动匹配。提交问题时请遮挡私人路径，避免上传完整的游戏库文件。

## 从源码构建

使用 C# 和 WPF。已在 64 位 Windows 11、.NET Framework 4.8.1 环境下验证。构建需要 PowerShell 7 和 .NET Framework 自带的 C# 编译器，无需还原 NuGet 包。

```powershell
git clone https://github.com/MAKIrbq/YouXia.git
Set-Location YouXia
pwsh -NoProfile -File .\build.ps1
```

生成的单文件程序位于 `build\YouXia.exe`。在带桌面的 Windows 环境中运行以下命令，可同时构建并测试扫描、分类、持久化、启动和界面交互。

```powershell
pwsh -NoProfile -File .\build.ps1 -Test
```

测试只扫描 `build` 下生成的模拟目录，通过小型测试程序验证启动路径，并将界面预览保存到 `build\preview.png`。截图中的游戏名称和路径均为示例。
