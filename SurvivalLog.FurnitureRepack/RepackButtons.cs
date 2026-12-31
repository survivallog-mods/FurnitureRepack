using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using SurvivalLog.ModShared;

namespace SurvivalLog.FurnitureRepack;

[HarmonyLib.HarmonyPatch(typeof(Reducer_Web_SelectMenu), "HandleBtnClick")]
internal static class PlanModeExitPatch
{
    [HarmonyLib.HarmonyPrefix]
    private static void Prefix([HarmonyLib.HarmonyArgument(0)] int index, [HarmonyLib.HarmonyArgument(1)] State_Web_SelectMenu state)
    {
        if (!RepackTables.Patched || state == null) return;

        var list = state.BtnCacheList;
        if (list == null || index < 0 || index >= list.Count) return;

        var btn = list[index];
        if (btn == null || btn.FuncId != RepackTables.PackFuncId || btn.IsLocked) return;

        Ac_CoreUI0_ExitPlanMode.SendAction();
        Ac_CoreUI1_ExitPlanMode.SendAction();
    }
}

[HarmonyLib.HarmonyPatch(typeof(Furniture), "BuildPlanModeBtnDataList")]
internal static class PlanModeButtonPatch
{
    [HarmonyLib.HarmonyPostfix]
    private static void Postfix(Furniture __instance, ref Il2CppSystem.Collections.Generic.List<BattleSelectBtnData> __result)
    {
        if (__result == null || !RepackTables.Patched || !RepackTables.Ensure()) return;

        var cm = BagTable.Cm();
        var cfg = cm.Get_Config_Furniture(__instance.AgentConfigId);
        if (cfg == null || RepackButtons.IsDefense(cfg.SlotType)) return;

        var ids = cm.GetFurniturePackageItemIds(__instance.AgentConfigId);
        if ((ids == null || ids.Count == 0) && !RepackPackages.Has(__instance.AgentConfigId)) return;

        var removeFuncId = RepackButtons.FirstOf(cfg.RemoveFunc);
        if (removeFuncId == 0) return;
        var demolish = RepackButtons.Find(__result, removeFuncId);
        if (demolish == null) return;

        bool locked;
        string tip;
        if (demolish.IsLocked)
        {
            locked = true;
            tip = demolish.LockTipText;
        }
        else
        {
            tip = RepackButtons.LockTip(__instance);
            locked = tip != null;
        }

        __result.Add(RepackButtons.Build(__result.Count, locked, tip));
    }
}

[HarmonyLib.HarmonyPatch(typeof(BagFurniture), "BuildBtnDataList")]
internal static class CrateButtonPatch
{
    [HarmonyLib.HarmonyPostfix]
    private static void Postfix(BagFurniture __instance, ref Il2CppSystem.Collections.Generic.List<BattleSelectBtnData> __result)
    {
        if (__result == null || __instance.IsDoorBox || !RepackTables.Patched || !RepackTables.Ensure()) return;
        if (RepackButtons.Find(__result, RepackButtons.ReturnFuncId) != null) return;

        var ids = BagTable.Cm().GetFurniturePackageItemIds(__instance.FurnitureConfigId);
        if ((ids == null || ids.Count == 0) && !RepackPackages.Has(__instance.FurnitureConfigId)) return;

        __result.Add(RepackButtons.Build(__result.Count, false, null));
    }
}

internal static class RepackButtons
{
    internal const string BusyTip = "有进行中的事件，暂不能打包";
    internal const string ContentsTip = "请先清空容器";
    internal const int ReturnFuncId = 1607;

    internal static bool IsDefense(int slotType)
    {
        return slotType == 8 || slotType == 9 || slotType == 10;
    }

    internal static BattleSelectBtnData Build(int index, bool locked, string lockTip)
    {
        return new BattleSelectBtnData
        {
            Index = index,
            FurnitureFuncId = RepackTables.PackFuncId,
            BtnType = BattleSelectBtnType.FurnitureFunc,
            IsVisible = true,
            IsLocked = locked,
            LockTipText = lockTip ?? "",
            BtnName = RepackTables.BtnName,
            BtnTips = RepackTables.BtnTips,
            BtnIcon = RepackTables.BtnIcon
        };
    }

    internal static BattleSelectBtnData Find(Il2CppSystem.Collections.Generic.List<BattleSelectBtnData> list, int funcId)
    {
        foreach (var btn in list)
        {
            if (btn != null && btn.FurnitureFuncId == funcId) return btn;
        }
        return null;
    }

    internal static int FirstOf(Il2CppSystem.Collections.Generic.List<int> list)
    {
        return list != null && list.Count > 0 ? list[0] : 0;
    }

    internal static string LockTip(Furniture f)
    {
        if (EventWaiting(f.InstanceId) || ComponentBusy(f)) return BusyTip;
        return HasContents(f) ? ContentsTip : null;
    }

    private static bool EventWaiting(long furnitureInstanceId)
    {
        var args = BaseSingleton<BattleLogicWorld>.Instance._DynamicEventManager.CurrentArgsDict;
        if (args == null || args.Count == 0) return false;

        foreach (var kv in args)
        {
            if (kv.Value != null && kv.Value.WaitingFurnitureInstanceId == furnitureInstanceId) return true;
        }
        return false;
    }

    private static bool ComponentBusy(Furniture f)
    {
        var cooking = AgentTools.GetAgentComponent<CookingComponent>(f);
        if (cooking != null && cooking.State != CookingState.Idle) return true;

        var dye = AgentTools.GetAgentComponent<DyeComponent>(f);
        if (dye != null && !dye.IsIdle()) return true;

        var brew = AgentTools.GetAgentComponent<BrewComponent>(f);
        if (brew != null && !brew.IsIdle()) return true;

        var shredder = AgentTools.GetAgentComponent<ShredderComponent>(f);
        if (shredder != null && shredder.IsBusy()) return true;

        var compressor = AgentTools.GetAgentComponent<CompressorComponent>(f);
        return compressor != null && (compressor.IsBusy() || compressor.GetPendingGroups() > 0);
    }

    private static bool HasContents(Furniture f)
    {
        var world = BaseSingleton<BattleLogicWorld>.Instance;
        if (HasItems(world._ItemManager, f.InstanceId)) return true;
        if (HasItems(world._ItemManager, f.GetShredderTrayOwnerId())) return true;
        if (HasItems(world._ItemManager, f.GetCompressorTrayOwnerId())) return true;

        var cooking = AgentTools.GetAgentComponent<CookingComponent>(f);
        if (cooking != null)
        {
            var fuel = cooking.GetFuelSlots();
            if ((fuel != null && fuel.Count > 0) || cooking.HasPendingProduct || cooking.HasHotPotFood()) return true;
        }

        var generator = AgentTools.GetAgentComponent<GeneratorFuelComponent>(f);
        if (generator != null && Count(generator.GetFuelSlots()) > 0) return true;

        var cage = AgentTools.GetAgentComponent<RatCageComponent>(f);
        if (cage != null && Count(cage.GetMice()) > 0) return true;

        var aquarium = AgentTools.GetAgentComponent<AquariumComponent>(f);
        if (aquarium != null && Count(aquarium.GetFish()) > 0) return true;

        var vase = AgentTools.GetAgentComponent<VaseComponent>(f);
        return vase != null && vase.State != VaseState.Empty;
    }

    private static bool HasItems(ItemManager itemManager, long ownerId)
    {
        var items = itemManager.GetItemDataList(ownerId);
        return items != null && items.Count > 0;
    }

    private static int Count<T>(Il2CppSystem.Collections.Generic.List<T> list)
    {
        return list?.Count ?? 0;
    }
}
