# 家具重新打包 FurnitureRepack 实施计划

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 新建独立 mod `FurnitureRepack`：布局模式选中已安装家具、点选玄关待安装木箱时，弹窗多一项「重新打包」，角色走过去把家具打回未拆封的包裹物品，默认进背包，背包放不下掉在脚边。

**Architecture:** 不新写动作逻辑。运行时往两张官方表各注入一行（功能行 99401、动作行 99402 = 克隆官方拆除动作 199），点击后整套复用原版「点击 → 派发 → 走路 → 节点树」管线；只在拆除节点树的两个效果节点挂 Harmony prefix，按「当前动作 id 是不是 99402」分流：不掉材料、发包裹。按钮由两个弹窗按钮列表函数的 postfix 追加，能否打包只在点中家具时对这一件判一次。没有后台任务，不写存档。

**Tech Stack:** C#（net6.0）+ BepInEx（IL2CPP）+ HarmonyLib + Il2CppInterop；PowerShell 5.1（发版脚本）。

**Spec:** `docs/superpowers/specs/2026-11-29-furniture-repack-design.md`（v2.2；下文 § 均指该文档）。决策记录：`docs/adr/0001-repack-via-vanilla-action-pipeline.md`、`docs/adr/0002-pack-gating-per-furniture-instance.md`、`docs/adr/0003-synthesized-package-for-packageless-furniture.md`。

## Global Constraints

- 仓根 `E:\Game\Mod\survivallog-mods\FurnitureRepack\`，工程目录 `SurvivalLog.FurnitureRepack\`，命名空间 `SurvivalLog.FurnitureRepack`，日志前缀 `[FurnitureRepack]`。仓根已有 `docs/`（spec、ADR、本计划），不动。
- 标识：`Guid = com.local.survivallog.furniturerepack`、`Name = FurnitureRepack`、中文名「家具重新打包」、`Version = 0.1.0`（**占位**：版本号由作者定义，不得自增；作者给定后 csproj `<Version>` 与 Plugin 的 `Version` 常量同字面一起改）。
- 表行 ID：功能行 `99401`，动作行 `99402`，克隆源 = 官方拆除动作 `199`。合成包裹（Task 8）：物品 `99400000 + 家具 id`，拆封动作 `100000000 + 物品 id`，模板 = 官方 `14005` 及其动作 `100014005`。
- 文案原文：按钮「重新打包」、进度条「重新打包中…」、悬停提示「打回未拆封的包裹，放进背包」、置灰提示「有进行中的事件，暂不能打包」「请先清空容器」。
- 图标路径：`../../Res/icon/zhengliwupin.png`。
- 不过度设计（作者定）：能否打包只在点中家具、原版生成弹窗按钮列表时判一次，且只判被点中的这一件；不全屋扫、不轮询、不定时，不建 ticker；动作执行时不复核；不查其他角色的动作（机器人正在用这件家具不拦截）；不做 try/catch 兜底。
- 先给包裹、后移除家具：包裹没发出去就不移除。
- 按作者约定：不写注释、不写测试夹具。每个任务以「构建通过」收口，运行期行为靠 Task 7 的实机核对。
- 按作者 Git 约定：不 commit、不建远程仓、不发版。各任务末尾的「提交点」只是给作者的提交建议，格式 `<type>：<描述>`。
- 不使用 worktree，直接在仓根工作。游戏运行时不碰 `<游戏>\BepInEx\plugins\`（单实例红线）。
- 单个 `.cs` 文件 ≤ 500 行，辅助文件 ≤ 300 行。
- **每个任务完成后复核**：对照该任务「复核」步列出的 spec 小节逐条自查 + 标准构建通过；执行时另请一位独立审阅者只读过一遍该任务的改动。
- **标准构建**（下文各任务引用）：
  ```bash
  "E:/Game/Mod/survivallog-mods/sdk/dotnet/dotnet.exe" build "E:/Game/Mod/survivallog-mods/FurnitureRepack/SurvivalLog.FurnitureRepack" -c Release > "$TEMP/fr_build.log" 2>&1; echo $?
  ```
  通过 = 退出码 `0`。失败时 `grep -n "error" "$TEMP/fr_build.log" | head`。日志一律落 `$TEMP`，不落仓内。
- `modcenter.json`：UTF-8 无 BOM、mcSpec 2、`"groups": []`。
- 底本：仓骨架 `E:\Game\Mod\survivallog-mods\TrapPickup\`；csproj 以 `PreDisasterSpeed\SurvivalLog.PreDisasterSpeed\SurvivalLog.PreDisasterSpeed.csproj` 为底（它带 `0Harmony` 引用）。
- 游戏类型命名空间：`Furniture` / `BagFurniture` / `BattleLogicWorld` / `AgentManager` / `AgentTools` / `ItemManager` / `DropItemManager` / `BuildComponent` / `DynamicEventManager` / `DynamicEventArgs` / `AE_DisableFurniture` / `AE_DropFurnitureRemoveGet` / `EffectBtArgs` / 各 `*Component` / `TransformComponent` 在 `GameCore.HotUpdate.Battle.Logic`；`ConfigManager` / `Config_Action` / `Config_Furniture` / `Config_FurnitureFunc` / `BattleSelectBtnData` / `BattleSelectBtnType` / `BaseSingleton<T>` / 枚举 `CookingState` / `VaseState` 在 `GameCore.HotUpdate`；`ReduxUISystem` / `State_Data_Player` 在 `GameCore.HotUpdate.ReduxUI`。
- IL2CPP 对象转型用 `TryCast<T>()`，using 照 `DailySurprise/SurvivalLog.DailySurprise/Game/Trigger/EligibilityChecker.cs`；取配置单例用 `SurvivalLog.ModShared.BagTable.Cm()`。

## 文件结构

| 文件 | 职责 | 任务 |
|---|---|---|
| `SurvivalLog.FurnitureRepack/FurnitureRepackPlugin.cs` | 插件入口、cfg、`PatchAll` | 2、4 |
| `…/RepackTables.cs` | 两张表行的按需注入、克隆与在册检查 | 3 |
| `…/RepackExecutor.cs` | 识别打包动作、发包裹、两个效果节点的 prefix | 4 |
| `…/RepackButtons.cs` | 两个弹窗按钮列表的 postfix、点中时的置灰判定 | 5、8 |
| `…/RepackPackages.cs` | 合成包裹：配置表就绪时注入、物品行与拆封动作行的克隆、合成包裹的查找 | 8 |
| `…/VERIFY.md` | 装机核对清单（逐任务追加） | 4、5、6 |
| `…/modcenter.json`、`DESIGN.md`、`CHANGELOG.md`；仓根 `README.md`、`ReleaseREADME.md`、`release.ps1`、`LICENSE`、`.gitignore`、`ModShared/*` | 套件惯例件 | 2、6 |

## Review Focus

spec 隐含、但没有自动化测试覆盖、最可能伤到使用者的五种情况。每条在所属任务里落为 `VERIFY.md` 核对项：

1. 背包放不下（格子或负重）——包裹应掉在主角脚边，家具已移除，不丢不重。（Task 4；`## 包裹去向`）
2. 打包途中被打断——家具还在，背包没有多出包裹。（Task 4；`## 原版不受影响`）
3. 原版「拆除」仍是拆除——照常弹确认、掉材料、扣体力，不会变成打包。（Task 4；`## 原版不受影响`）
4. 柜里有东西的家具——「重新打包」置灰并提示「请先清空容器」，清空后恢复可点。（Task 5；`## 已安装家具`）
5. 同类型两件家具，只有一件柜里有东西或在加工——只有那一件置灰，另一件可以打包。（Task 5；`## 已安装家具`）

---

### Task 1: 证据基线复核（校准点 C10）

游戏 2026-12-03 更新到 build 27111138，spec 的函数体结论来自 11-19 快照。本任务把快照同步上来并复核，不过就停。

**Files:** 无（只读核对；新快照落在仓外的 `E:\Game\Mod\survivallog-mods\gamekb\`）

- [ ] **Step 1: 同步 gamekb 快照（保留旧快照，不启动游戏）**

Run:
```bash
powershell -NoProfile -ExecutionPolicy Bypass -File "E:/Game/Mod/survivallog-mods/suite/tools/gamekb/gamekb_sync.ps1" -KeepVersions 0 > "$TEMP/fr_gamekb_sync.log" 2>&1; echo $?
```
Expected: 退出码 `0`；`E:/Game/Mod/survivallog-mods/gamekb/` 下新增 `<日期>_27111138`，内含 `il2cpp/dump.cs`、`il2cpp/script.json`、`binaries/GameAssembly.dll`；`2026-11-19_new`、`2026-11-12_26615062` 仍在。不带 `-AutoProbe`（那会启动游戏采表），表数据基线仍是 11-12。
脚本报 Il2CppDumper 缺失或退出码非 `0`：停在这里，向作者报告，不往下做。

- [ ] **Step 2: 在新 dump 里逐名核对依赖（spec §12）**

Run（把 `<新快照目录>` 换成 Step 1 产出的目录名）:
```bash
python -I -c "import sys; t=open(sys.argv[1],encoding='utf-8',errors='replace').read(); need=['private List<BattleSelectBtnData> BuildPlanModeBtnDataList()','private List<BattleSelectBtnData> BuildBtnDataList(HashSet<int> requiredActionIds)','public static bool CanDemolish(Furniture furniture)','public bool TryAddItemToBag(long ownerId, int itemConfigId, int itemCount','public List<ItemData> GetItemDataList(long ownerId)','public bool DropItemAtPosition(int itemConfigId, int count, int startTime, int timeLeft, Vector3 basePos)','public List<int> GetFurniturePackageItemIds(int furnitureId)','public int GetDyedPackageSlot(int packageItemId)','private Dictionary<int, Config_FurnitureFunc> _Config_FurnitureFunc_Dict','private Dictionary<int, Config_Action> _Config_Action_Dict','public void DestroyBagFurniture(long bagInstanceId)','public void RemovePurchased(long bagInstanceId)','public Dictionary<long, DynamicEventArgs> CurrentArgsDict','public long WaitingFurnitureInstanceId','public AgentActionSource GetActionSource(long agentId)','public AgentAction CurrentAction','public int ActionId','public long TargetId','public long OwnerId','public static T GetAgentComponent<T>(BaseAgent iAgent)','public int AgentConfigId','public long GetShredderTrayOwnerId()','public long GetCompressorTrayOwnerId()','public int State { get; set; }','public bool HasPendingProduct','public List<CookingFuelSlot> GetFuelSlots()','public bool HasHotPotFood()','public bool IsIdle()','public bool IsBusy()','public int GetPendingGroups()','public List<GeneratorFuelSlot> GetFuelSlots()','public List<RatCageMouseSlot> GetMice()']; miss=[s for s in need if s not in t]; print('missing:', miss)" "E:/Game/Mod/survivallog-mods/gamekb/<新快照目录>/il2cpp/dump.cs"
```
Expected: `missing: []`。有缺项：停在这里，向作者报告缺了哪些。

- [ ] **Step 3: 按新快照复核三处反汇编结论**

用 `_disasm_tool/disasm_new.py` 的做法（pefile + capstone，调用目标名取自 `script.json`），对新快照的 `GameAssembly.dll` 反汇编。三处的 RVA 从新 dump 里取。
1. `AE_DisableFurniture.Run`：`CanDemolish` 返回假时跳到返回 false 的分支；其余路径都会调用 `AE_DisableFurniture.DemolishFurniture`（spec §3.5）。
2. `E_Action_Furniture_Bar_Demolish.Build`：同时引用 `AddNode<AE_DropFurnitureRemoveGet>` 与 `AddNode<AE_DisableFurniture>`（spec §3.5）。
3. `Reducer_Web_SelectMenu.HandleBtnClick`：通用分支先判按钮缓存的 `IsLocked`，为真则去弹 `LockTipText`（spec §3.4）。
Expected: 三处与 spec 一致。任何一处变了：先把变化写回 spec 对应小节和修订记录，再继续。

- [ ] **Step 4: 复核**

spec 版本基线三行与本任务结果一致；不一致的已回写 spec。

提交点：无（gamekb 永不入库）。

---

### Task 2: 仓骨架与可加载的空插件

**Files:**
- Create: `.gitignore`、`LICENSE`（照抄 `TrapPickup/` 同名文件）
- Create: `ModShared/WelcomeTip.cs`、`ModShared/BagTableRw.cs`（镜像 `suite/ModShared/`）
- Create: `SurvivalLog.FurnitureRepack/SurvivalLog.FurnitureRepack.csproj`
- Create: `SurvivalLog.FurnitureRepack/FurnitureRepackPlugin.cs`
- Create: `SurvivalLog.FurnitureRepack/modcenter.json`

**Interfaces:**
- Produces：`FurnitureRepackPlugin.Log`（`ManualLogSource`）、`FurnitureRepackPlugin.Enabled` / `.Verbose`（`ConfigEntry<bool>`）。Task 4 在 `Load()` 里加 `PatchAll`。

- [ ] **Step 1: 仓根 `git init`（仅本地初始化，不提交）**

Run:
```bash
git -C "E:/Game/Mod/survivallog-mods/FurnitureRepack" init -b main
git -C "E:/Game/Mod/survivallog-mods/FurnitureRepack" rev-parse --is-inside-work-tree
```
Expected: 第二条输出 `true`（若本机 git 不支持 `init -b`，改用 `git init` 后 `git symbolic-ref HEAD refs/heads/main`）

- [ ] **Step 2: 复制底本文件**

`.gitignore`、`LICENSE` 从 `E:/Game/Mod/survivallog-mods/TrapPickup/` 复制；`E:/Game/Mod/survivallog-mods/suite/ModShared/WelcomeTip.cs` 与 `BagTableRw.cs` 复制到 `ModShared/`。
Run: 对四个文件各做一次 `cmp` 与各自的源文件比对。
Expected: 无输出（逐字节一致）

- [ ] **Step 3: 写 csproj**

以 `PreDisasterSpeed/SurvivalLog.PreDisasterSpeed/SurvivalLog.PreDisasterSpeed.csproj` 为底，只做这些改动：
- `AssemblyName` / `RootNamespace` → `SurvivalLog.FurnitureRepack`；`<Version>` → `0.1.0`（占位）。
- `<Compile>` 加一行 `<Compile Include="../ModShared/BagTableRw.cs" />`（`WelcomeTip.cs` 那行保留）。
- 删掉 `<EmbeddedResource Include="page.js" />` 整个 ItemGroup 和 `Vuplex.WebView`、`UnityEngine.InputLegacyModule` 两个 Reference；`0Harmony` 及其余 Reference、`modcenter.json` 的内嵌行原样保留。

- [ ] **Step 4: 写 `FurnitureRepackPlugin.cs`**

签名与常量：

```csharp
[BepInPlugin(Guid, Name, Version)]
public sealed class FurnitureRepackPlugin : BasePlugin
{
    public const string Guid = "com.local.survivallog.furniturerepack";
    public const string Name = "FurnitureRepack";
    public const string Version = "0.1.0";
    internal static new ManualLogSource Log;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> Verbose;
    public override void Load() { }
}
```

`Load()` 顺序（本任务）：绑两条 cfg → `Log.LogInfo("[FurnitureRepack] loaded（Enabled=" + Enabled.Value + "）")` → `WelcomeTip.Install(Log)`。本任务不挂补丁、不建 ticker（Task 4 加 `PatchAll`）。

cfg 原文：
- `Config.Bind("General", "Enabled", true, "家具重新打包总开关（关闭=不加按钮不注入；重启生效）。")`
- `Config.Bind("Debug", "Verbose", false, "打包明细日志。")`

- [ ] **Step 5: 写 `modcenter.json`（全文，UTF-8 无 BOM）**

```json
{
  "mcSpec": 2,
  "suite": true,
  "id": "com.local.survivallog.furniturerepack",
  "display": "家具重新打包",
  "en": "FurnitureRepack",
  "summary": "已安装的家具和玄关的待安装木箱可以「重新打包」回未拆封的包裹，默认进背包。",
  "usage": {
    "intro": "家具拆封安装后，原版只能拆除或移动。本 mod 加一条回去的路：把家具打回未拆封的包裹。",
    "sections": [
      {
        "heading": "怎么用",
        "bullets": [
          "布局模式里点选已安装的家具，弹窗末尾多一项「重新打包」",
          "点选玄关的待安装木箱，弹窗里同样有「重新打包」",
          "点一下，角色走过去把家具打成包裹，包裹进背包；背包放不下就掉在脚边"
        ]
      },
      {
        "heading": "提示",
        "bullets": [
          "柜子要先清空才能打包；家具上有进行中的事件或正在加工（烹饪、染色、酿造、粉碎、压制）时也不能打包，按钮会置灰并说明原因",
          "只有带对应包裹的家具才能打包；防御设施不支持",
          "染色家具打回同色的包裹",
          "不改存档；删除 dll 即还原"
        ]
      }
    ]
  },
  "groups": []
}
```

- [ ] **Step 6: 标准构建**

Expected: 退出码 `0`；`SurvivalLog.FurnitureRepack/bin/Release/SurvivalLog.FurnitureRepack.dll` 存在。

- [ ] **Step 7: 校验 `modcenter.json` 无 BOM、是合法 JSON、且已内嵌进 dll**

Run:
```bash
python -I -c "import json,sys; b=open(sys.argv[1],'rb').read(); assert not b.startswith(b'\xef\xbb\xbf'); json.loads(b.decode('utf-8')); d=open(sys.argv[2],'rb').read(); assert b'SurvivalLog.FurnitureRepack.modcenter.json' in d; print('ok')" "E:/Game/Mod/survivallog-mods/FurnitureRepack/SurvivalLog.FurnitureRepack/modcenter.json" "E:/Game/Mod/survivallog-mods/FurnitureRepack/SurvivalLog.FurnitureRepack/bin/Release/SurvivalLog.FurnitureRepack.dll"
```
Expected: `ok`

- [ ] **Step 8: 复核**

对照 Global Constraints：命名空间、Guid、Version 占位、无注释、文件行数、两个 `ModShared/*.cs` 与 `suite/ModShared` 逐字节一致。

提交点：`.gitignore`、`LICENSE`、`ModShared/*`、csproj、`FurnitureRepackPlugin.cs`、`modcenter.json` → `chore：搭建 FurnitureRepack 仓骨架与空插件`

---

### Task 3: 表行按需注入

**Files:**
- Create: `SurvivalLog.FurnitureRepack/RepackTables.cs`

**Interfaces:**
- Produces：

```csharp
internal static class RepackTables
{
    internal const int PackFuncId = 99401;
    internal const int PackActionId = 99402;
    internal const int SourceActionId = 199;
    internal const string BtnName = "重新打包";
    internal const string BtnNameDoing = "重新打包中…";
    internal const string BtnTips = "打回未拆封的包裹，放进背包";
    internal const string BtnIcon = "../../Res/icon/zhengliwupin.png";

    internal static bool Patched;
    internal static bool Ensure();
}
```

`Patched` 由 Task 4 在 `PatchAll()` 成功返回后置真；Task 5 的两个 postfix 以它为门——补丁没挂全就不加按钮（spec §11 第一行）。

- [ ] **Step 1: 写 `RepackTables.Ensure()`**

签名：`internal static bool Ensure()`，返回真 = 两行都在册且形态正确（Task 5 在生成弹窗按钮时调用）。算法（spec §7）：
1. `cm = BagTable.Cm()`；`funcDict = cm?._Config_FurnitureFunc_Dict`、`actionDict = cm?._Config_Action_Dict`。任一为 null → 返回 false。
2. `src = cm.Get_Config_Action(SourceActionId)`；为 null → 返回 false。
3. **先查两行、后写表**：读出 `func`、`act`。任一行已存在且形态不对 → 打一条只打一次的警告日志（`[FurnitureRepack] 官方表已占用 <表名> <ID>，不注入「重新打包」`）并返回 false，这时两行都不写。功能行形态正确 = `func.FuncType == 2` 且 `func.ActionIds` 含 `PackActionId`；动作行形态正确 = `act.EffectConfigID == src.EffectConfigID`。
4. 缺哪行就建哪行（`BuildFunc()` / `CloneAction(src)`），两行都建好之后再写进各自的字典。
5. 返回 true。

`BuildFunc()`（私有静态，返回 `Config_FurnitureFunc`）：`ID = PackFuncId`；`BtnName`、`BtnName_Local` = `BtnName`；`BtnTips`、`BtnTips_Local` = `BtnTips`；`BtnIcon = BtnIcon`；`FuncType = 2`；`ActionIds` = 新建的 `Il2CppSystem.Collections.Generic.List<int>`，只放 `PackActionId`；`ConfirmInfo`、`ConfirmInfo_Local`、`PreviewAttrDelta`、`GroupKey` = `""`；`VisibilityConditionSetId`、`DemoTwoMode`、`ConditionSetId`、`Chapter`、`FunCD`、`DailyMax`、`RewardSetId`、`JumpMapId`、`RecommendWeight`、`GroupOrder` = `0`。

`CloneAction(Config_Action src)`（私有静态，返回 `Config_Action`）：新建 `Config_Action`；`ID = PackActionId`；`Name`、`Name_Local` = `BtnName`；`NameDoing`、`NameDoing_Local` = `BtnNameDoing`；`WebIcon = BtnIcon`；`AttributeHold`、`VFXPos` = 新建的空 `List<int>` / `List<float>`，逐元素从 `src` 拷；其余可写属性（`ActionType`、`IsStop`、`IsFast`、`IsMoving`、`During`、`ShowMomentName`、`FmodPath`、`ShowConfigID`、`VFX`、`StartSetState`、`EndSetState`、`EffectConfigID`、`IsGameTime`）原样取 `src` 的当前值。`IsGameTime` 是 build 27111138 新增的可写属性（`Config_Action` 现有 21 个可写属性），Task 2–3 审阅时发现漏拷后补上。

- [ ] **Step 2: 标准构建**

Expected: 退出码 `0`

- [ ] **Step 3: 复核**

对照 spec §7：两行 ID、字段值、按需注入（没有定时）、形态不对时不注入。

提交点：`RepackTables.cs` → `feat：按需注入重新打包的功能行与动作行`

---

### Task 4: 执行端——识别打包动作并发包裹

**Files:**
- Create: `SurvivalLog.FurnitureRepack/RepackExecutor.cs`
- Create: `SurvivalLog.FurnitureRepack/VERIFY.md`
- Modify: `SurvivalLog.FurnitureRepack/FurnitureRepackPlugin.cs`（`Load()` 加 `PatchAll`）

**Interfaces:**
- Consumes：`RepackTables.PackActionId`、`RepackTables.Ensure()`（Task 3）。
- Produces：

```csharp
internal static class RepackExecutor
{
    internal static bool IsPackAction(EffectBtArgs args);
    internal static bool Pack(EffectBtArgs args, out bool result);
}
```

- [ ] **Step 1: 写 `RepackExecutor`**

`IsPackAction(EffectBtArgs args)`：`world = BaseSingleton<BattleLogicWorld>.Instance`；`cur = world._ActionManager.GetActionSource(args.OwnerId)?.CurrentAction`；返回 `cur != null && cur.ActionId == RepackTables.PackActionId`。（`args.OwnerId` 就是执行动作的角色，原版 `EffectBtArgsExtension.GetAttackerAndTarget` 内部同样用 `GetAgent(args.OwnerId)`。）

`Pack(EffectBtArgs args, out bool result)`：返回真 = 继续跑原函数，假 = 跳过。`result` 是跳过时交给节点树的返回值。算法（spec §5.2）：
1. 取当前动作 `cur`（同上）；`agent = world._AgentManager.GetAgent(cur.TargetId)`。
2. 当前动作为空 → `result = true`、返回假。`agent?.TryCast<BagFurniture>()` 非空 → 打包木箱：先取主角的 `BuildComponent` 和木箱的实例 id；组件取不到或 `Grant` 失败 → `result = true`、返回假（不动木箱）；成功 → `DestroyBagFurniture` 后 `RemovePurchased`，`result = true`、返回假。
3. `agent?.TryCast<Furniture>()` 为空（目标已不存在）→ `result = true`、返回假。
4. `AE_DisableFurniture.CanDemolish(f)` 为假 → `result = false`、返回假（原版已弹原因；不发包裹）。
5. `Grant(f.AgentConfigId, f.DyeSlot)` 为假 → `result = true`、返回假；为真 → 返回真（原函数负责移除家具）。

`Grant(int furnitureConfigId, int dyeSlot)`（内部静态，返回 bool，真 = 包裹已进背包或已掉落）：
1. `itemId = ResolvePackage(furnitureConfigId, dyeSlot)`；为 0 → false。
2. `world = BaseSingleton<BattleLogicWorld>.Instance`。
3. 主角背包 owner 大于 0 时调 `world._ItemManager.TryAddItemToBag(owner, itemId, 1, 0, 0, 0, 1f, null, 0, null, null, 0, 0, false, false, false, false, 0)`（包裹物品 `Life = -1` 不可腐，开始时间与剩余时间都传 0）。为真 → true。
4. `leader = world._AgentManager.GetLeadingRole()`；`pos = AgentTools.GetAgentComponent<TransformComponent>(leader).Position`；返回 `world._DropItemManager.DropItemAtPosition(itemId, 1, 0, 0, pos)`。

`ResolvePackage(int furnitureConfigId, int dyeSlot)`（内部静态，返回 int，0 = 没有对应包裹）：`ids = BagTable.Cm()?.GetFurniturePackageItemIds(furnitureConfigId)`，为 null → 0。逐个取 `slot = cm.GetDyedPackageSlot(id)`：`slot == dyeSlot` → 返回该 id；`slot == 0` → 记为备选。遍历完返回备选，没有备选返回 0。

`PlayerBagOwnerId()`（私有静态，返回 long）：照抄 `DailySurprise/SurvivalLog.DailySurprise/Game/Trigger/EligibilityChecker.cs` 里 `PlayerBagOwnerId()` 的方法体（Redux `State_Data_Player.PlayerId`）。

`Verbose` 打开时每次打包打一行：`[FurnitureRepack] 打包 cfg={家具配置 id} dye={染色槽} 包裹={itemId} {入包|掉落}`。

- [ ] **Step 2: 写两个效果节点的 prefix（放在 `RepackExecutor.cs`）**

```csharp
[HarmonyPatch(typeof(AE_DropFurnitureRemoveGet), nameof(AE_DropFurnitureRemoveGet.Run))]
internal static class SkipMaterialsPatch
{
    [HarmonyPrefix]
    private static bool Prefix(EffectBtArgs args, ref bool __result)
    {
        if (!RepackExecutor.IsPackAction(args)) return true;
        __result = true;
        return false;
    }
}

[HarmonyPatch(typeof(AE_DisableFurniture), nameof(AE_DisableFurniture.Run))]
internal static class PackPatch
{
    [HarmonyPrefix]
    private static bool Prefix(EffectBtArgs args, ref bool __result)
    {
        if (!RepackExecutor.IsPackAction(args)) return true;
        return RepackExecutor.Pack(args, out __result);
    }
}
```

材料节点在打包时必须**返回 true**：结束序列先跑它、后跑移除节点，序列遇到返回 false 的子节点就停，发包裹的节点会执行不到（2026-12-05 Task 4–6 审阅发现原样例漏了 `__result`，已订正）。

- [ ] **Step 3: `Load()` 加 `PatchAll`**

绑完两条 cfg 之后插入两行（写法照 `PreDisasterSpeed/.../PreDisasterSpeedPlugin.cs:38-39`，不包 try/catch）：

```csharp
if (Enabled.Value)
{
    new HarmonyLib.Harmony(Guid).PatchAll();
    RepackTables.Patched = true;
}
```

- [ ] **Step 4: 标准构建**

Expected: 退出码 `0`

- [ ] **Step 5: 新建 `VERIFY.md`**

首部两行照 `TrapPickup/SurvivalLog.TrapPickup/VERIFY.md`（部署方式、日志前缀换成 `[FurnitureRepack]`）。本任务写入两节：

`## 包裹去向`
- [ ] 背包有空位：包裹进背包
- [ ] 背包放不下（格子或负重）：包裹掉在主角脚边，家具已移除，不丢不重

`## 原版不受影响`
- [ ] 原版「拆除」：照常弹确认、掉材料、扣体力，家具移除
- [ ] 打包途中点地面打断：家具还在，背包没有多出包裹，表现与原版动作队列一致
- [ ] `Debug.Verbose` 打开时每次打包有明细行；全程日志没有新增的错误

- [ ] **Step 6: 复核**

对照 spec §5.2（先给包裹后移除；`CanDemolish` 在发包裹之前；只认动作 id 99402）、§5.1（动作执行时不复核 `Busy` / `HasContents`）、§11 第一行（补丁没挂全就不加按钮）、ADR-0001 决策 3、4。

提交点：`RepackExecutor.cs`、`FurnitureRepackPlugin.cs`、`VERIFY.md` → `feat：打包动作分流与包裹发放`

---

### Task 5: 弹窗按钮与点中时的置灰判定

**Files:**
- Create: `SurvivalLog.FurnitureRepack/RepackButtons.cs`
- Modify: `SurvivalLog.FurnitureRepack/VERIFY.md`

**Interfaces:**
- Consumes：`RepackTables` 的全部常量与 `Ensure()`（Task 3）。
- Produces：

```csharp
internal static class RepackButtons
{
    internal const string BusyTip = "有进行中的事件，暂不能打包";
    internal const string ContentsTip = "请先清空容器";

    internal static BattleSelectBtnData Build(int index, bool locked, string lockTip);
    internal static string LockTip(Furniture f);
}
```

- [ ] **Step 1: 写两个弹窗按钮列表的 postfix**

```csharp
[HarmonyPatch(typeof(Furniture), "BuildPlanModeBtnDataList")]
internal static class PlanModeButtonPatch
{
    [HarmonyPostfix]
    private static void Postfix(Furniture __instance, ref Il2CppSystem.Collections.Generic.List<BattleSelectBtnData> __result) { }
}

[HarmonyPatch(typeof(BagFurniture), "BuildBtnDataList")]
internal static class CrateButtonPatch
{
    [HarmonyPostfix]
    private static void Postfix(BagFurniture __instance, ref Il2CppSystem.Collections.Generic.List<BattleSelectBtnData> __result) { }
}
```

`PlanModeButtonPatch.Postfix`（布局模式点选已安装家具时，spec §5.1、§6）：
1. `__result == null` 或 `!RepackTables.Patched` 或 `!RepackTables.Ensure()` → 返回。
2. `cm = BagTable.Cm()`；`cfg = cm.Get_Config_Furniture(__instance.AgentConfigId)`；`cfg == null` 或 `RepackButtons.IsDefense(cfg.SlotType)`（门 8 / 窗 9 / 塔防装置 10）→ 返回。
3. `cm.GetFurniturePackageItemIds(__instance.AgentConfigId)` 为 null 或空 → 返回。
4. `removeFuncId = cfg.RemoveFunc` 的第一个元素（列表为 null 或空 → 返回）；`demolish = __result` 里第一个 `FurnitureFuncId == removeFuncId` 的按钮；找不到 → 返回（不可移除的家具）。
5. `locked` / `tip`：`demolish.IsLocked` 为真 → `locked = true`、`tip = demolish.LockTipText`；否则 `tip = LockTip(__instance)`、`locked = tip != null`。
6. `__result.Add(Build(__result.Count, locked, tip))`。

`CrateButtonPatch.Postfix`（点选玄关木箱时）：
1. `__result == null`、`__instance.IsDoorBox`、`!RepackTables.Patched` 或 `!RepackTables.Ensure()` → 返回。
2. `__result` 里有 `FurnitureFuncId == 1607`（退货）的按钮 → 返回。
3. `cm = BagTable.Cm()`；`cfg = cm.Get_Config_Furniture(__instance.FurnitureConfigId)`；`cfg == null` 或 `RepackButtons.IsDefense(cfg.SlotType)` → 返回（防御设施的木箱也不显示）。
4. `cm.GetFurniturePackageItemIds(__instance.FurnitureConfigId)` 为 null 或空 → 返回。
5. `__result.Add(Build(__result.Count, false, null))`。

- [ ] **Step 2: 写 `Build` 与 `LockTip`**

`Build(int index, bool locked, string lockTip)`：新建 `BattleSelectBtnData`，`Index = index`、`FurnitureFuncId = RepackTables.PackFuncId`、`BtnType = BattleSelectBtnType.FurnitureFunc`、`IsVisible = true`、`IsLocked = locked`、`LockTipText = lockTip ?? ""`、`BtnName = RepackTables.BtnName`、`BtnTips = RepackTables.BtnTips`、`BtnIcon = RepackTables.BtnIcon`。其余属性不动（与原版布局模式里「拆除」「移动」两个按钮的形态一致）。

`LockTip(Furniture f)`：只在点中时被调用一次，只看 `f` 这一件。依次判，命中即返回；都不命中返回 null：
1. 有事件正等着它 → `BusyTip`：`BaseSingleton<BattleLogicWorld>.Instance._DynamicEventManager.CurrentArgsDict` 里存在 `Value.WaitingFurnitureInstanceId == f.InstanceId`。
2. 正在加工 → `BusyTip`：`f` 自己的组件满足任一条——`CookingComponent.State != CookingState.Idle`；`DyeComponent` 存在且 `!IsIdle()`；`BrewComponent` 存在且 `!IsIdle()`；`ShredderComponent` 存在且 `IsBusy()`；`CompressorComponent` 存在且 `IsBusy()` 或 `GetPendingGroups() > 0`。
3. 容器没清空 → `ContentsTip`：`world._ItemManager.GetItemDataList(...)` 的数量大于 0，括号里依次是 `f.InstanceId`、`f.GetShredderTrayOwnerId()`、`f.GetCompressorTrayOwnerId()`；或 `CookingComponent` 的 `GetFuelSlots()` 非空、`HasPendingProduct`、`HasHotPotFood()`；或 `GeneratorFuelComponent` 的 `GetFuelSlots()` 非空；或 `RatCageComponent` 的 `GetMice()` 非空；或 `VaseComponent.State != VaseState.Empty`。

组件一律用 `AgentTools.GetAgentComponent<T>(f)` 取，取不到（null）视为没有这一项。

- [ ] **Step 3: 标准构建**

Expected: 退出码 `0`

- [ ] **Step 4: `VERIFY.md` 追加 `## 已安装家具`、`## 玄关木箱`**

`## 已安装家具`
- [ ] 布局模式点选一件空柜子：弹窗末尾出现「重新打包」，图标是收纳箱，悬停提示「打回未拆封的包裹，放进背包」
- [ ] 点击：退出布局模式，进度条「重新打包中…」，角色走到家具处；完成后家具消失，背包里出现对应包裹
- [ ] 柜里有东西：「重新打包」置灰，提示「请先清空容器」；清空后恢复可点
- [ ] 同类型两件家具，只有一件柜里有东西或在加工：只有那一件置灰，另一件可以打包
- [ ] 正在烹饪的灶台、染色中的染料桶、酿造中的酿酒桶：置灰，提示「有进行中的事件，暂不能打包」
- [ ] 有进行中事件正等着的那件家具：置灰；同类型的其他家具不受影响
- [ ] 种着植物的花盆：与「拆除」一样置灰，提示相同
- [ ] 染色家具：打回同色的包裹，拆封安装后颜色不变
- [ ] 沙包等塔防装置：没有「重新打包」；原版「拆除」「移动」照常
- [ ] 机器人正在往柜子里放东西时点打包：不拦截，记录实际表现

`## 玄关木箱`
- [ ] 点选玄关的待安装木箱：弹窗末尾出现「重新打包」
- [ ] 点击：角色走到木箱处，木箱消失，背包里出现包裹
- [ ] 灾前家具店买来、还能退货的木箱：弹窗只有「安装」「退货」，没有「重新打包」
- [ ] 门口塑料袋：没有「重新打包」

spec §10 校准点 C5、C8 涉及的家具类型（冰箱、粉碎机、压制机、燃料、成品 / 火锅、老鼠笼、花瓶）在 `## 已安装家具` 下各有一行核对项；C3 单列为 `## 发版前必须确认`。

- [ ] **Step 5: 复核**

对照 spec §5.1（只判被点中的这一件、只判一次）、§5.2 两张清单、§6（文案、图标、置灰、不显示按钮的情况）、ADR-0002 决策 3–6。

提交点：`RepackButtons.cs`、`VERIFY.md` → `feat：布局模式与玄关木箱弹窗的重新打包按钮`

---

### Task 6: 文档与发版脚手架

**Files:**
- Create: `SurvivalLog.FurnitureRepack/DESIGN.md`、`SurvivalLog.FurnitureRepack/CHANGELOG.md`
- Create: `README.md`、`ReleaseREADME.md`、`release.ps1`（仓根）
- Modify: `SurvivalLog.FurnitureRepack/VERIFY.md`

- [ ] **Step 1: 写 `CHANGELOG.md`**

首部三行引用照 `TrapPickup/SurvivalLog.TrapPickup/CHANGELOG.md`（mod 名、仓名、csproj 路径换成 FurnitureRepack）。唯一版本节（版本号与日期由作者发版时填）：

```markdown
## v<版本号>（<发版日期>，新 MOD：家具重新打包）

- **新增**：布局模式选中已安装家具、点选玄关待安装木箱，弹窗多一项「重新打包」，角色走过去把家具打回未拆封的包裹，默认进背包，背包放不下掉在脚边。
- **新增**：柜子没清空、家具上有进行中的事件或正在加工时，按钮置灰并说明原因。
```

- [ ] **Step 2: 写 `DESIGN.md`**

首部三行照 `TrapPickup/SurvivalLog.TrapPickup/DESIGN.md:3-5`（第一行换成功能一句话；第二行指向 spec，并注明两份 ADR）。小节顺序照抄：
- `## 1. 机制`：spec §4.1 的做法、分流只认动作 id、只在点中时判一次、先给包裹后移除。
- `## 2. 实现`：部件 / 文件 / 职责表（spec §8）；`### 执行（RepackExecutor.Pack）` 列 spec §5.2 的五个分支；`### cfg 配置表`（两条 cfg）。
- `## 3. 契约（改前必读）`：表行形态（spec §7 两行及形态检查）、分流条件、按钮字段与文案原文、两张判定清单（spec §5.2 `Busy` / `HasContents`）。
- `## 4. 依赖`：spec §12 全文。
- `## 5. 已知边界`：spec §10 校准点（含「不成立时怎么办」）与 §11 降级。
- `## 6. 迭代维护清单`：改挂点或表行 → 同步 spec、ADR 与本文；登记套件时写 `suite/tools/gamekb/moddeps.json`；实机校准点有结论后从本文与 spec 移除。

- [ ] **Step 3: 写两份 README**

`README.md`（仓根）小节照 `TrapPickup/README.md`：这是干什么的、功能清单、安全与还原、安装与卸载、配置说明、English。`ReleaseREADME.md` 小节照 `TrapPickup/ReleaseREADME.md`：功能、安装、配置、怎么知道生效了、注意事项、卸载。内容只取 spec §1、§2、§6；注意事项写清：柜子要先清空、有事件或加工中不能打包、防御设施与没有对应包裹的家具不支持、染色家具打回同色包裹、不改存档。作者署名行照抄。

- [ ] **Step 4: 复制 `release.ps1`**

从 `E:/Game/Mod/survivallog-mods/TrapPickup/release.ps1` 原样复制到仓根，不修改。
Run: `cmp` 两文件。Expected: 无输出。

- [ ] **Step 5: `VERIFY.md` 追加 `## 开关与共存`**

- [ ] `General.Enabled = false` 重启：两处弹窗都没有「重新打包」，日志无报错
- [ ] 与 QuickAction、CabinetEverywhere、TrapPickup、EndlessGuard、RedAlertTowers 同装：启动不闪退，各自功能正常
- [ ] QuickAction 的「房屋维护」时长对「重新打包中…」同样生效

- [ ] **Step 6: 打包演练**

Run:
```bash
powershell -NoProfile -ExecutionPolicy Bypass -File "E:/Game/Mod/survivallog-mods/FurnitureRepack/release.ps1" -PackageOnly
```
Expected: 末行 `package-only done: …SurvivalLog.FurnitureRepack_v0.1.0.zip`（版本号随 csproj 占位值）；zip 内含 `BepInEx/plugins/SurvivalLog.FurnitureRepack.dll` 与 `README.md`，不含 cfg。该步骤不触网、不建 tag、不过 git 闸门。

- [ ] **Step 7: 复核**

文档里的界面名、按钮名、开关名与源码逐字一致；DESIGN.md 的依赖清单与 spec §12 一致。

提交点：`DESIGN.md`、`CHANGELOG.md`、`README.md`、`ReleaseREADME.md`、`release.ps1`、`VERIFY.md` → `docs：FurnitureRepack 设计文档、更新日志与发版脚手架`

---

### Task 7: 装机验证与校准（作者执行）

**Files:**
- Modify（按核对结果）: `SurvivalLog.FurnitureRepack/VERIFY.md`；校准命中时改 `RepackExecutor.cs` / `RepackButtons.cs`

本任务无法自动化：需要作者进游戏操作。代理只负责部署与按反馈修正。

- [ ] **Step 1: 部署**

用 `tasklist` 原始输出确认 SurvivalLog.exe 未运行（GBK 控制台下不要用 `grep` 判断进程）；把 `bin/Release/SurvivalLog.FurnitureRepack.dll` 拷到 `E:\SteamLibrary\steamapps\common\Survival Log\BepInEx\plugins\`。游戏在运行则停在此处，交作者处理。

- [ ] **Step 2: 作者按 `VERIFY.md` 逐项核对**

启动方式：`powershell Start-Process 'steam://rungameid/4164790'`。记录每项通过 / 不通过，以及日志里的 `[FurnitureRepack] …` 行。

- [ ] **Step 3: 按 spec §10 校准点修正**

每个命中的校准点单独走一轮「改 → 标准构建 → 部署 → 复测 → 复核」：
- C1（木箱作为动作目标时原版不走路或不播放动作）：木箱改为原地即时打包（与原版木箱拆除一致）。
- C2（置灰按钮点了仍然执行）：按钮直接不显示。
- C3（没装 mod 时读带残留 99402 的存档出问题）：README 注明「打包途中不要存档退出」。
- C4（进度条显示的是名称键而不是「重新打包中…」）：调整名称键 / 本地文本的写法。
- C5（托盘里的物品用 `GetItemDataList(托盘 owner)` 取不到）：托盘改用原版待取清单（`OnShredderTakeAll` 同款）。
- C6（点击后布局模式没退出、头顶名牌或取消按钮残留）：给 `Reducer_Web_SelectMenu.HandleBtnClick` 加 prefix，点击「重新打包」时自行退出布局模式。
- C7（入包时包裹被自动「拆封」）：改用 `ItemManager.AddItem` 的 8 参重载。
- C8（某类家具该拦没拦）：往 `Busy` / `HasContents` 补那一项。
- C9（同类型家具被连带置灰）：检查判定里是否混进了按配置 id 的查询。
- C11（灾前章节里打包的走路、进度条、耗时与原版拆除不一致）：让 99402 对齐官方在灾前换用的那一行（205）的 `IsStop`。
- C12–C14（Task 8 的合成包裹：背包显示、拆封还原、带包裹存档后读档）：见 spec §10。

---

### Task 8: 无包裹家具合成专属包裹（v2.0–v2.2，ADR-0003）

**背景：** 作者实机反馈开局自带的「中型置物架」（配置 403）没有按钮。根因是它在游戏表里没有包裹物品；可拆除而无官方包裹的家具共 605 种，其中 444 种有木箱模型，444 种里 20 种槽位为 0（原版槽位表没有 0）。本任务给其余 424 种合成专属包裹。

**Files:**
- Create: `SurvivalLog.FurnitureRepack/RepackPackages.cs`
- Modify: `RepackTables.cs`（克隆改为反射照抄，供两处共用）、`RepackExecutor.cs`（`ResolvePackage` 末尾查合成表）、`RepackButtons.cs`（两处「没有包裹就不显示」加一条「或合成表里有」）
- Modify（文档）: `README.md`、`ReleaseREADME.md`、`DESIGN.md`、`VERIFY.md`、`CHANGELOG.md`、`modcenter.json`

**依据：** spec v2.2 §3.1、§3.11、§4.4、§7、§10–§12。写代码前在 12-05 快照上核对：`ConfigManager.InitTowerWaveRewardTiers`（0x301D420）是 `<Initialize>d__256.MoveNext` 的最后一次调用且唯一调用方；`Config_Item` 除 `MainKey` 外全部 `{ get; set; }`，List 属性只有 `Size` / `It_Rot_Product_Id` / `OverdueDebuff` / `DebuffPow`（都是 `List<int>`）；`Config_Furniture` 的 `Name` / `Name_Local` / `BagResName` / `ICON` / `RemoveFunc` 可读。

- [ ] **Step 1: 就绪挂点**

  `[HarmonyPatch(typeof(ConfigManager), "InitTowerWaveRewardTiers")]` 的 postfix：`RepackTables.Patched` 为真时调 `RepackPackages.InjectAll()`。随现有 `PatchAll` 一起挂，挂不上则整个 mod 不生效（与另外 4 个补丁同进退）。

- [ ] **Step 2: 启动注入 `RepackPackages.InjectAll`**

  整个方法体包在 try/catch 里（ADR-0003 第 6 条，全 mod 第二处 try/catch）；失败时清空合成表、记一条带异常全文的 `LogError`，官方包裹照常。
  0. 开头清空合成表：`Initialize` 的重试路径（`WebUILayer.LogInitFailure`）会再进来一次。字典若是新建的就重新写入；万一还是同一批，就认出上一轮写入的行（物品 id = 99400000 + 目标家具、Category 14），只重新登记。
  1. 取 `cm._Config_Furniture_Dict` / `_Config_Item_Dict` / `_Config_Action_Dict` 和模板行 `14005`、模板动作 `100014005`；任一取不到 → 记警告后返回。
  2. 本 mod 自己扫一遍物品字典，收齐 `TargetFurnitureID > 0` 的行指向的家具 id（与原版映射的收录条件相同；上一轮自己写入的行不算）。**不调** `GetFurniturePackageItemIds`：调一次就会把原版缓存表当场建好，其他 mod 稍后注入的包裹（箭塔、光棱塔）进不去，它们的木箱会没有按钮。
  3. `foreach` 家具字典：`RemoveFunc` 为空 → 跳过；`SlotType == 0` → 跳过（20 种，原版槽位表没有 0，拆封后大概率没处安装）；`BagResName` 为空 → 跳过；上一步的集合里有它 → 跳过。
  4. 其余每种家具合成两行，先动作行、后物品行：物品 `99400000 + 家具 id`，动作 `100000000 + 物品 id`。合成表 `Items[家具 id] = 物品 id`。物品 id 或动作 id 已被别的行占着（物品行不是本 mod 的，或动作 id 已存在而物品行不是本 mod 的）→ 跳过这一种，警告一次。
  5. 结束时 `LogInfo` 一行：合成 N 种。

- [ ] **Step 3: 克隆与改写**

  `RepackTables` 里把手写属性清单的 `CloneAction` 换成反射照抄 `Clone<T>(src)`：`typeof(T).GetProperties(Public | Instance | DeclaredOnly)`，只拷可读可写的，`List<int>` / `List<float>` 新建实例逐元素拷。99402 与合成动作、合成物品三处共用。
  - 物品行改：`ID`、`ItemName` / `ItemName_Local`（家具 `Name_Local` +「包裹」；表里没有 `Name_Local` 为空的可合成家具，不另做退路）、`ItemDes2` / `ItemDes2_Local`「重新打包生成的包裹，拆封后以木箱形式送到玄关」、`TargetFurnitureID`、`Icon` / `WebIcon`（家具 `ICON` 形如 `../../Res/X.png` 时取 `Assets/RuntimeAssets/Texture/X` 与原 `ICON`，否则留模板的）、`price = 0`、`TradeValue = 0`、`UseAction`。
  - 动作行改：`ID`、`Name` / `Name_Local`「拆封 XX包裹」、`NameDoing` / `NameDoing_Local`「拆封 XX包裹中…」、`WebIcon`（与物品行同一个图标）。

- [ ] **Step 4: 查找与按钮**

  - `RepackExecutor.ResolvePackage`：原版映射里取到就用；取不到 → `RepackPackages.Find(家具 id)`。
  - 两个 postfix：原来「包裹列表为空就返回」改为「列表为空且合成表里也没有才返回」。防御设施：已安装的仍按 `IsDefense` 不显示；木箱不再判防御设施。
  - `RepackPackages.Has(家具 id)` / `Find(家具 id)` 两个查表方法，不扫表。

- [ ] **Step 5: 本轮仍带诊断痕迹（不进发布）**

  沿用 `RepackDiag`（`BepInEx\FurnitureRepack_trace.txt`）：启动注入一行（模板是否取到、合成几种、异常），点中家具时打出「原版映射 N 个、合成表有没有」。作者按 `VERIFY.md` 新增的三项测过、痕迹确认后，再删掉 `RepackDiag.cs` 和全部调用、两个 postfix 的 try/catch，出干净版。

- [ ] **Step 6: 标准构建**

  退出码 `0`，0 警告 0 错误。

- [ ] **Step 7: 复核**

  对照 spec §7 逐条：ID 段、模板、改写清单、注入时机与范围；§12 的依赖清单与本轮新增的挂点、表、字段一致；README / ReleaseREADME 的「卸载」多了「先拆封合成包裹」的前提；`VERIFY.md` 有合成包裹三项与带包裹存档读档一项。

提交点：`RepackPackages.cs`、`RepackTables.cs`、`RepackExecutor.cs`、`RepackButtons.cs`、`FurnitureRepackPlugin.cs` 与文档 → `feat：无官方包裹的家具合成专属包裹`

---

### Task 9: 校准点 C6 命中——点击「重新打包」后退出布局模式（v2.4）

**背景：** 作者实机反馈，布局模式下点「重新打包」后角色行动了，但布局模式没有退出，要手动退；要求与原版「拆除」「移动」一致。重读 `Reducer_Web_SelectMenu.HandleBtnClick`（12-05 快照 0x2D03CE0）：退出布局模式的两步（`Ac_CoreUI0_ExitPlanMode.SendAction`、`Ac_CoreUI1_ExitPlanMode.SendAction`）只写在「拆除」分支里，通用分支从不退出。两个 `RA_ExitPlanMode` reducer 开头都先判 `IsPlanMode`，不在布局模式时直接返回。

**Files:**
- Modify: `SurvivalLog.FurnitureRepack/RepackButtons.cs`（新增 `PlanModeExitPatch`）
- Modify（文档）: spec v2.4、`DESIGN.md`、`README.md`、`CHANGELOG.md`

**依据：** spec v2.4 §3.4、§5.2、§6、§12。写代码前在 12-05 快照上核对：`HandleBtnClick` 只有一个同名方法；`SelectMenuBtnCache` 有 `FuncId` / `IsLocked`；`State_Web_SelectMenu.BtnCacheList` 是 `List<SelectMenuBtnCache>`；套件里没有别的 mod 挂 `HandleBtnClick` 或这两个 reducer。

- [ ] **Step 1: prefix**

  `[HarmonyPatch(typeof(Reducer_Web_SelectMenu), "HandleBtnClick")]` 的 prefix：`RepackTables.Patched` 为真、`state.BtnCacheList[index]` 存在、`FuncId == 99401`、没有 `IsLocked` → 调两个 `SendAction()`，然后放行原函数。其余情况什么都不做。不判「当前是否在布局模式」——reducer 自己判。不加 try/catch（作者规则）。

- [ ] **Step 2: 标准构建**

  退出码 `0`，0 警告 0 错误。

- [ ] **Step 3: 复核与复测**

  对照 spec §3.4 / §5.2 / §12；作者复测：布局模式下点「重新打包」→ 布局模式退出、取消按钮与提示条消失、角色走过去执行；置灰时点击只弹提示、不退出；玄关木箱弹窗里点击照常。

提交点：`RepackButtons.cs` 与文档 → `fix：点击重新打包后退出布局模式`
