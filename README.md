# r3ptili4n Launcher

面向《骑马与砍杀 2：霸主》的第三方启动器 / Mod 管理器（C# WinForms，.NET Framework 4.7.2，无需第三方运行库）。

> 编译版本可从 [Releases](../../releases) 下载，直接运行 `r3ptili4nLauncher.exe` 即可。

## 功能特性

- **Mod 库与版本隔离**：支持 `自动` / `传统模式` / `指定版本` 三种 Mod 库模式，自动扫描根 `Modules`、版本库 `Modules\<版本>` 与 Steam 创意工坊 Mod。
- **NTFS 目录联接部署**：版本库 Mod 通过 junction 暴露到根 `Modules`，同名真实 Mod 先暂存、游戏退出后自动清理并恢复；官方模块不会被覆盖。
- **智能排序**：按「置顶/框架前置 → 官方 → 已启用 → 已禁用」分组排序，Harmony、ButterLib、UIExtenderEx、MCM 等框架前置自动置顶；支持右键自定义置顶与拖拽排序。
- **依赖与冲突校验**：自动启用依赖、检测重复 ID、非法 XML、缺失/禁用依赖、缺失 DLL、Mod 不兼容及加载顺序环路，并提供诊断报告。
- **预设管理**：按游戏版本与 Mod 库作用域保存 / 载入 / 删除预设（XML）。
- **存档备份**：启动前一键备份存档为 zip，支持保留最近 N 份与恢复，内置备份管理器。
- **中文别名**：读取 Mod 内置本地化与本地词库，缺失时调用在线翻译补全中文别名，可手动修改。
- **命令行**：支持 `--list`、`--selftest`、`--selftest-links`、`--smoke`、`--launch [--dryrun]` 等模式，便于自检与脚本调用。

## 构建

需要 .NET SDK（本项目使用 `Microsoft.NETFramework.ReferenceAssemblies.net472` 引用程序集，首次构建会从 NuGet 缓存/源还原）。

```powershell
.\build.ps1
```

构建输出会覆盖 `r3ptili4nLauncher.exe`。

## Mod 版本隔离（重要变更）

启动器支持三种 Mod 库选择：

- `自动`：按游戏版本匹配 `Modules\<版本>`，匹配不到则回退传统模式。
- `传统模式`：只扫描根 `Modules` 和 Steam 创意工坊。
- `指定版本`：强制使用 `Modules\<版本>`，同时扫描根目录 Mod 和创意工坊。

> 版本库模式不再只扫描官方根模块和版本库：根 `Modules` 里的传统 Mod（包括社区 Mod）以及 Steam 创意工坊 Mod 也会作为可勾选项显示。版本库 Mod 通过 NTFS 目录联接（junction）部署，根目录/工坊 Mod 直接从原位置加载。
>
> 如果根目录/创意工坊 Mod 与版本库 Mod 的 ID 相同，列表会优先显示版本库版本，根目录同名版本不会重复显示；切回传统模式后仍会使用根目录版本。

版本库模式下，启动器为每个版本库 Mod 在根 `Modules\<Mod>` 创建 **NTFS 目录联接（junction）**，指向 `Modules\<版本>\<Mod>`：

- 游戏按原生方式读取根 `Modules`。
- 根目录原有的同名真实 Mod 会先暂存，游戏退出后恢复。
- 官方模块不会被覆盖。
- 游戏退出后自动删除 junction 并恢复暂存目录。
- 旧版本留下的硬链接镜像也会被兼容清理（如果存在）。

> junction 是 reparse point。AnimusForge 1.8.1+ 会拒绝在 reparse point 路径下运行；建议把 AnimusForge 放在根目录（版本库模式现在也能勾选根目录 Mod），这样它不经过 junction，就不会被拦截。

### 使用 AnimusForge

- 推荐：把 `AnimusForge` 放在根 `Modules\AnimusForge`，使用版本库模式时在列表里直接勾选它；它从根目录加载，不经过 junction。
- 不要把它同时放进版本库，否则会出现重复模块 ID。
- 如果放在版本库里，junction 会触发 AnimusForge 1.8.1+ 的安全检查，导致启动失败。

### 排序

- 列表默认保留上次启动 / 载入预设的顺序。
- 点击“智能排序”会按「置顶/框架前置 → 官方 → 已启用 → 已禁用」分组，并在组内按依赖/名称排序。
- Harmony、ButterLib、UIExtenderEx、MCM（MBOptionScreen）属于框架前置，始终置顶，即使未勾选。
- 在模块列表右键任意 Mod，选择“置顶（未勾选也保留在顶部）”，下一次“智能排序”时它就会固定在最上方；再次右键选择“取消置顶”恢复分组。
- 自定义置顶保存在 `state.json` 的 `PinnedModules` 字段，使用 `|` 分隔模块 ID。
- 勾选/取消 Mod 不会自动重排，避免打断连续操作。

## 运行时数据

| 文件/目录 | 说明 |
|---|---|
| `state.json` | 窗口、选择、开关等状态 |
| `managed-links.json` | 版本库镜像清单（自动维护） |
| `logs/` | 运行日志 |
| `presets/` | Mod 预设 |
| `backups/` | 存档备份（最多 5 份） |
| `cn-names.json` | 中文别名 |

## 命令行

```text
--list                 列出扫描到的模块
--selftest             配置/依赖/LauncherData 自检
--selftest-links       版本库镜像沙盒自测
--smoke                启动界面后立即关闭
--launch [--dryrun]    启动游戏（可只生成计划）
--preset <name>        使用指定预设
--mod-library <ver>    指定版本库 / traditional
--cleanup-links        清理版本库镜像（内部使用）
```

## 许可证

本项目基于 [MIT License](LICENSE) 开源。
