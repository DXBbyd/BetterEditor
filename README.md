# BetterEditor（更好的编辑器）

面向 **A Dance of Fire and Ice（冰与火之舞 / ADOFAI）** 关卡编辑器的增强模组，基于 UnityModManager + Harmony。
由早期四个模组合并而来，一个模组即可获得完整的编辑增强体验。

> 当前版本：**v1.1.1** ｜ 适用于 ADOFAI 的 UnityModManager（ManagerVersion ≥ 0.22.14.0）

---

## 功能一览

编辑器左侧中部会出现一个「形」图标，点击打开主菜单。菜单共 7 个页签：
**相乘 / 形状 / 预设 / 拼接 / 更多 / 备份 / 历史**。
菜单里的数值项支持点击数字直接输入、回车立即生效并保存，无需再去 UMM 面板点“立即生效”。

### 拼接页（跨谱面拼接）—— 核心功能

把一段谱面（砖块角度 + 关卡事件 + 装饰物 + 文字装饰）**连人带料**搬到另一个谱面，画面效果与源谱一致：

1. **源谱面**：选中一整段砖块 → 点「复制选中片段到历史」
   - 自动带上选段内的关卡事件与装饰（含 `AddText` 文字装饰、`AddParticle` 粒子）。
   - 自动检测装饰相关事件（如 `MoveDecorations`）引用的事件标签，被引用但不在选段内的装饰也会一并带上，保证标签不断。
   - 自动探测引用到的图片素材（装饰图 / 粒子贴图 / 轨道贴图 / 背景图等），缓存在这条历史记录下。
   - 装饰的 `relativeTo / position / parallax / pivotOffset / depth` 原样保留，视差、屏幕固定等效果与源谱完全一致。
   - 锚点在选段外但画面落在选段区域的装饰，重新锚定到选段内最近砖块，**锚点世界坐标不变**。
   - 记住编辑器镜头相对第一块选中砖的位置，粘贴后把镜头摆回同样位置。
   - 同时带上源关卡相机设置（`zoom / relativeTo / position / rotation / legacyCamRelativeTo / legacyFlash`），粘贴时套用到目标关卡。
   - 复制历史最多保留 6 条（新复制的排最前，超出自动丢弃最旧并清理其素材缓存）。
2. **目标谱面**：在历史列表里点选一条记录 → 选中一个方块 → 点「拼接到选中砖块之后」
   - 目标关卡必须已保存过（文件名不能是「未保存」），否则会提示先 `Ctrl+S` 保存再拼接。
   - 内容创建在该方块之后，原有事件楼层自动后移。
   - 素材文件自动复制进当前谱面文件夹；重名且内容不同的自动改名并改写引用。
   - 所有事件标签、装饰物标签原样保留。
3. 辅助操作：「删除选中记录 / 清空全部记录 / 打开素材缓存文件夹」。

**新老格式通用**：老格式（`pathData`）关卡复制时按迁移角度读取，粘贴时写回 `pathData` 字符；
新格式角度粘到老关卡会按 15° 网格取最近字符（老格式自身的限制）；老→老拼接时特殊相对角度字符原样保留。
跟随屏幕的全局装饰（无楼层归属）不跟随拼接。

### 更多页

- 角度步长、轴线速度：数字输入即时生效。
- 砖块 INFO / 右键旋转 / **回车建轴线**：点击切换。
- 清除轴线、选点创建 `MoveCamera`、还原默认设置。
- `MoveCamera` 流程：先调好横竖轴交点 → 点「选点创建 MoveCamera」→ 点击砖块自动创建。

### 轴线

- **选中砖块后按回车**直接创建轴线：选一块 → 交点在该块中心；选多块 → 横轴过序号最小的一块、竖轴过序号最大的一块。
- 不选中砖块时回车仍是原版「创建任意角度砖块」，可在「更多」页关闭该功能。
- `Alt + Z / X`：在鼠标处创建横轴 / 竖轴（老方式，保留）。

### 备份页

- 临时 / 正式 / 原稿备份，现实时间过期，修改计数触发。
- 过期时间、自动周期、事件阈值、轨道阈值：数字输入即时生效。
- 手动临时备份、临时转正式、回滚到原稿、打开备份目录。

### 历史页

- 显示编辑过的关卡，点「进入」快速切关卡。
- 主菜单初始砖块处也会显示历史列表：星球停留时显示，离开后隐藏，返回后重新显示。

### 形状 / 相乘 / 预设

沿用魔法轨道的 uGUI 与「形」图标逻辑：形状页面、砖块角度相乘、`.mspreset` 预设库与实时预览。
把 `.mspreset` 文件放进 `BetterEditor/Presets/` 后重新打开游戏内预设库页面即可加载。

---

## 安装

1. 先安装 [UnityModManager](https://www.nexusmods.com/site/mods/21) 并使其对 ADOFAI 生效。
2. 从本仓库的 [Releases](../../releases) 下载最新的 `BetterEditor-x.x.x.zip`。
3. 解压到 `<游戏目录>\Mods\`，得到如下结构：

```
Mods\
└─ BetterEditor\
   ├─ BetterEditor.dll
   ├─ Info.json
   ├─ Magic.png
   ├─ 使用说明.txt
   └─ Presets\
```

4. 重启游戏，UMM 的 Mods 列表会出现 **BetterEditer（更好的编辑器）**。

> 若此前装过 `MagicShapeStandalone`、`Morelevelactively`、`LevelBackupMod`、`OurEditedLevel`，
> 请停用/移除旧模组，避免重复 Hook。

---

## 快捷键

| 快捷键 | 功能 |
| --- | --- |
| 右键拖拽 | 按角度步长旋转砖块，显示实时角度 |
| Alt + 右键 | 查看砖块块数 / 角度 / 真 BPM |
| 回车（选中砖块时） | 在选中砖块处创建轴线 |
| Alt + Z / X | 创建横轴 / 竖轴 |
| Alt + C | 清除轴线 |
| W / S / A / D | 移动轴线（无需 Alt） |

---

## 从源码构建

环境要求：

- .NET SDK（项目目标框架 `net48`，已通过 `Microsoft.NETFramework.ReferenceAssemblies` 提供引用程序集）
- 已安装 ADOFAI（需要读取其 `Managed` 下的游戏程序集）以及 UnityModManager

步骤：

1. 按自己的安装路径修改 `BetterEditor/BetterEditor.csproj` 中的：

   ```xml
   <GameManaged>D:\Steam\steamapps\common\A Dance of Fire and Ice\A Dance of Fire and Ice_Data\Managed</GameManaged>
   <UMMDir>$(GameManaged)\UnityModManager</UMMDir>
   ```

2. 编译：

   ```bash
   dotnet build BetterEditor/BetterEditor.csproj -c Release -o BetterEditor/build_out
   ```

3. 发布：把 `build_out/BetterEditor.dll` 与 `Info.json`、`Magic.png`、`使用说明.txt`、`Presets/` 放进
   `BetterEditor/` 文件夹，压缩成 zip 即可作为发布包。

依赖的游戏程序集：`Assembly-CSharp`、`Assembly-CSharp-firstpass`、`RDTools`、`DOTween`、
`UnityEngine.*`、`UnityModManager`、`0Harmony`（均只做编译期引用，不随模组分发）。

---

## 仓库结构

```
BetterEditor/
├─ BetterEditor/               # 模组源码（C#）
│  ├─ Main.cs                  # 模组入口
│  ├─ PopupBehaviour.cs        # 主菜单（7 个页签）
│  ├─ SpliceService.cs         # 拼接：复制历史 / 素材迁移 / 跨谱面粘贴
│  ├─ AxleService.cs           # 轴线创建、MoveCamera 生成
│  ├─ EnterAxlePatch.cs        # 回车建轴线（拦截原版回车建砖）
│  ├─ MoreController.cs / MoreSettings.cs / MorePatches.cs
│  ├─ BackupService.cs / BackupPatches.cs / BackupSettings.cs / ChangeTracker.cs
│  ├─ HistoryService.cs / HistoryPatches.cs / HistorySettings.cs / HistoryMenuUI.cs
│  ├─ MagicShapeCore.cs / PresetService.cs / PreviewManager.cs / ...（魔法轨道）
│  ├─ DiagnosticsPatches.cs    # 异常记录 / 安全网
│  ├─ Presets/                 # 预设目录（.mspreset）
│  ├─ Info.json                # 模组信息
│  ├─ 使用说明.txt              # 游戏内随附的中文说明
│  └─ BetterEditor.csproj
├─ README.md
├─ LICENSE                     # MIT
└─ .gitignore
```

## 数据文件

| 内容 | 位置 |
| --- | --- |
| 预设 | `BetterEditor/Presets/` |
| 拼接历史 | `splice_clips.json` + `splice_cache/<记录Id>/` |
| 更多设置 | `more.json` |
| 备份设置 | `backup_settings.json` |
| 历史设置 | `history_settings.json` |
| 编辑历史 | `history.json` |
| 关卡备份 | 游戏目录 `backup/` 下 |

这些运行期数据在 `.gitignore` 中已排除，不会提交到仓库。

## 注意事项

- 拼接/加装饰前请先保存关卡（`Ctrl+S`），未保存关卡没有关卡目录，游戏自身在未保存关卡加装饰也会出错。
- 旧版本 v1.0.8/1.0.9 复制过的拼接记录会把视差折掉（会错位），升级后请重新复制一次。
- 模组日志以 `[BetterEditor]` 为前缀，输出在游戏 `Player.log` 中，排查问题时可查看。

## 版本历史

| 版本 | 摘要 |
| --- | --- |
| v1.1.1 | 拼接时带入并套用源关卡相机设置（zoom / relativeTo / legacyCamRelativeTo / legacyFlash），修复跨谱面装饰错位 |
| v1.1.0 | 装饰保留原视差与锚点（不改变原效果），复制/粘贴后自动对齐镜头 |
| v1.0.9 | 修复粒子 `AddParticle` 颜色结构体序列化报错（`Object serialized to String…`） |
| v1.0.8 | （已被 v1.1.0 取代）装饰贴砖换算方案 |
| v1.0.7 | 拼接升级为多条复制历史（最多 6 条），移除统一粘板 |
| v1.0.6 | 修复未保存关卡拼接导致输入失灵（拒绝粘贴 + 安全网） |
| v1.0.5 | 支持老格式 `pathData` 关卡；新增异常诊断与素材探测加固 |
| v1.0.4 | 新增拼接功能；轴线改为选中砖块后按回车创建 |
| 更早 | 修复 MoveCamera 注入崩溃（ease 枚举），合并四个旧模组 |

## 许可

[MIT](LICENSE)
