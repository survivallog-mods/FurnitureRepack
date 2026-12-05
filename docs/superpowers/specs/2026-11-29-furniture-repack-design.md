# SurvivalLog.FurnitureRepack — 家具重新打包（设计文档）

日期：2026-11-29（v2.4 修订于 2026-12-05） ｜ 状态：已确认（2026-12-05 作者确认保持现状）｜ 目标版本：v0.1.0 预览版（作者定）

关联决策：`docs/adr/0001-repack-via-vanilla-action-pipeline.md`、`docs/adr/0002-pack-gating-per-furniture-instance.md`、`docs/adr/0003-synthesized-package-for-packageless-furniture.md`

依据：gamekb `2026-11-19_new`（dump.cs 行号、反汇编二进制）、`2026-11-12_26615062`（tables）、本机 `StreamingAssets\WebUI\UI\SelectMenu\SelectMenu.html`、本机 interop `BepInEx\interop\HotUpdate.dll`（§12 成员已在新版 interop 逐名核对，128 项全部在册）。

版本基线：
- 游戏已于 2026-12-03 更新到 build 27111138。2026-12-05 已同步 gamekb 快照 `2026-12-05_27111138`：§12 的 43 项成员签名、§3 的五处反汇编结论（`AE_DisableFurniture.Run` 无条件调 `DemolishFurniture`、拆除节点树含两个分流节点、`HandleBtnClick` 通用分支、两个按钮列表函数各只有一个调用方、`GetAttackerAndTarget` 取 `args.OwnerId`）已在新快照上复核一致，套件 modcompat 全绿。
- 正文里的 dump.cs 行号与 RVA 仍是 11-19 快照（`2026-11-19_new`）的，查证时按成员名到新快照里找。
- 表数据基线仍是 11-12：新快照的表采集要带 `-AutoProbe` 启动游戏，尚未执行。
- v2.0 新增的两处反汇编结论取自 12-05 快照：`ConfigManager.Initialize` 的收尾步骤（§3.11）、`GetFurniturePackageItemIds` 读缓存表（§3.1）。

决策来源说明：带「作者定」的条目出自 2026-11-29 至 12-04 的对话（附录 A）；其余为助手取舍，已在附录 B 列出供核对。

修订记录：
- v1.1：实施者视角审阅后补充 §3.5 / §5——`AE_DisableFurniture.Run` 调 `DemolishFurniture` 不以 `RemoveFunc` 为条件，家具分支「先发包裹、再放行原函数」成立。
- v1.2：作者指出两条说法不实，已删除（「有耐久的家具打包后耐久回满」「烹饪等级 / 已解锁食谱会丢失」）。补 §3.9 核实结果：带耐久的只有门、窗、塔防装置；烹饪数据属于主角。塔防装置不显示按钮。
- v1.3：按作者规则重写拦截条件——烹饪进行中、家具有进行中的事件、容器未清空均不允许打包。补 §3.10 原版依据（动态事件查询、`IsFurnitureInAction`、各加工组件状态、各存储 owner），§5 改为 `Busy` / `HasContents` 两张清单。
- v1.4：按作者要求，拦截改为只针对被打包的那一件家具实例。事件判定从「按家具配置 id」换成「按事件实例上记着的家具实例 id」（§3.10、§5）。注明游戏 12-03 更新后的证据基线。新增 ADR-0001、ADR-0002。
- v1.5：按作者补充写明判定时机——只在左键点中家具、原版生成弹窗按钮列表时判，且只判选中的那一件；不全屋扫、不轮询、不定时（§5.1）。据此去掉「排队动作」一项；表行注入从定时巡检改为点击时按需注入，整个 mod 不再有后台任务（§7、§8）。
- v1.6：按作者要求去掉动作执行时的复核，只在点中家具时判一次；机器人正在用这件家具时不拦截，`Busy` 里去掉「其他角色的动作」「机器人坞上有机器人」两项（§3.10、§5）。保留的只有原版拆除自己的 `CanDemolish`，用来保证不会出现「包裹发了、家具没移除」。
- v1.7（2026-12-05）：实施 Task 1 的结论——gamekb 已同步到 `2026-12-05_27111138`，43 项签名与五处反汇编结论在新快照复核一致；校准点 C10 已有结论，从 §10 移除。
- v1.8（2026-12-05）：实施 Task 4–6 的审阅结论——材料节点在打包时必须返回 true，否则发包裹的节点执行不到（§5.2 订正，原「不依赖两个节点的先后」不成立）；木箱分支改为「发包裹成功后才移除」；§12 依赖清单按最终代码补齐；新增校准点 C11（灾前的 `IsStop` 差异）。
- v1.9（2026-12-05）：整体审阅后——防御设施的判定统一为门 / 窗 / 塔防装置三种槽位，未拆封的木箱同样不显示按钮（§6）；工程结构里去掉已不存在的「复核」。
- v2.0（2026-12-05）：作者实机反馈后的范围变更——开局自带的「中型置物架」（配置 403）在布局模式下没有按钮，根因是它在游戏表里没有包裹物品（605 种可拆除家具同样如此）。改为：没有官方包裹、但有木箱模型的可拆除家具，由本 mod 合成专属包裹（物品行 + 拆封动作行），拆封后还原成同一件（§2、§3.1、§3.11、§4.4、§7）。合成包裹会进存档，所以注入时机从「按需」改为「配置表就绪时一次注入齐全」（§7、§8）。防御设施的木箱放开（§6）。决策记录见 ADR-0003。
- v2.1（2026-12-05）：独立审阅后——启动注入不再调用原版的包裹映射。否则原版缓存表会在这一刻被提前建好，其他 mod 稍后注入的包裹（箭塔、光棱塔）进不去，它们的木箱会没有按钮（§3.11、§7）。槽位为 0 的 20 种家具不合成（原版槽位表只有 1–10，拆封后大概率没处安装，§4.4、§6）。启动注入改为可重入（`Initialize` 的重试路径会再调一次）。ID 段、`Config_Item` 可写属性数订正（§7）。
- v2.2（2026-12-05）：第二轮复核后——启动注入判断「有没有官方包裹」只看 `TargetFurnitureID > 0`，与原版映射逐字一致；重入时认得出上一轮自己写入的行，合成表照常重建；合成行先写动作行、后写物品行，异常不会留下拆封动作悬空的包裹（§7、§11）。「箭塔等 mod 晚于 `Initialize` 收尾注入」是未验证的时序，改写为「不论先后」（§3.11）。
- v2.3（2026-12-05）：实机痕迹的结论——配置表就绪挂点在游戏里按时触发，注入 444 种、888 行，无异常；合成包裹的整条环路跑通：383「储物柜」重新打包 → 包裹 99400383 进背包 → 拆封 → 玄关木箱 → 木箱弹窗里又有「重新打包」；403「中型置物架」出按钮（柜里有东西时置灰）；机械电锯木箱出按钮。C15 移除，C13 收窄为「装回去是同一件」（§10）。实机注入数 444 与 11-12 表基线算出的 424 不一致，记为表基线出入（§7）。诊断代码已删，干净版构建通过。
- v2.4（2026-12-05）：作者实机反馈——布局模式下点「重新打包」后角色行动了，但布局模式没有退出，要手动退。校准点 C6 命中。重读 `HandleBtnClick`（12-05 快照）订正 §3.4：退出布局模式的两步只写在「拆除」分支里，通用分支从不退出，v1.x 对通用分支的描述有误。处理：给 `Reducer_Web_SelectMenu.HandleBtnClick` 加 prefix，点到 99401 且未置灰时先补上「拆除」那两步（§5.2、§6、§8、§11、§12）。

---

## 1. 意图与动机

家具一旦拆封安装，原版只有「拆除」（只返还部分材料）和「移动」。本 mod 补一条反向通路：已安装家具、玄关待安装木箱都能「重新打包」回未拆封的包裹物品。包裹默认进背包，之后可以照常拆封安装、存放或出售。

游戏表里没有包裹物品的家具（开局自带、指引摆放的，如作者的「中型置物架」）一并支持：本 mod 为它合成专属包裹，拆封后还原成同一件（v2.0，ADR-0003）。

## 2. 目标 / 非目标 / 反目标

**目标**
- 布局模式选中已安装家具 → 弹窗末尾多一项「重新打包」。
- 玄关待安装木箱的弹窗（点击木箱直接弹出，不进布局模式）→ 末尾多一项「重新打包」。
- 点击后与原版「拆除」同一套流程：角色自动走到目标处执行打包动作，动作完成后家具变回包裹并进背包；背包放不下则掉在脚边。
- 家具有进行中的事件（含烹饪进行中），或任何容器未清空，都不允许打包。判定只针对被打包的那一件家具：一件家具有事件，不影响同类型的其他家具。只在左键点中它的时候判一次。
- 染色家具还原为同色包裹。
- 游戏表里没有包裹物品的家具（如开局自带的「中型置物架」）同样可以重新打包：打回本 mod 为它合成的专属包裹，拆封后还原成同一件。

**非目标**
- 不借同名家具的官方包裹——同名多半是不同型号（§3.1）。
- 不给没有木箱模型（`BagResName` 为空）或槽位为 0 的家具合成包裹：前者拆封后没有木箱可用（161 种），后者原版槽位表里没有对应槽位、大概率没处安装（20 种）。
- 不为合成包裹另造效果行：官方效果行全部同构，沿用模板那条（§3.1）。
- 不改原版拆除 / 移动 / 安装 / 拆封的表现。
- 不做批量打包、不做快捷键。
- 不写存档字段、不改磁盘上的任何游戏文件。

**反目标（做成了也算失败）**
- 家具或包裹丢失、复制。
- 让原版拆除变成打包，或让打包变成拆除。
- 注入失败导致弹窗或动作系统崩溃。

## 3. 事实依据（已核实）

### 3.1 包裹是物品，木箱是 agent
- 「XX包裹」是 `Config_Item` 里 `Category = 14` 的物品（732 行），`TargetFurnitureID` 指向家具。染色变体各占一行（原色 + 8 色）。
- 拆封 = 使用动作「拆封 XX包裹」→ `AE_GenerateBagFurniture.Run`（dump.cs:395044，反汇编）：校验 Category==14 → `BuildComponent.CreateBagFurniture(TargetFurnitureID, 主角位置)` 在玄关空包裹位生成 `BagFurniture` → 带上染色槽 → `ItemManager.CostItem` 扣 1 个。
- `BagFurniture`（384410）就是玄关的待安装木箱，由主角 `BuildComponent.PackagePointMap` 登记。
- 覆盖率（表 11-12）：1558 行家具里只有 116 种有官方包裹物品，其中 107 种可拆除——灾后家具店在售的全部（燃料炉 801 除外）、全部花盆、战利品家具。可拆除而没有官方包裹的有 605 种：开局自带与指引摆放的家具、商店货架、卫生间器具、杂物。作者的「中型置物架」是 403（指引家具，`GuidanceFurniture` 9558）。这 605 种里 444 种有木箱模型（`BagResName` 非空），161 种没有。444 种里 20 种的槽位是 0（望远镜、配电箱、纸箱堆、旧报纸等指引固定点摆放的装饰）；原版槽位表 `Config_SlotType` 只有 1–10，地图槽位里也没有 0，原版带包裹的家具没有一种是槽位 0。所以最终合成的是 424 种。
- 官方 732 个包裹各带一条专属拆封动作行，id = 100000000 + 物品 id（14005 → 100014005「拆封 中型置物架包裹」），动作行再指向同号的效果行。效果行全部同构：`ConfigName "Action/Item_Generate_BagFurniture"`，只从物品行读 `TargetFurnitureID`。所以造一个包裹只要物品行 + 动作行两行，效果沿用模板那条。箭塔、光棱塔两个在役 mod 连动作行都不另造，直接复用官方拆封动作。
- 包裹图标 = 家具图标换前缀：家具 `ICON`（`../../Res/X.png`）去掉头尾，前面接 `Assets/RuntimeAssets/Texture/` 就是包裹的 `Icon`；包裹的 `WebIcon` 与家具 `ICON` 相同。官方 732 行里 713 行符合。
- 同名不等于同款：605 种里有 97 种能找到同名的带包裹家具，其中 27 种模型不同、34 种功能表不同、23 种槽位不同、18 种柜子不同（403 与 10001 的柜子、功能表、家具模型相同，木箱模型、图标、安装耗时、返还材料、图鉴登记不同）。
- 家具 → 包裹的映射原版自带：`ConfigManager.GetFurniturePackageItemIds(furnitureId)`（55869）读的是缓存表 `_furnitureToPackageItems`，由 `EnsureObtainSourceMaps` 在第一次调用时建一次，之后只在字典被整个换掉时才重建（反汇编 12-05 快照）。所以在它建好之后才注入的包裹行进不去——本 mod 的启动注入因此不去碰它（§3.11），合成表自己记一份作退路；包裹 → 染色槽：`ConfigManager.GetDyedPackageSlot(itemId)`（55426），同样是首次调用时建的缓存表，合成包裹不在里面，查出来是 0（原色）。

### 3.2 原版已有「已安装家具 → 木箱」
`SubSlotManager.ReturnToPackage`（429040，反汇编；置物架被移除时架上摆件的回退路径）：`TryGetDemolishBlockTip` → `CreateBagFurniture`（染色槽带到木箱）→ 倒出柜内物品 → `AE_DisableFurniture.DemolishFurniture`。本 mod 不调它：它要求玄关有空位，且产物是木箱而不是背包里的物品。它说明「建木箱 / `DemolishFurniture`」就是原版认定的双向转换原语。

### 3.3 两个弹窗同源
- 木箱弹窗：点击木箱 → `BagFurniture.BuildBtnDataList`（384556，反汇编）。门口塑料袋（`IsDoorBox`）只给「整理塑料袋」1654；普通木箱给「安装」298、「退货」1607（仅 `IsPurchased` 的购买件）、「拆除」1609（不在 `DismantleBlockedPackages` 才显示）。
- 布局模式弹窗：`Furniture.BuildPlanModeBtnDataList`（386130，反汇编）。「拆除」取 `RemoveFunc[0]`（主线锚点家具不给；种植中或 `TryGetDemolishBlockTip` 命中则 `IsLocked` + 提示）；「移动」取 `MoveFunc[0]`。
- 两份列表都经 `Reducer_Web_SelectMenu.RA_Open`（211059）变成 `State_Web_SelectMenu.BtnCacheList`，由 SelectMenu.html 渲染，点击统一进 `Reducer_Web_SelectMenu.HandleBtnClick`（211077，反汇编）。
- 两个按钮列表函数各自只有一个调用方（反汇编调用方核对）：`Furniture.BuildPlanModeBtnDataList` 只被 `Furniture.ProcessSelect` 调，`BagFurniture.BuildBtnDataList` 只被 `BagFurniture.ProcessSelect` 调，都是左键点中它的那一刻。本 mod 的判定就挂在这两个函数上。已安装家具的打包按钮只加在布局模式这份列表里，普通模式的 `Furniture.BuildBtnDataList` 不碰。

### 3.4 点击 → 动作的原版管线
`Reducer_Web_SelectMenu.HandleBtnClick`（12-05 快照 0x2D03CE0，反汇编）按按钮归属分三路（v2.4 订正：v1.x 写的「通用分支会退出布局模式」不成立）：
- 「移动」（在 `MoveFunc` 里）：关弹窗，提示目标槽位，`PlanModeUI.TransitionTo` 进入搬运状态；布局模式不退出。
- 「拆除」（在 `RemoveFunc` 里）：`ConfirmInfo` 非空时先开确认框，确认回调里再做下面三步。三步依次是 `PushActionEcho` → `Ac_CoreUI0_ExitPlanMode.SendAction()`、`Ac_CoreUI1_ExitPlanMode.SendAction()` → `ExecuteSelectMenuFunction`（0x2D03350）。**退出布局模式的两步只写在这一路里。**两个 `RA_ExitPlanMode` reducer 开头都先判 `State_Web_CoreUI*.IsPlanMode`，不在布局模式时直接返回；在的时候依次做：通知 19012、`PlanModeUI.TransitionTo`、`IsPlanMode = false`、通知 6009（`EnumNotify_Action.ExitPlanMode`）、关提示条与取消按钮。
- 通用分支（其余按钮，含 99401）：`IsLocked` 则弹 `LockTip` 并结束（0x2D04C6C）；`ConfirmInfo` 非空时先开确认框；否则 `PushActionEcho` → `ExecuteSelectMenuFunction`，**不退出布局模式**。这就是作者实机看到「行动触发了、布局模式要手动退」的原因。

本 mod 的按钮走通用分支，所以自己补上「拆除」那两步：`HandleBtnClick` 的 prefix 在点到 99401 且未置灰时，先调这两个 `SendAction`，再放行原函数（v2.4）。玄关木箱弹窗不在布局模式，reducer 直接返回，是空操作。

`ExecuteSelectMenuFunction`（0x2D03350）：
- 关弹窗，通知 6027 记下点的是哪个按钮（落到 `AgentAction.ClickedFuncId`）。
- `FuncType = 2 (DoAction)`：动作列表 = `[config.ActionId] + func.ActionIds`（家具的 ActionId 都是 2「打开目标」= 走到目标），发通知 13001 `CrossFloorMainActionsRequest`，角色自动走过去逐个执行。
- 换层由原版出队校正负责（TrapPickup 设计 §3.2 同款）。

### 3.5 拆除动作 199 的节点树
`Config_Action 199`（拆除，ActionType 10，During 60，IsMoving）→ `Config_Effect 199`（`ItemStaminaStart -10`、`ConfigName "Action/Furniture_Bar_Demolish"`）→ `E_Action_Furniture_Bar_Demolish.Build`（401154，反汇编 + 元数据标注）：

```
Seq(开始): TriggerFsm · AddAgentState · StartTempSpeedUp
Seq:       CancelTempSpeedUp · DelAgentState
Seq(结束): TriggerFsm · AE_DropFurnitureRemoveGet · AE_DisableFurniture
```

- `AE_DropFurnitureRemoveGet.Run`（393460，反汇编）：目标不是 `Furniture` 时直接返回 true；`CanDemolish` 不过返回 false；否则在原地掉 `RemoveGet` 材料。
- `AE_DisableFurniture.Run`（393441，反汇编，RVA 0x31A8940）：`CanDemolish` → 把柜内物品全掉在地上 → **无条件** `DemolishFurniture`（0x31A8CE5；393447：倒出专用托盘 / 酿造瓶、电源登记、隐藏、`AgentManager.RemoveFurniture`、引导与剧情载体登记、背景音乐）→ 末尾只有一处与 `RemoveFunc` 有关的判断：`RemoveFunc[0]` 对应功能的 `ActionIds` 包含当前动作 id 时调 `FurniturePlanGuide.MarkLearned`（教学标记；`IsFromRemoveFunc` 已被内联，无调用方）。动作 99402 不在任何家具的 `RemoveFunc` 里，所以只跳过这个教学标记，移除照常发生。
- `AE_DisableFurniture.CanDemolish(Furniture)`（393450）：统一禁用判定，不通过时自己弹原因。
- 效果节点里读当前动作的原版先例：`AE_OpenAidDispatch.Run`（395335）用 `EffectBtArgsExtension.GetAttackerAndTarget(args)`（397586）取攻击者与 `Config_Action`，再经 `ActionManager.GetActionSource(agentId).CurrentAction` 读 `MatchedFuncId / ClickedFuncId`。
- 换动作行不换效果树：`Config_Effect.ConfigName` 是节点树的键（198 = Install_BagFurniture、204 = Move_Furniture 同构）。动作行只承载名称 / 时长 / 音效。

### 3.6 入包与掉落
- `ItemManager.TryAddItemToBag(owner, cfg, n, start, timeLeft, …)`（430201）：格子或负重放不下时返回 false，不产生半件。在役调用式见 DailySurprise `RewardExecutor`。owner = Redux `State_Data_Player.PlayerId`（DailySurprise `EligibilityChecker.PlayerBagOwnerId`）。
- `DropItemManager.DropItemAtPosition(cfg, n, start, timeLeft, pos)`（418912，反汇编）：取主角所在楼层，在 pos 附近随机偏移掉落，返回 bool。
- `ItemManager.GetItemDataList(ownerId)`（430156）：某家具柜内的物品。原版拆除与 `ReturnToPackage` 都用它取柜内物品。

### 3.7 运行时注入表行有先例
EndlessGuard ArrowTower（`_Config_Furniture_Dict` 等五表）、DailySurprise `TableInjector`（Event / RewardSet / Buff / Effect）。定案做法：`Cm()` 就绪 ≠ 字典就绪；哨兵 + 幂等重放；List 字段新建 Il2Cpp 实例逐元素填。本 mod 只沿用「幂等 + List 新建实例」，不用定时巡检，改成点击时按需注入（§7）。`Get_Config_FurnitureFunc` / `Get_Config_Action` 都是字典 TryGetValue（反汇编）。

没有任何在役 mod 挂本文的 Harmony 目标（moddeps.json 与各仓源码核对）；`_Config_Action_Dict` / `_Config_FurnitureFunc_Dict` 只有 QuickAction 读。

### 3.8 文案与置灰
- `ConstantTextTools.GetLocalText` → `ConfigManager.GetLocalTxt`（反汇编）：查不到的键原样返回，按钮名 / 提示可以直接写中文。
- SelectMenu.html：`.menu-btn-icon` 24px；`.menu-btn.locked` 变暗 + `cursor: not-allowed`，悬停仍出 `.menu-btn-tooltip`。

### 3.9 耐久与烹饪数据（核实）
- 全表 `isShowHP = true` 的只有 16 行：门（槽位 8）、窗（槽位 9）、塔防装置（槽位 10）。其余 1540 行的 `FurnitureHP` 是不生效的默认值。
- 门窗的 `RemoveFunc` / `MoveFunc` 都为空，布局模式里没有「拆除」「移动」；塔防装置有（299 / 1608）。
- 烹饪等级、烹饪经验、已解锁食谱属于主角的 `CookingRecordComponent`（只在 `LeadingRole.Initialize` 挂载；家具结算烹饪时读取它），不是家具自身的状态，打包不涉及。

### 3.10 「进行中」与「容器」的原版依据（核实）
- **动态事件（按实例）**：每个进行中的事件实例 `DynamicEventArgs`（419309）都记着 `WaitingFurnitureInstanceId`——这件事正等着哪一件家具；全部进行中的事件在 `DynamicEventManager.CurrentArgsDict` 里。原版 `GetWaitingMarkFurniture(args)`（420778，反汇编）就是拿这个 id 去 `AgentManager.GetAgent` 取那一件家具。所以「这件家具有没有在进行中的事件」能精确到单件。
  - 对照：原版另有 `CollectFurnitureInProgressEventIds(furnitureConfigId)`（420632，反汇编），按家具**配置 id** 查——只要事件提到这一类家具，同类型的每一件都算。原版用它（`Furniture.CanShowOnHit`）让这类家具在事件期间不可点选。本 mod 不拿它做判定。
- **其他角色的动作不查**：原版有 `ActionManager.IsFurnitureInAction(furnitureInstanceId)`（374827），能查有没有角色正对这件家具做动作，但本 mod 不用——机器人正在用这件家具时不拦截（作者定）。
- **加工状态**（各组件自带判定）：
  - `CookingComponent.State`：Idle 0 / Running 1 / Paused 2；另有 `HasPendingProduct`、`GetFuelSlots()`、`HasHotPotFood()`。原版拆除的禁用判定不查烹饪。
  - `DyeComponent.IsIdle() / IsRunning() / IsDone()`（染料桶）。
  - `BrewComponent.IsIdle() / IsBrewing() / IsDone()`（酿酒桶）。
  - `ShredderComponent.IsBusy()`（粉碎机）与 `CompressorComponent.IsBusy()`（口粮压制机）是同一个函数体：`State` 为 RUNNING 或 PAUSED。另有 `CompressorComponent.GetPendingGroups()`。
  - `PlantComponent.State`：Idle 0 / Growing 1 / Mature 2 / Withered 3 / Poor 4。原版布局模式的「拆除」在 State 不是 Idle 且不是 Poor 时置灰。
  - 充电座上的机器人交给原版禁用判定（`TryGetDemolishBlockTip` 已含「机器人坞忙」），本 mod 不另判。
- **原版禁用判定** `AE_DisableFurniture.TryGetDemolishBlockTip`（393453，反汇编）：压缩机忙、染色忙、机器人坞忙、子槽上有可见子家具、发电机 / 暖炉运行中、设备使用中。
- **容器**：
  - 主背包：owner 就是家具实例 id，用 `ItemManager.GetItemDataList(instanceId)` 取。柜子、冰箱、染料桶、酿酒桶、灶台、粉碎机料斗、压制机料仓都在这里。
  - 粉碎机托盘 `ShredderConfig.ToTrayOwner(instanceId)`、口粮压制机托盘 `CompressorConfig.ToTrayOwner(instanceId)`：各自是独立 owner，同样用 `GetItemDataList` 取。
  - 燃料：`CookingComponent.GetFuelSlots()`、`GeneratorFuelComponent.GetFuelSlots()`。
  - 老鼠笼 `RatCageComponent.GetMice()`；花瓶 `VaseComponent.State`（Empty 0 / HasFlower 1 / Withered 2）。
  - 待取成品 `CookingComponent.HasPendingProduct`、火锅剩余 `HasHotPotFood()`。

### 3.11 配置表何时就绪（核实，反汇编 12-05 快照）

- `ConfigManager.Initialize()` 的状态机 `<Initialize>d__256.MoveNext`（0x314B590）等全部表加载完以后，依次调 `OnInitLocalTxt`、`InitStoryFurnitureMap`、`InitDailyWeatherDayHourIndex`、`InitMapSlotNameMap`、`InitFurnitureSubSlotIndex`、`InitTowerWaveIndexes`、`InitTowerWaveRewardTiers`，最后一步 `InitTowerWaveRewardTiers`（0x301D420）全游戏只有这一个调用方。
- `Initialize` 有两个调用方：`GameEntrance.<EnterMain>d__0.MoveNext`（正常路径，每个进程一次）和 `WebUILayer.<LogInitFailure>d__88.MoveNext`（初始化失败后的重试）。所以挂在这个挂点上的注入必须能重入。
- `EnsureObtainSourceMaps` 这类索引不在 `Initialize` 里建，是首次用到时才建。本 mod 的启动注入不去调它：缓存表仍由原版在第一次用到时才建，那时合成行和其他 mod 注入的包裹行都已在物品表里，点击时官方包裹、其他 mod 的包裹、合成包裹都能从原版映射里查到。注入时判断「这件家具有没有官方包裹」由本 mod 自己扫一遍物品表。
- 套件里箭塔、光棱塔、磁暴线圈的表行由 0.25 秒巡检在表就绪后注入。它先于还是后于 `Initialize` 的收尾不影响结果：家具行和包裹行是同一次写入的，本 mod 不会给它们合成，包裹行在点击时都能从原版映射查到。
- 实机（2026-12-05，诊断版痕迹）：游戏 13:23:17 启动，这个 postfix 在 13:23:49 触发，注入 444 种、888 行，无异常；之后点击 403、383 时原版映射里能查到合成行（`ids = 1`），说明缓存表确实在注入之后才建。

## 4. 方案取舍

### 4.1 已安装家具怎么变成包裹
| 方案 | 取舍 | 结论 |
|---|---|---|
| A. 点按钮后 C# 直调 `DemolishFurniture` + 入包，即时生效 | 代码最少；但角色不走路，与原版拆除 / 移动手感不一致 | 弃（作者定：派发事件、走过去） |
| B. 借用原版拆除动作 199，靠 `ClickedFuncId` 识别打包 | 不加动作行；但进度条显示「拆除中…」，还要依赖按钮 id 盖章细节 | 弃 |
| C. 注入一条功能行 + 一条动作行（克隆 199），整套复用原版点击→派发→节点树管线，在两个效果节点按动作 id 分流 | 派发 / 走路 / 换层 / 动画 / 音效 / 耗体力全是原版；mod 侧没有任何「待打包」状态；进度条显示「重新打包中…」 | **选** |
| D. 注入 JS 往弹窗页加按钮，再自己发通知 | 弹窗页全游戏通用，JS 不知道选中的目标；重复造原版已有的数据通路 | 弃 |

C 的分流水远只认动作 id：当前动作是 99402 才算打包，原版拆除（199）不受影响。

### 4.2 木箱怎么打包
原版木箱「拆除」是确认后原地立即执行、不走路（`LeadingRole.OnBuildShopReturn`，386517，反汇编）。本 mod 的木箱「重新打包」与已安装家具走同一个动作（作者定：派发事件、走过去执行）。动作 199 的两个效果节点对木箱目标是空操作（类型检查），木箱 → 包裹由分流完成。

### 4.3 包裹进哪里
背包 → 放不下掉脚边（作者定）。入包发生在动作完成那一刻，所以掉落位置就是主角脚边。

### 4.4 游戏里没有包裹的家具怎么办（v2.0，ADR-0003）

| 方案 | 取舍 | 结论 |
|---|---|---|
| A. 不支持（v1.9 的非目标） | 零成本；但作者实机反馈把「开局自带的中型置物架打不了包」当成缺陷 | 弃 |
| B. 借同名家具的官方包裹 | 不加行；但同名多半是不同型号（§3.1），拆封回来的是另一件 | 弃 |
| C. 每种家具合成专属包裹：物品行 + 拆封动作行，照抄官方 14005 及其动作 100014005 再改几项 | 拆封后还原成同一件；在役先例两个（它们复用官方拆封动作）；包裹是本 mod 的物品，卸载前要先拆封 | **选** |
| C′. C 的基础上再克隆一条效果行 | 官方效果行全部同构，多一条没有意义 | 弃 |

C 的范围：`RemoveFunc` 非空、物品表里没有包裹指向它、`BagResName` 非空、`SlotType` 不是 0，共 424 种。没有木箱模型的 161 种不合成——拆封后没有木箱可用；槽位为 0 的 20 种也不合成——原版槽位表里没有 0，拆封后大概率没处安装。

## 5. 执行算法

### 5.1 何时判、判谁

判定只在一个时机发生：**左键点中家具、原版生成弹窗按钮列表时**，而且只看被点中的这一件。

- 已安装家具：在布局模式下点选 → `Furniture.BuildPlanModeBtnDataList`，本 mod 的 postfix 挂在这里。
- 玄关木箱：直接点选 → `BagFurniture.BuildBtnDataList`。
- 只看被点中的这一件，算出按钮显示与否、是否置灰、提示文字。

只判这一次。从点中到角色走到家具跟前，状态变了也不管：机器人开始用这件家具，该打断就打断，玩家重新执行一次即可（作者定）。

不遍历全屋家具，不轮询，不定时，没有后台任务，也不查其他角色的动作。判定里需要往外看的只有一处，看的不是家具：有没有事件正等着这件家具（翻一遍进行中的事件，通常几条）。

### 5.2 流程

```
点击「重新打包」                              ← 除标注外全部原版
  HandleBtnClick prefix（本 mod）：点到的是 99401 且未置灰 → 退出布局模式（与「拆除」同样的两步）
  HandleBtnClick 通用分支：IsLocked → 弹提示并结束（这一支上面已放过，不退出布局模式）
  ExecuteSelectMenuFunction → 关弹窗、派发 [2, 99402]
  → 角色走到目标 → 动作 99402 → 节点树 Action/Furniture_Bar_Demolish

AE_DropFurnitureRemoveGet.Run 前置
  当前动作不是 99402 → 放行
  是 99402 → 跳过原函数，返回 true（不掉材料）

AE_DisableFurniture.Run 前置                 ← 发包裹在这里
  当前动作不是 99402 → 放行
  目标是木箱：发包裹成功 → DestroyBagFurniture + RemovePurchased → 跳过原函数（发不出去就不动木箱）
  目标是家具：!CanDemolish → 跳过原函数，返回 false（原版拆除自己的检查，原版已弹原因）
              发包裹 → 放行原函数（原版负责 DemolishFurniture）
  目标已不存在 → 跳过原函数，返回 true

打开弹窗时，对被点中的家具 f 判定一次：

Busy(f) = 有进行中的事件正等着 f：CurrentArgsDict 里存在 WaitingFurnitureInstanceId == f.InstanceId
       || 种植中：PlantComponent.State 不是 Idle 且不是 Poor（与原版「拆除」置灰同一判定）
       || 烹饪：CookingComponent.State != Idle
       || 染色：!DyeComponent.IsIdle()    酿造：!BrewComponent.IsIdle()
       || 粉碎 / 压制：IsBusy()，或 CompressorComponent.GetPendingGroups() > 0

HasContents(f) = 主背包有物：GetItemDataList(f.InstanceId)
              || 托盘有物：粉碎机 / 压制机的 ToTrayOwner
              || 燃料：两个 GetFuelSlots() 非空
              || 待取成品：HasPendingProduct；火锅有食物：HasHotPotFood()
              || 老鼠笼有鼠：GetMice() 非空；花瓶有花：VaseComponent.State != Empty

发包裹 = GetFurniturePackageItemIds(家具 id) 里取 GetDyedPackageSlot == 家具染色槽 的那一行
         （取不到退回染色槽 0 的那一行；原版映射里一张都没有 → 取本 mod 为这件家具合成的包裹，§4.4）
         → TryAddItemToBag(主角背包, 包裹, 1)
         → 返回 false 则 DropItemAtPosition(包裹, 1, 主角位置)
```

- **判定只针对被点中的这一件家具。** `Busy(f)` 和 `HasContents(f)` 的输入只有 `f` 的实例 id 和 `f` 自己身上的组件：不按家具类型（配置 id）判，也不看别的家具。一件家具在烹饪、有事件、柜子没清空，只影响它自己，同类型的其他家具照常可以打包。

| 判定 | 依据 | 范围 |
|---|---|---|
| 进行中的事件 | `DynamicEventArgs.WaitingFurnitureInstanceId == f.InstanceId` | 这一件 |
| 种植 / 烹饪 / 染色 / 酿造 / 粉碎 / 压制 | `f` 自己的组件状态 | 这一件 |
| 原版拆除的禁用条件（含机器人坞、设备使用中、架子上有摆件） | `TryGetDemolishBlockTip(f)`，继承「拆除」按钮的置灰 | 这一件 |
| 主背包 / 托盘 / 燃料 / 成品 / 老鼠 / 花 | owner 由 `f.InstanceId` 换算，或取 `f` 自己的组件 | 这一件 |

- **先给包裹、后移除**：中途异常时最坏是多出一个包裹，不会丢家具。放行后的原函数只要 `CanDemolish` 通过就一定调 `DemolishFurniture`，不取决于动作是否属于该家具的 `RemoveFunc`（§3.5）。
- **只在点中时判一次**（作者定）：动作执行时不再查 `Busy` / `HasContents`。保留的只有原版拆除自己的 `CanDemolish`，它在发包裹之前跑，保证不会出现「包裹发了、家具没移除」。
- **两个节点的先后是固定的**（反汇编 2026-12-05 快照）：结束序列先跑材料节点、后跑移除节点，序列遇到返回 false 的子节点就停。所以材料节点在打包时跳过原函数必须返回 true，否则发包裹的节点执行不到，而效果开始时扣的体力已经扣了。
- **入包与掉落都失败**（`TryAddItemToBag` false 且 `DropItemAtPosition` false）：不发包裹、不移除，等同一个没打包。
- 被打断就走原版动作队列的打断逻辑，本 mod 不留任何状态。
- QuickAction 会把 99402 归入「房屋维护」（ActionType 10）一并调速；其默认 500ms 与本行的 During 60 相同。

## 6. UI 与交互

全部沿用 SelectMenu 的原版按钮，不加样式、不加 JS。

```text
布局模式 · 已安装家具          玄关 · 待安装木箱
┌─────────────────┐           ┌─────────────────┐
│ [回收]  拆除     │           │ [锤子]  安装     │
│ [搬运]  移动     │           │ [回收]  拆除     │
│ [收纳箱] 重新打包 │           │ [收纳箱] 重新打包 │
└─────────────────┘           └─────────────────┘
```

- **按钮名**「重新打包」。
- **图标** `../../Res/icon/zhengliwupin.png`：原版自带的带提手收纳箱线描图标，与「移动」「安装」同属 128px 线条图标一套，与相邻的回收 / 搬运 / 锤子不混淆。
- **悬停提示**「打回未拆封的包裹，放进背包」。
- **置灰**：复用原版 `IsLocked` + `LockTipText`（`.menu-btn.locked`：变暗 + 禁用光标，悬停仍出提示，点击只弹提示不执行）。打开弹窗时按 §5 的 `Busy` / `HasContents` 判定，只看弹窗对应的这一件家具：
  - 有进行中的事件 → 「有进行中的事件，暂不能打包」。
  - 容器未清空 → 「请先清空容器」。
  - 原版「拆除」自身的禁用条件（含种植中、机器人忙、设备运行中等）直接继承同一列表里「拆除」按钮的状态与提示。
- **确认框**：不弹。拆封即可还原，可逆。
- **点击后退出布局模式**（v2.4）：与原版「拆除」一致——动作派发的同时布局模式结束，提示条和取消按钮一起关掉。置灰时点击只弹提示，不退出。
- **进度条**「重新打包中…」。动画、音效、耗时、体力（-10）与原版拆除一致。
- **不显示按钮**：
  - 家具既没有官方包裹、也合成不了的：没有木箱模型（`BagResName` 为空，161 种），或槽位为 0（20 种，如望远镜、配电箱、纸箱堆）——都见 §4.4。
  - 已安装的防御设施：门（槽位 8）、窗（槽位 9）、塔防装置（槽位 10）。门、窗在布局模式里本来就没有「拆除」按钮，自然不会出现（§3.9）；塔防装置是按作者「防御设施不支持打包」排除的，要不要放开待作者定（附录 C）。它们的木箱不受这条限制——作者 12-05 实机反馈机械电锯、光棱塔的木箱要能重新打包。
  - 布局模式列表里没有「拆除」按钮（主线锚点等不可移除的家具）。
  - 木箱是门口塑料袋（`IsDoorBox`）。
  - 木箱弹窗里已有「退货」（灾前仍可退款的购买件，保留退款资格）。

## 7. 表注入（进程内存，不落盘）

| 表 | Id | 内容 |
|---|---|---|
| `Config_FurnitureFunc` | 99401 | 名称「重新打包」、提示、图标同 §6；`FuncType = 2 (DoAction)`；`ActionIds = [99402]`；`ConfirmInfo` 空；其余 0 / 空 |
| `Config_Action` | 99402 | 克隆官方 199 的全部可写属性（List 字段新建实例逐元素拷），改 `ID`、名称「重新打包」、进行中「重新打包中…」、图标；`EffectConfigID` 仍为 199 |
| `Config_Item`（v2.0） | 99400000 + 家具 id | 合成包裹。照抄官方 14005「中型置物架包裹」的全部可写属性，改 `ID`、`ItemName` / `ItemName_Local`（家具名 +「包裹」）、`ItemDes2` / `ItemDes2_Local`「重新打包生成的包裹，拆封后以木箱形式送到玄关」、`TargetFurnitureID`（家具 id）、`Icon` / `WebIcon`（§3.1 的图标规则；家具 `ICON` 不合规则或为空就留模板的）、`price = 0`、`TradeValue = 0`、`UseAction`（下一行的动作）。占格、负重、堆叠、保质期照抄模板（2×2、1000、1、不腐坏） |
| `Config_Action`（v2.0） | 100000000 + 包裹物品 id | 合成拆封动作。照抄官方 100014005「拆封 中型置物架包裹」，改 `ID`、`Name` / `Name_Local`「拆封 XX包裹」、`NameDoing` / `NameDoing_Local`「拆封 XX包裹中…」、`WebIcon`（与物品行同一个图标）；`EffectConfigID` 仍为 100014005 |

- Id：99401 / 99402 取套件托管段 99xxx 的空号。已登记的占用（RedAlertTowers ADR-0002、DailySurprise InjectorMapping）：99005、99006 起的 9900x / 990xx、99112..99155、99162 起、992xx、99200..99303。本 mod 用 994xx，建仓时复核 99401 / 99402 在各自表里空闲。合成包裹的物品 id 落在 99400001..99490002（可合成家具的 id 从 1 到 90002），动作 id 落在 199400001..199490002：官方物品 id 最大 70152，官方动作 id 最大 100070152，套件登记的占用都在 99xxx 以内，两段都空着。
- 克隆一律是反射照抄源行**当时**的全部可写属性（`List<int>` / `List<float>` 新建实例逐元素拷），所以 QuickAction 改过的时长会自动带上，游戏以后给行加字段也不会漏（手工列属性漏过一次 12-03 新增的 `IsGameTime`，审阅才发现）。build 27111138 里 `Config_Action` 有 21 个可写属性，`Config_Item` 有 62 个，只有 `MainKey` 只读。
- 时机有两套：
  - 功能行 99401 / 动作行 99402 **按需注入，不做定时巡检**。每次走到 §5.1 的两个判定时机，先确认两行在册且形态正确，不在就当场注入；注入失败则这次不显示按钮、不打包。官方重建字典把行清掉后，下一次点击自动补上。
  - 合成包裹在**配置表就绪时一次注入齐全**（v2.0）：Harmony postfix 挂 `ConfigManager.InitTowerWaveRewardTiers`（§3.11）。原因：包裹是物品，会进存档；下一次启动读档之前，表里必须已经有这一行，否则背包里的合成包裹查不到配置。范围在那一刻一次算清：`RemoveFunc` 非空、物品表里没有包裹指向它（本 mod 自己扫一遍物品表里 `TargetFurnitureID > 0` 的行，与原版映射的收录条件相同，不调原版映射；上一轮自己写入的行不算）、`BagResName` 非空、`SlotType` 不是 0（11-12 表基线：424 种；2026-12-05 实机注入 444 种，当前版本的表与那份快照有出入，下次表采集后复核）。两种合成行先写动作行、后写物品行。可重入：`Initialize` 的重试路径会再进来，合成表清空重建；字典是新建的就重新写入，还是同一批就认出上一轮写入的行、只重新登记。
- 启动注入跑在游戏读配置的调用栈里，一旦抛异常会打断游戏启动，所以只有这一处包 try/catch：出错就记日志、清空合成表，已完整写好的行照常可用，官方包裹照常。模板行 14005 或 100014005 不在册（游戏更新改了 id）时同样不合成，日志报警一次。
- 名称键与本地文本都写中文原文（`GetLocalTxt` 查不到的键原样返回，避免显示成键名）。
- 表行是进程内存态：重启即消失。功能行与动作行不进存档；合成包裹的行也不进，但包裹物品本身会进存档，所以每次启动都要重新注入。

## 8. 工程结构与配置

新仓 `E:\Game\Mod\survivallog-mods\FurnitureRepack\`，骨架以 TrapPickup 仓为底本复制改名。

| 文件 | 职责 |
|---|---|
| `SurvivalLog.FurnitureRepack/FurnitureRepackPlugin.cs` | `BepInPlugin`；cfg；`Enabled` 时挂 6 个补丁；`WelcomeTip.Install(Log)` |
| `RepackTables.cs` | §7：功能行 / 动作行的按需注入与在册检查；`Clone<T>` 反射照抄（三处克隆共用） |
| `RepackPackages.cs` | §4.4 / §7：配置表就绪时合成包裹（物品行 + 拆封动作行）、合成表的查找 |
| `RepackButtons.cs` | §3.3 两个 postfix：判断是否显示 / 置灰，追加按钮；§3.4 一个 prefix：点「重新打包」时退出布局模式 |
| `RepackExecutor.cs` | §5 两个 prefix：识别打包动作、发包裹 |
| `modcenter.json` | mcSpec 2，`groups: []`，仅启停 |
| `DESIGN.md` / `CHANGELOG.md` / `VERIFY.md`；仓根 `README.md` / `ReleaseREADME.md` / `release.ps1` / `LICENSE` / `.gitignore` / `ModShared/` | 套件惯例件 |

- 标识：`Guid = com.local.survivallog.furniturerepack`，`Name = FurnitureRepack`，中文名「家具重新打包」；版本号由作者定义（csproj 与 Plugin 常量同字面）。
- cfg：`General.Enabled`（默认 true；关闭 = 不挂补丁、不注入，重启级）、`Debug.Verbose`（默认 false）。
- 没有后台任务：不建 ticker、不轮询、不定时。
- 单文件 ≤ 500 行。不写测试夹具。
- 2026-12-05 作者指示：commit、push、发预览版 0.1.0。远程仓 `survivallog-mods/FurnitureRepack`；挂钩点与表字段已登记 `suite/tools/gamekb/moddeps.json`（modcompat 全绿）；安装器捆绑名单暂不纳入（可选项，面板仍可单独安装）。

## 9. 验证

1. 构建：`E:/Game/Mod/survivallog-mods/sdk/dotnet/dotnet.exe build <工程目录> -c Release`，判退出码（禁管道）。
2. 部署：游戏关闭时把 dll 拷到 `<游戏>\BepInEx\plugins\`；`powershell Start-Process 'steam://rungameid/4164790'` 启动。
3. 实机清单见仓内 `VERIFY.md`（作者执行）。

## 10. 实机校准点（dump 无方法体，须实机确认）

已确认（2026-12-05 13:23–13:27，诊断版痕迹 `BepInEx\FurnitureRepack_trace.txt`，v2.3）：
- 配置表就绪挂点按时触发：游戏 13:23:17 启动，13:23:49 注入 444 种、888 行，反射照抄无异常（原 C15，移除）。点击 403、383 时原版映射里查得到合成行（`ids = 1`）。
- 合成包裹的整条环路：13:25:05 点 383「储物柜」的「重新打包」→ 13:25:10 材料节点跳过、包裹 99400383 进背包、原版移除家具 → 13:25:22 玄关出现 383 的木箱，弹窗里有「重新打包」。
- 403「中型置物架」及 446 / 447 / 395 / 394 / 393 出按钮；柜里有东西时置灰并提示「请先清空容器」。机械电锯（36004）、酿酒桶（66001）的木箱出按钮。

尚未确认的在下表。

| 编号 | 待确认 | 若不成立的处理 |
|---|---|---|
| C1 | 木箱作为动作目标时原版正常走路、播放动作 | 木箱改为原地即时打包（与原版木箱拆除一致） |
| C2 | 通用分支下置灰按钮点击只弹提示、不执行 | 按钮直接不显示 |
| C3 | 存档时队列里残留的 99402，在没装 mod 的原版里被安全丢弃 | README 注明「打包途中不要存档退出」 |
| C4 | 注入动作行后进度条与行为回显显示「重新打包中…」而非键名 | 调整名称键 / 本地文本的写法 |
| C5 | 粉碎机 / 压制机托盘里的物品能用 `GetItemDataList(ToTrayOwner(id))` 取到 | 托盘改用原版待取清单（`OnShredderTakeAll` 同款） |
| C6 | **已命中**（12-05 作者实机：通用分支下行动触发了，布局模式没退）。v2.4 已按预案处理。待复测：点击后布局模式退出、取消按钮与提示条不残留；置灰时点击只弹提示不退出；玄关木箱弹窗里点击不受影响 | 复测不通过则改挂在 `ExecuteSelectMenuFunction` 上 |
| C7 | `TryAddItemToBag` 对 `Category = 14` 的包裹不触发「拆封」之类的自动使用 | 改用 `AddItem` 的 8 参重载 |
| C8 | §5 的 `Busy` / `HasContents` 覆盖了实机上所有会让打包出问题的情形（逐类家具实测：柜子、冰箱、灶台、染料桶、酿酒桶、粉碎机、压制机、发电机、老鼠笼、花瓶、种着植物的花盆） | 按实机表现往 `Busy` / `HasContents` 补判定 |
| C9 | 同类型的两件家具，其中一件有进行中的事件或正在加工：只有那一件被拦截，另一件照常可以打包 | 检查判定里是否混进了按配置 id 的查询 |
| C11 | 灾前章节里打包的走路、进度条、耗时与原版拆除一致。原版在派发动作时把 199 换成另一行 205（两行只差 `IsStop`），克隆出来的 99402 不在这次替换里 | 让 99402 对齐 205 的 `IsStop` |
| C12 | 合成包裹在背包与地上的显示正常：名称「XX包裹」、家具图标、2×2 占格；拆封进度条显示「拆封 XX包裹中…」（v2.0） | 图标不对就统一用模板图标；进度条文案不对就调整名称键的写法 |
| C13 | 合成包裹拆封出的木箱能装回去，还是同一件家具（383 → 383）。拆封出木箱这一步 12-05 已确认（v2.0） | 查安装流程还从物品行 / 家具行读了什么，按实机补 |
| C14 | 背包里带着合成包裹存档、重启、读档：包裹还在且显示正常（启动注入先于读档）（v2.0） | 启动注入改挂到读档之前的更早点位 |
| C16 | 槽位为 0 的家具确实无法从木箱安装，所以不合成是对的（v2.1。结论来自槽位表与地图槽位表里都没有 0，未经实机安装验证；要测请用备份存档） | 实测能装回去，就在合成范围里放开这 20 种 |

## 11. 风险与降级

| 风险 | 处置 |
|---|---|
| 游戏更新改了节点树或效果类名 | prefix 挂不上时打包动作会退化成原版拆除（掉材料）。所以 6 个补丁与表注入绑同一个开关：任何一个挂不上就不加按钮，日志报警 |
| 游戏更新改了 `HandleBtnClick` 的参数或按钮缓存的字段（v2.4） | prefix 挂不上 → 整个 mod 不生效，日志报错；挂上了但取不到按钮缓存 → 不退出布局模式，行动照常（退回 v2.3 的表现） |
| 游戏更新占用了 99401 / 99402 | 在册检查发现行已存在且形态不是本 mod 的 → 不注入、不加按钮、日志报警 |
| 注入的功能行 / 动作行被官方重建清掉 | 下一次点击时重新注入 |
| 背包与脚下都放不下 | 不发包裹、不移除（§5） |
| 游戏更新新增带存储或加工的家具类型 | §5 的清单里没有它的新组件，打包时不会拦截。上线前按新增组件补判定 |
| 启动注入抛异常（v2.0） | 它跑在游戏读配置的调用栈里，所以只有这一处包 try/catch：记日志、清空合成表，已完整写好的行照常可用，官方包裹照常，不打断游戏启动。动作行先于物品行写入，不会留下拆封动作悬空的物品行 |
| 游戏更新改了模板行 14005 / 100014005 的 id 或拆掉了它们（v2.0） | 不合成，日志报警一次，官方包裹照常 |
| 游戏更新往 99400000 + 家具 id 这一段放了物品，或往 199400001 起的动作段放了动作（v2.0） | 物品行不是本 mod 的，或动作 id 已被占 → 跳过这一种家具，日志报警一次 |
| 卸载或关闭总开关时存档里还有合成包裹（v2.0） | 配置行随 dll 或开关一起消失，它就成了没有配置行的物品。README / ReleaseREADME / modcenter 写明「卸载或关闭总开关前先拆封合成包裹」（光棱塔 mod 的同款约定）；删 dll 读档的实际表现列为发版前必须确认 |
| 其他 mod 的包裹家具（箭塔、光棱塔等，不论入表先后）（v2.1） | 本 mod 注入时若它们的家具行还没入表，就不会被合成；若已入表，它们的包裹行也已在物品表里，同样不合成。它们的包裹行靠原版映射查：映射由原版在第一次用到时才建，本 mod 不去提前触发它。若原版映射在它们入表之前就被别的代码建好，它们的木箱会没有按钮（与没装本 mod 时那张映射的表现相同） |
| 槽位为 0 的家具（20 种，v2.1） | 不合成包裹、不显示按钮，只能原版拆除。原版槽位表里没有 0，拆封后大概率没处安装 |
| 同名包裹（v2.1） | 合成范围里 72 组同名（231 种），另有 30 个合成包裹与官方包裹同名、图标也相同。各对各的家具，不会弄混；描述里的「重新打包生成」是合成包裹的标记 |
| 无包裹家具被染色（v2.0） | 合成的只有原色包裹，打回后退回原色（与官方包裹取不到同色时一致）。表里可染色的家具都有官方包裹，实际不会碰到 |

## 12. 依赖清单（2026-12-05 已写入 moddeps.json）

Harmony（6 处）：
- `Furniture.BuildPlanModeBtnDataList()` postfix
- `BagFurniture.BuildBtnDataList(HashSet<int>)` postfix
- `Reducer_Web_SelectMenu.HandleBtnClick(int, State_Web_SelectMenu, State_Data_WorldState, bool)` prefix（v2.4，点「重新打包」时退出布局模式）
- `AE_DropFurnitureRemoveGet.Run(EffectBtArgs)` prefix
- `AE_DisableFurniture.Run(EffectBtArgs)` prefix
- `ConfigManager.InitTowerWaveRewardTiers()` postfix（v2.0，配置表就绪）

表 / 字段：`ConfigManager._Config_FurnitureFunc_Dict`、`_Config_Action_Dict`、`_Config_Item_Dict`、`_Config_Furniture_Dict`；`Config_FurnitureFunc` / `Config_Action` / `Config_Item` 的可写属性（后两类经反射照抄）；`Config_Furniture`（SlotType / RemoveFunc / BagResName / ICON / Name_Local / ID）；`Config_Item`（UseAction / TargetFurnitureID / ItemName(_Local) / ItemDes2(_Local) / Icon / WebIcon / price / TradeValue / ID）；`Config_Action`（Name(_Local) / NameDoing(_Local) / WebIcon / ID）；`ConfigManager.Get_Config_Item / Get_Config_Action / GetFurniturePackageItemIds`。退出布局模式用到：`State_Web_SelectMenu.BtnCacheList`、`SelectMenuBtnCache.FuncId / IsLocked`、`Ac_CoreUI0_ExitPlanMode.SendAction`、`Ac_CoreUI1_ExitPlanMode.SendAction`（2026-12-05 在 12-05 快照核对在册）。

存在性核对（按最终实现；2026-12-05 在新快照 `2026-12-05_27111138` 复核 43 项 + v2.0 新增的挂点 `ConfigManager.InitTowerWaveRewardTiers`（0x301D420）与 `Config_Item` / `Config_Furniture` 的上述字段，全部在册）：`ConfigManager.Get_Config_Furniture / Get_Config_Action / Get_Config_Item / GetFurniturePackageItemIds / GetDyedPackageSlot`；`AE_DisableFurniture.CanDemolish`；`ItemManager.GetItemDataList / TryAddItemToBag`；`DropItemManager.DropItemAtPosition`；`BuildComponent.DestroyBagFurniture / RemovePurchased`；`AgentManager.GetAgent / GetLeadingRole`；`AgentTools.GetAgentComponent<T>`；`TransformComponent.Position`；`BaseEntity.InstanceId`；`ActionManager.GetActionSource`；`AgentActionSource.CurrentAction`；`AgentAction.ActionId / TargetId`；`EffectBtArgs.OwnerId`；`BattleSelectBtnData`（Index / FurnitureFuncId / BtnType / IsVisible / IsLocked / LockTipText / BtnName / BtnTips / BtnIcon）；`BattleSelectBtnType`；枚举 `CookingState` / `VaseState`；`BaseAgent.AgentConfigId`；`BagFurniture`（FurnitureConfigId / DyeSlot / IsDoorBox）；`Furniture`（DyeSlot / GetShredderTrayOwnerId / GetCompressorTrayOwnerId）；判定清单用到的：`BattleLogicWorld._DynamicEventManager`、`DynamicEventManager.CurrentArgsDict`、`DynamicEventArgs.WaitingFurnitureInstanceId`、`CookingComponent`（State / HasPendingProduct / GetFuelSlots / HasHotPotFood）、`DyeComponent.IsIdle`、`BrewComponent.IsIdle`、`ShredderComponent.IsBusy`、`CompressorComponent.IsBusy / GetPendingGroups`、`GeneratorFuelComponent.GetFuelSlots`、`RatCageComponent.GetMice`、`VaseComponent.State`。主角背包 owner 取自 Redux `State_Data_Player.PlayerId`（写法同 DailySurprise `EligibilityChecker.PlayerBagOwnerId`）。

---

## 附录 A 决策记录（2026-11-29 至 12-05）

| 议题 | 结论 |
|---|---|
| 归属 | 新建独立 mod |
| 入口 | 布局模式弹窗与玄关木箱弹窗各加「重新打包」；木箱弹窗不进布局模式（作者定） |
| 行为 | 派发打包动作，轮到它执行时角色自动走过去执行（作者定） |
| 去向 | 包裹默认进背包，背包空间不足掉到脚边（作者定） |
| 柜子 | 容器未清空不允许打包（作者定） |
| 进行中 | 烹饪进行中不允许打包；家具有进行中的事件或容器未清空均不允许打包（作者定） |
| 作用范围 | 每件家具的事件是单独的：拦截只看被打包的那一件，不能因为一件家具有事件就让所有家具都不能打包（作者定，2026-12-04） |
| 判定时机 | 左键点击家具时判，且只判选中的那一件；不全屋扫、不轮询、不定时（作者定，2026-12-05） |
| 按钮位置 | 已安装家具的打包按钮只出现在布局模式；玄关木箱不需要布局模式（作者定） |
| 判定次数 | 只在点中时判一次，动作执行时不复核（作者定，2026-12-05） |
| 机器人 | 机器人正在用这件家具时不拦截，也不查其他角色的动作；该打断就打断，玩家重新执行一次（作者定，2026-12-05） |
| 范围 | v1.9：仅限有官方包裹的家具（107 种可拆除家具）。v2.0：游戏里没有包裹的家具由本 mod 合成专属包裹（作者 2026-12-05 实机反馈——开局自带的「中型置物架」没有按钮被当成缺陷；ADR-0003 待作者确认） |
| 防御设施 | 已安装的不支持打包（作者定）：塔防装置不显示按钮，门窗在布局模式里本就不可拆除。它们的木箱放开（作者 2026-12-05：机械电锯、光棱塔木箱要能重新打包）。已安装的塔防装置是否放开待作者定 |

## 附录 B 助手取舍（供核对）

| 议题 | 取舍 | 理由 |
|---|---|---|
| 实现路线 | §4.1 方案 C | 全程原版管线，无 mod 侧状态 |
| 木箱也走路 | 与家具同一动作 | 作者定「派发事件、走过去」，统一手感 |
| 专属动作行 | 注入 99402 而不是借用 199 | 进度条显示「重新打包中…」，分流只认动作 id |
| 耗时 / 体力 | 与原版拆除相同（60 游戏秒、体力 -10） | 克隆自 199，不另立数值 |
| 确认框 | 不弹 | 可逆 |
| 进行中 / 容器未清空 | 置灰 + 提示，而非隐藏 | 玩家知道为什么不能点 |
| 「进行中的事件」的范围 | §5 的 `Busy`：等着这件家具的事件、它身上的种植 / 烹饪 / 染色 / 酿造 / 粉碎 / 压制 | 逐项对应一个原版状态，且都落到单件家具 |
| 「容器」的范围 | §5 的 `HasContents`：主背包、托盘、燃料、待取成品、火锅、老鼠笼、花瓶 | 同上，都从这件家具的实例 id 或它自己的组件取 |
| 表行注入方式 | 点击时按需注入，不用定时巡检 | 顺着「不轮询、不定时」，整个 mod 没有后台任务 |
| 灾前可退货的购买件 | 不显示「重新打包」 | 打包会丢掉退款资格 |
| 图标 | `zhengliwupin.png` | 原版同套线条图标，语义是收纳箱 |
| 仓名 | 暂定 FurnitureRepack /「家具重新打包」 | 沿用套件「对象 + 动作」命名 |
| 无包裹家具（v2.0） | 合成专属包裹（§4.4 方案 C） | 同名不同款；要还原成同一件 |
| 合成模板（v2.0） | 官方 14005 及其动作 100014005 | 最普通的家具包裹；作者那件置物架的同名包裹就是它 |
| 合成时机（v2.0） | 配置表就绪时一次注入齐全，不按需 | 包裹进存档，读档之前必须已在册 |
| 就绪挂点（v2.0） | `ConfigManager.InitTowerWaveRewardTiers` 的 postfix | `Initialize` 的最后一步、唯一调用方；不轮询 |
| 克隆方式（v2.0） | 反射照抄全部可写属性 | 手工列属性漏过 `IsGameTime`；游戏加字段不会漏 |
| 合成包裹的价格 / 交易价值（v2.0） | 归零 | 开局自带的家具不该凭空变成可交易的物品 |
| 合成包裹的占格 / 负重（v2.0） | 照抄模板（2×2、1000） | 官方包裹的主流档位 |
| 合成包裹的描述（v2.0） | 「重新打包生成的包裹，拆封后以木箱形式送到玄关」 | 玩家卸载前能认出哪些是本 mod 的物品 |
| 槽位 0 不合成（v2.1） | 20 种指引摆的装饰不合成 | 原版槽位表里没有 0；拆封后装不回去是个陷阱 |
| 启动注入不调原版映射（v2.1） | 「有没有官方包裹」由本 mod 自己扫一遍物品表 | 调一次原版映射会把缓存表提前建好，其他 mod 稍后注入的包裹进不去 |
| 启动注入可重入（v2.1） | 每次进来先清空合成表 | `Initialize` 的重试路径会再调一次 |

## 附录 C 作者定义（2026-12-05）

1. 仓名与中文名：FurnitureRepack /「家具重新打包」（远程仓同名）。
2. 首发版本号：v0.1.0，预览版。
3. 已安装的塔防装置：保持不显示「重新打包」（作者：「先这样吧，保持现状」）。以后要放开时改 `RepackButtons.PlanModeButtonPatch` 里的 `IsDefense` 判断。
4. 启动注入处的 try/catch：保留（ADR-0003）。
5. 仍待定：`modcenter.json` 用 mcSpec 2 还是套件指南的 mcSpec 3。2 仍有效，在役清单都是 2。
