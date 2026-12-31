# SurvivalLog.FurnitureRepack 设计文档

> 家具重新打包：布局模式点选已安装家具、点选玄关待安装木箱，弹窗多一项「重新打包」，角色走过去把家具打回未拆封的包裹，默认进背包。游戏里没有包裹的家具由本 mod 合成专属包裹。
> 决策记录与全部实证依据见 `docs/superpowers/specs/2026-11-29-furniture-repack-design.md`（唯一来源，冲突以 spec 为准）；取舍理由见 `docs/adr/0001-repack-via-vanilla-action-pipeline.md`、`docs/adr/0002-pack-gating-per-furniture-instance.md`、`docs/adr/0003-synthesized-package-for-packageless-furniture.md`。
> 本文档随源码存放；每次迭代改动必须同步更新。

## 1. 机制

- **复用原版拆除管线**：点「重新打包」后，派发、走路、跨楼层、动画、音效、耗时、体力全部走原版「拆除」那一套。本 mod 往两张官方表各注入一行（功能行 99401、动作行 99402 = 克隆官方拆除动作 199，效果行仍是 199），不新写动作。
- **分流水远只认动作 id**：拆除节点树里有两个效果节点挂了 Harmony prefix，当前动作是 99402 才算打包——材料节点跳过（不掉材料），移除节点先发包裹。原版拆除（199）完全不受影响。
- **先给包裹、后移除家具**：包裹没发出去（既进不了背包又掉不下来）就不移除家具。移除节点保留了原版拆除自己的「能不能拆」检查，它跑在发包裹之前。
- **两类包裹**：有官方包裹的家具用官方那一行。游戏里没有包裹的家具（开局自带、指引摆放的，如「中型置物架」）由本 mod 合成专属包裹——一行物品 + 一行拆封动作，照抄官方「中型置物架包裹」及其拆封动作，再改 ID、名称、描述、目标家具、图标，价格与交易价值归零。拆封后还原成同一件。
- **合成范围**：`RemoveFunc` 非空、物品表里没有包裹指向它、`BagResName` 非空、`SlotType` 不是 0（11-12 表基线：424 种；2026-12-05 实机注入 444 种，当前版本的表与那份快照有出入，下次表采集后复核）。没有木箱模型的家具（161 种）拆封后没有木箱；槽位为 0 的家具（20 种，望远镜、配电箱、纸箱堆等）原版槽位表里没有对应槽位，拆封后大概率没处安装——两类都不合成，也就不显示按钮。
- **两种注入时机**：功能行 99401 / 动作行 99402 按需注入——点开弹窗时才确认两行在册，不在就当场注入；行被官方清掉，下一次点击自动补上。合成包裹在配置表就绪时一次注入齐全（Harmony postfix 挂 `ConfigManager.InitTowerWaveRewardTiers`，它是 `ConfigManager.Initialize` 的最后一步），可重入。合成包裹不能按需：包裹会进存档，下一次启动读档之前表里必须已经有这一行。
- **只在点中时判一次**（作者定）：能否打包只在左键点中家具、原版生成弹窗按钮列表时判，只看被点中的这一件；不遍历全屋、不轮询、不定时，没有后台任务。动作执行时不复核；机器人正在用这件家具不拦截，该打断就打断。
- **按单件家具判**（作者定）：有事件、在加工、柜子没清空，只影响这一件，同类型的其他家具照常可以打包。
- **不做**（作者定）：不写存档、不改游戏文件、不注入 JS、不建 ticker、不做 try/catch 兜底。例外有两处：「取主角背包 owner」那一段照抄 DailySurprise 的在役写法，自带 try/catch；启动注入 `RepackPackages.InjectAll` 跑在游戏读配置的调用栈里，异常会打断游戏启动，所以包一层——出错就清空合成表、记日志，已经完整写好的行照常可用，官方包裹照常。

## 2. 实现

| 部件 | 文件 | 职责 |
|---|---|---|
| 入口 | `FurnitureRepackPlugin.cs` | cfg + `PatchAll`，成功后置 `RepackTables.Patched` |
| 表行 | `RepackTables.cs` | 功能行 / 动作行的按需注入与在册检查；`Clone<T>` 反射照抄（三处克隆共用） |
| 合成包裹 | `RepackPackages.cs` | 配置表就绪时合成物品行 + 拆封动作行；合成表的查找 |
| 执行端 | `RepackExecutor.cs` | 识别打包动作、发包裹；`SkipMaterialsPatch`、`PackPatch` 两个 prefix |
| 按钮 | `RepackButtons.cs` | `PlanModeButtonPatch`、`CrateButtonPatch` 两个 postfix；`PlanModeExitPatch` prefix（点「重新打包」时退出布局模式）；点中时的置灰判定 |

### 执行（`RepackExecutor.Pack` 与两个 prefix）

材料节点 `AE_DropFurnitureRemoveGet.Run` 的 prefix：当前动作是 99402 时跳过原函数并返回 true（不掉材料）。必须返回 true——结束序列先跑它、后跑移除节点，遇到 false 就停，发包裹的节点会执行不到。

移除节点 `AE_DisableFurniture.Run` 的 prefix（跳过原函数时把 `result` 交给节点树）：

1. 当前动作为空 → `result = true`，跳过原函数。
2. 当前动作的目标是木箱 → 先取主角的 `BuildComponent` 和木箱实例 id；取不到组件或发包裹失败 → `result = true`，跳过原函数（不动木箱）；成功 → `DestroyBagFurniture` 后 `RemovePurchased`，`result = true`，跳过原函数。原版拆除木箱还会再撤一条灾前购买的数据采集记录，本 mod 不撤，不影响玩法。
3. 目标已不存在 → `result = true`，跳过原函数。
4. `AE_DisableFurniture.CanDemolish` 为假 → `result = false`，跳过原函数（原版已弹原因，不发包裹）。
5. 发包裹失败 → `result = true`，跳过原函数（不移除家具）。
6. 发包裹成功 → 放行原函数，由原版移除家具。

发包裹 = `ResolvePackage`：先在原版映射 `GetFurniturePackageItemIds` 里取 `GetDyedPackageSlot` 与家具染色槽相等的那一行，取不到退回原色；原色也没有 → 取本 mod 为这件家具合成的包裹（`RepackPackages.Find`）→ `TryAddItemToBag` 进主角背包 → 失败则 `DropItemAtPosition` 掉在主角脚边。解析不到包裹、或入包与掉落都失败时打一条警告，不打包。

### 退出布局模式（`PlanModeExitPatch`）

原版只在「拆除」分支里退出布局模式，通用分支不退（C6 实机命中）。`Reducer_Web_SelectMenu.HandleBtnClick` 的 prefix：取 `state.BtnCacheList[index]`，`FuncId` 是 99401 且没有 `IsLocked` 时，先调 `Ac_CoreUI0_ExitPlanMode.SendAction()` 和 `Ac_CoreUI1_ExitPlanMode.SendAction()`——与原版「拆除」同一个调用点的同样两步——再放行原函数。置灰的按钮不退出，原函数只弹提示。玄关木箱弹窗不在布局模式，两个 reducer 开头就返回，是空操作。

### 合成包裹（`RepackPackages`）

- **挂点** `ConfigReadyPatch`：`ConfigManager.InitTowerWaveRewardTiers()` 的 postfix，`RepackTables.Patched` 为真才调 `InjectAll(配置单例)`。随 `PatchAll` 一起挂，挂不上则整个 mod 不生效。
- **范围** `Build`：开头清空合成表。取家具 / 物品 / 动作三张字典和模板（官方 14005 及其 `UseAction` 指向的动作行 100014005），任一取不到 → 不合成、警告一次。先扫一遍物品字典，收齐 `TargetFurnitureID > 0` 的行指向的家具 id（与原版映射的收录条件相同；本 mod 上一轮写入的行不算，免得重入时把自己的家具挡掉）；再遍历家具字典：`RemoveFunc` 为空、`SlotType == 0`、`BagResName` 为空、已被某个包裹指向 → 跳过。其余每种家具调一次 `Add`。
- **建行** `Add`：物品 id = 99400000 + 家具 id，动作 id = 100000000 + 物品 id。物品 id 上已有别人的行，或动作 id 已被占而物品行不是本 mod 的 → 跳过这种家具并警告一次。**动作行先写、物品行后写**：异常只会留下一条用不到的动作行，不会留下拆封动作悬空的物品行。
  - 动作行 = `Clone(模板动作)`，改 `ID`、`Name` / `Name_Local`「拆封 XX包裹」、`NameDoing` / `NameDoing_Local`「拆封 XX包裹中…」、`WebIcon`；`EffectConfigID` 仍是 100014005。
  - 物品行 = `Clone(模板)`，改 `ID`、`ItemName` / `ItemName_Local`（家具名 +「包裹」）、`ItemDes2` / `ItemDes2_Local`「重新打包生成的包裹，拆封后以木箱形式送到玄关」、`TargetFurnitureID`、`price = 0`、`TradeValue = 0`、`UseAction`；家具 `ICON` 形如 `../../Res/X.png` 时再改 `Icon = Assets/RuntimeAssets/Texture/X`、`WebIcon = ICON`，否则留模板的图标。占格、负重、堆叠、保质期照抄模板。
- **克隆** `RepackTables.Clone<T>`：反射照抄源行当时的全部可写属性（`Public | Instance | DeclaredOnly`），`List<int>` / `List<float>` 新建实例逐元素拷。克隆出来的 99402、合成动作、合成物品三处共用，游戏给行加字段不会漏。
- **不碰原版映射**：`Build` 不调 `GetFurniturePackageItemIds`。原版缓存表仍由原版在第一次用到时才建，那时合成行和其他 mod 注入的包裹行（箭塔、光棱塔等）都已在物品表里，点击时都能从原版映射查到；合成表 `Items` 是映射里查不到时的退路。若在启动注入里调一次原版映射，缓存表会当场建好，稍后注入的包裹行进不去，它们的木箱会没有按钮。
- **可重入**：`Initialize` 的重试路径（`WebUILayer.LogInitFailure`）会再进来一次。字典是新建的就重新写入；万一还是同一批字典，本 mod 上一轮写入的行按「物品 id = 99400000 + 目标家具、Category 14」认出来，不重复写，只重新登记。
- **查找** `Has(家具 id)` / `Find(家具 id)`：只查合成表，不扫表。

### 点中时的置灰判定（`RepackButtons.LockTip`）

只在点中家具时调用一次，依次判，命中即返回提示：

- 忙 → 「有进行中的事件，暂不能打包」：进行中的事件里有一件正等着它（`DynamicEventArgs.WaitingFurnitureInstanceId` 等于它的实例 id）；它在烹饪 / 染色 / 酿造 / 粉碎 / 压制中。
- 容器没清空 → 「请先清空容器」：主背包、粉碎机或压制机托盘、燃料、待取成品、火锅、老鼠笼、水族箱、花瓶。
- 原版「拆除」自己置灰的条件（种植中、机器人忙、设备使用中、架上有摆件等）：「重新打包」沿用「拆除」按钮的置灰与提示。

### cfg 配置表

| 节.键 | 默认 | 说明 |
|---|---|---|
| General.Enabled | true | 总开关（关闭=不加按钮不注入；重启生效） |
| Debug.Verbose | false | 每次打包打一行明细 |

## 3. 契约（改前必读）

- 按需注入的两行：`Config_FurnitureFunc 99401`（`FuncType = 2`，`ActionIds = [99402]`，无确认框）；`Config_Action 99402`（克隆官方 199 的当时值，只改 ID、名称「重新打包」「重新打包中…」、图标，`EffectConfigID` 仍为 199）。任何一行已存在且形态不对，就不注入、不加按钮，并在日志里警告一次（每次启动只打一条）。ID 取套件托管段 994xx。
- 合成的两行：`Config_Item`（99400000 + 家具 id，落在 99400001..99490002）与 `Config_Action`（100000000 + 物品 id，落在 199400001..199490002，沿用官方「10 亿 + 物品 id」规则）。字段以官方 14005 / 100014005 当时的值为底，只改 §2 列出的那些。官方物品 id 目前最大 70152、动作 id 最大 100070152，两段都空着。
- 合成包裹的标记是描述里的「重新打包生成」。不同型号的家具可能同名，包裹也会同名、图标也可能相同（合成范围里 72 组同名；另有 30 个与官方包裹同名同图标）。各对各的家具，不会弄混。
- 分流条件：当前动作 `ActionId == 99402`。
- 按钮包裹来源：先原版映射（同色优先，退回原色），再合成表。两个来源都没有 → 不显示按钮。
- 按钮：`FurnitureFuncId = 99401`，`BtnType = FurnitureFunc`，名称「重新打包」，提示「打回未拆封的包裹，放进背包」，图标 `../../Res/icon/zhengliwupin.png`。已安装家具的按钮只加在布局模式的列表里（`Furniture.BuildPlanModeBtnDataList`）；玄关木箱的加在 `BagFurniture.BuildBtnDataList`。
- 不显示按钮：既没有官方包裹、也合成不了的家具（没有木箱模型，或槽位为 0）；已安装的防御设施（门 / 窗 / 塔防装置，`SlotType` 8 / 9 / 10）——它们的木箱不受这条限制；布局模式列表里没有「拆除」按钮的家具；门口塑料袋（`IsDoorBox`）；弹窗里已有「退货」（1607）的木箱。
- 补丁没挂全就不加按钮：各 postfix 以 `RepackTables.Patched` 为门，它在 `PatchAll()` 成功返回后才置真。

## 4. 依赖

Harmony（6 处）：
- `Furniture.BuildPlanModeBtnDataList()` postfix
- `BagFurniture.BuildBtnDataList(HashSet<int>)` postfix
- `Reducer_Web_SelectMenu.HandleBtnClick(int, State_Web_SelectMenu, State_Data_WorldState, bool)` prefix
- `AE_DropFurnitureRemoveGet.Run(EffectBtArgs)` prefix
- `AE_DisableFurniture.Run(EffectBtArgs)` prefix
- `ConfigManager.InitTowerWaveRewardTiers()` postfix

表 / 字段：`ConfigManager._Config_FurnitureFunc_Dict`、`_Config_Action_Dict`、`_Config_Item_Dict`、`_Config_Furniture_Dict`；`Config_FurnitureFunc` / `Config_Action` / `Config_Item` 的可写属性；`Config_Furniture`（SlotType / RemoveFunc / BagResName / ICON / Name_Local）。退出布局模式用到：`State_Web_SelectMenu.BtnCacheList`、`SelectMenuBtnCache.FuncId / IsLocked`、`Ac_CoreUI0_ExitPlanMode.SendAction`、`Ac_CoreUI1_ExitPlanMode.SendAction`。

存在性核对（2026-12-05 在 gamekb `2026-12-05_27111138` 复核，全部在册）：`ConfigManager.Get_Config_Furniture / Get_Config_Action / Get_Config_Item / GetFurniturePackageItemIds / GetDyedPackageSlot / InitTowerWaveRewardTiers`；`AE_DisableFurniture.CanDemolish`；`ItemManager.GetItemDataList / TryAddItemToBag`；`DropItemManager.DropItemAtPosition`；`BuildComponent.DestroyBagFurniture / RemovePurchased`；`AgentManager.GetAgent / GetLeadingRole`；`AgentTools.GetAgentComponent<T>`；`TransformComponent.Position`；`BaseEntity.InstanceId`；`ActionManager.GetActionSource`；`AgentActionSource.CurrentAction`；`AgentAction.ActionId / TargetId`；`EffectBtArgs.OwnerId`；`BattleSelectBtnData`（Index / FurnitureFuncId / BtnType / IsVisible / IsLocked / LockTipText / BtnName / BtnTips / BtnIcon）；`BattleSelectBtnType`；枚举 `CookingState` / `VaseState`；`BaseAgent.AgentConfigId`；`BagFurniture`（FurnitureConfigId / DyeSlot / IsDoorBox）；`Furniture`（DyeSlot / GetShredderTrayOwnerId / GetCompressorTrayOwnerId）；判定清单用到的：`BattleLogicWorld._DynamicEventManager`、`DynamicEventManager.CurrentArgsDict`、`DynamicEventArgs.WaitingFurnitureInstanceId`、`CookingComponent`（State / HasPendingProduct / GetFuelSlots / HasHotPotFood）、`DyeComponent.IsIdle`、`BrewComponent.IsIdle`、`ShredderComponent.IsBusy`、`CompressorComponent.IsBusy / GetPendingGroups`、`GeneratorFuelComponent.GetFuelSlots`、`RatCageComponent.GetMice`、`AquariumComponent.GetFish`、`VaseComponent.State`。主角背包 owner 取自 Redux `State_Data_Player.PlayerId`（写法同 DailySurprise `EligibilityChecker.PlayerBagOwnerId`）。

## 5. 已知边界

实机已确认（2026-12-05 13:23–13:27，诊断版痕迹，spec v2.3）：
- 配置表就绪挂点按时触发，注入 444 种、888 行，反射照抄无异常（原 C15，已从校准点移除）。
- 合成包裹的整条环路：383「储物柜」重新打包 → 材料没掉、包裹 99400383 进背包、家具移除 → 拆封 → 玄关出现这件家具的木箱 → 木箱弹窗里有「重新打包」。
- 403「中型置物架」及其同型号出按钮；柜里有东西时置灰并提示「请先清空容器」。机械电锯（36004）、酿酒桶（66001）的木箱出按钮。

实机校准点（spec §10，未实机确认前不得当作事实引用）：
- C1：木箱作为动作目标时原版正常走路、播放动作。不成立则木箱改为原地即时打包。
- C2：通用分支下置灰按钮点击只弹提示、不执行。不成立则按钮直接不显示。
- C3：存档时队列里残留的 99402，在没装 mod 的原版里被安全丢弃。不成立则在 README 注明「打包途中不要存档退出」。
- C4：进度条与行为回显显示「重新打包中…」而非键名。不成立则调整名称键 / 本地文本的写法。
- C5：粉碎机 / 压制机托盘里的物品能用 `GetItemDataList` 取到。不成立则托盘改用原版待取清单。
- C6：已命中（2026-12-05 作者实机：行动触发了但布局模式不退出），已按预案加 `HandleBtnClick` prefix，待复测：点击后布局模式退出、取消按钮与提示条不残留。复测不通过则改挂在 `ExecuteSelectMenuFunction` 上。
- C7：入包不会把包裹自动「拆封」。不成立则改用 `ItemManager.AddItem` 的 8 参重载。
- C8：两张判定清单覆盖了实机上所有会让打包出问题的情形。不成立则补判定。
- C9：同类型两件家具只有一件被拦。不成立则检查判定里是否混进了按配置 id 的查询。
- C11：灾前章节里打包的走路、进度条、耗时与原版拆除一致（原版派发时会把 199 换成只差 `IsStop` 的另一行，克隆行不在这次替换里）。不成立则让 99402 对齐那一行的 `IsStop`。
- C12：合成包裹在背包与地上的显示正常，拆封进度条显示「拆封 XX包裹中…」。合成图标里有 99 个贴图路径原版没有任何包裹当 `Icon` 用过（289 种家具，含 403 的图标）；这些贴图在游戏的 WebUI 资源目录里都有同名文件（已逐个核对），资源路径能否加载未经实机确认。不成立则调整图标或名称键的写法。
- C13：合成包裹拆封出的木箱能装回去，还是同一件家具（383 → 383）；拆封出木箱这一步 2026-12-05 已确认。不成立则按安装流程实际读取的字段补。
- C14：背包里带着合成包裹存档、重启、读档，包裹还在且显示正常（启动注入先于读档）。不成立则把启动注入改挂到更早的位置。
- C16：槽位为 0 的家具确实无法从木箱安装（所以不合成）。若实测能装回去，就在合成范围里放开这 20 种。
- C3 同时是发版闸门：通过前，「删 dll 即还原」只对「打包途中没有存档退出」成立。

降级与卸载：
- 游戏更新改了拆除节点树或效果类名、或改了 `InitTowerWaveRewardTiers` → 补丁挂不上，`Patched` 不置真，不加按钮，日志报错。
- 游戏更新占用了 99401 / 99402 → 形态不是本 mod 的，不注入、不加按钮。
- 游戏更新改了模板行 14005 / 100014005，或启动时三张字典还没就绪 → 不合成包裹，警告一次，官方包裹照常。
- 游戏更新往 99400000 + 家具 id 或 199400001 起的动作段放了行 → 物品行的目标家具对不上、或动作 id 被占，就跳过这一种家具，警告一次。
- 启动注入抛异常 → 清空合成表、`LogError`，已完整写好的行照常可用，官方包裹照常，不打断游戏启动；动作行先于物品行写入，不会留下拆封动作悬空的物品行。
- 游戏更新新增带存储或加工的家具类型 → 新组件不在清单里，打包时不会拦，需要补判定。
- 入包与掉落都失败 → 不发包裹、不移除家具。
- **卸载或关闭总开关前要先拆封合成包裹**：它们的配置行每次启动由本 mod 注入，卸载或关掉之后留在存档里就是没有配置的物品（README / ReleaseREADME / modcenter 已写明）。
- 染色过的无包裹家具打回后是原色（合成表里只有原色包裹）。
- 槽位为 0 的 20 种家具、没有木箱模型的 161 种家具不能重新打包，只能原版拆除。

## 6. 迭代维护清单

- 改挂点、表行或按钮字段 → 同步 spec §3 / §7 / §12、ADR 与本文 §3 / §4；登记套件时写 `suite/tools/gamekb/moddeps.json`。
- 改合成规则（范围、模板、ID 段、改写清单）→ 同步 spec §3.1 / §4.4 / §7、ADR-0003 与本文 §1 / §2 / §3。
- 改判定清单 → 同步 spec §5 与 ADR-0002。
- 实机校准点有结论后 → 从本文 §5 与 spec §10 移除，结论写进 §1。
