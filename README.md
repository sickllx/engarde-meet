# Engarde Tournament Management

Engarde 击剑赛事编排

面向中文版 Windows Engarde 的 Agent Skill，覆盖击剑赛事的建赛、名单导入、赛制设置、小组编排、分组 PDF 导出、比分登记和最终排名。

An Agent Skill for running fencing tournaments in the Chinese Windows edition of Engarde. Create events, import athlete entries, configure competition rules, draw pools, export combined pool lists to PDF, enter bout scores from photos, and view final rankings. Includes a portable Windows launcher that helps desktop automation tools recognize windows and dialogs in older Engarde versions.

## 能做什么

- 从报名表筛出个人赛组别，按 Engarde 的文本格式导入姓名和代表单位。
- 按赛事规程设置小组轮数、每组人数、晋级人数和淘汰赛剑数。
- 通过 pdfFactory Pro 将多个个人赛组别的小组名单合并保存为 `个人分组.pdf`。
- 按纸质成绩表的照片登记小组赛和淘汰赛比分，核对选手、对阵与晋级结果。看不清的比分交由赛事负责人确认。

## 使用方式

让支持 Agent Skills 的 Agent 加载本仓库的 [SKILL.md](SKILL.md) 后，提供报名表、比赛信息或成绩表照片，并说明要处理的组别和做到哪一步。

> 用 `$engarde-meet` 处理这份报名表，只建 U12 男子花剑个人赛。赛事名称和日期见附件，做到小组分组。

> 用 `$engarde-meet` 打开已经分好组的个人赛存档，把指定的几个组别合并导出为个人分组.pdf。

直接操作软件需要 Windows、中文版 Engarde，以及能够读取附件和操作 Windows 窗口的 Agent。按本流程合并分组报表还需要安装 pdfFactory Pro。赛事目录和具体赛制由赛事负责人提供。

## 旧版窗口兼容启动器

如果桌面工具看得到旧版 Engarde 的画面，却选不中主窗口或弹窗，可以使用 [EngardeLauncher.exe](EngardeLauncher.exe)（Windows x64）。

1. 首次双击启动器时，选择电脑上已安装的 `Engarde.exe`。启动器会记住该路径，下次双击即可启动 Engarde。
2. 兼容面板默认最小化。让它在 Agent 操作期间继续运行。退出 Engarde 后，面板自动关闭。也可以打开面板，点「停止并还原」。
3. Engarde 移到新位置后，启动器会提示重新选择。需要主动更换已有路径时，先关闭兼容面板，再以 `EngardeLauncher.exe --choose` 启动。

启动器只调整本次运行中 Engarde 窗口的显示属性，操作仍由 Agent 的桌面工具完成。安装路径保存在本机的 `%LOCALAPPDATA%\EngardeMeet\engarde-path.txt`。仓库也附有 [EngardeLauncher.cs](EngardeLauncher.cs) 源码，可用 Windows .NET Framework C# 编译器自行构建。

在仓库目录打开 PowerShell 后执行：

```powershell
& "$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe" /nologo /platform:x64 /target:winexe /reference:System.Windows.Forms.dll /reference:System.Drawing.dll /out:EngardeLauncher.exe EngardeLauncher.cs
```

## 验证范围

已在 Engarde 8.16 上实测窗口兼容、个人赛建赛、名单导入、小组分组，以及通过 pdfFactory Pro 9 将两个组别报表合并为 PDF。可移植启动器已编译并检查启动逻辑，首次选择安装位置的界面和其他版本的窗口兼容性仍待实测。手写比分录入和完整团体赛流程也仍待实测。
