using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using GameCore.HotUpdate.ReduxUI;
using Il2CppInterop.Runtime;
using SurvivalLog.ModShared;

namespace SurvivalLog.FurnitureRepack;

internal static class RepackExecutor
{
    internal static bool IsPackAction(EffectBtArgs args)
    {
        var cur = CurrentAction(args);
        return cur != null && cur.ActionId == RepackTables.PackActionId;
    }

    internal static bool Pack(EffectBtArgs args, out bool result)
    {
        var world = BaseSingleton<BattleLogicWorld>.Instance;
        var cur = CurrentAction(args);
        var agent = cur == null ? null : world._AgentManager.GetAgent(cur.TargetId);

        var crate = agent?.TryCast<BagFurniture>();
        if (crate != null)
        {
            var build = AgentTools.GetAgentComponent<BuildComponent>(world._AgentManager.GetLeadingRole());
            var crateId = crate.InstanceId;
            result = true;
            if (build == null || !Grant(crate.FurnitureConfigId, crate.DyeSlot)) return false;

            build.DestroyBagFurniture(crateId);
            build.RemovePurchased(crateId);
            return false;
        }

        var furniture = agent?.TryCast<Furniture>();
        if (furniture == null)
        {
            result = true;
            return false;
        }

        if (!AE_DisableFurniture.CanDemolish(furniture))
        {
            result = false;
            return false;
        }

        if (!Grant(furniture.AgentConfigId, furniture.DyeSlot))
        {
            result = true;
            return false;
        }

        result = false;
        return true;
    }

    internal static int ResolvePackage(int furnitureConfigId, int dyeSlot)
    {
        var cm = BagTable.Cm();
        var ids = cm?.GetFurniturePackageItemIds(furnitureConfigId);

        var fallback = 0;
        if (ids != null)
        {
            foreach (var id in ids)
            {
                var slot = cm.GetDyedPackageSlot(id);
                if (slot == dyeSlot) return id;
                if (slot == 0) fallback = id;
            }
        }
        return fallback != 0 ? fallback : RepackPackages.Find(furnitureConfigId);
    }

    internal static bool Grant(int furnitureConfigId, int dyeSlot)
    {
        var itemId = ResolvePackage(furnitureConfigId, dyeSlot);
        if (itemId == 0)
        {
            Warn("家具 " + furnitureConfigId + " 没有对应的包裹，未打包");
            return false;
        }

        var world = BaseSingleton<BattleLogicWorld>.Instance;
        var ownerId = PlayerBagOwnerId();
        var added = ownerId > 0 && world._ItemManager.TryAddItemToBag(ownerId, itemId, 1, 0, 0, 0, 1f, null, 0, null, null, 0, 0, false, false, false, false, 0);
        if (added)
        {
            LogGrant(furnitureConfigId, dyeSlot, itemId, "入包");
            return true;
        }

        var leader = world._AgentManager.GetLeadingRole();
        var position = AgentTools.GetAgentComponent<TransformComponent>(leader).Position;
        var dropped = world._DropItemManager.DropItemAtPosition(itemId, 1, 0, 0, position);
        if (dropped)
        {
            LogGrant(furnitureConfigId, dyeSlot, itemId, "掉落");
            return true;
        }

        Warn("包裹 " + itemId + " 进不了背包也掉不下来，未打包");
        return false;
    }

    private static AgentAction CurrentAction(EffectBtArgs args)
    {
        var world = BaseSingleton<BattleLogicWorld>.Instance;
        return world._ActionManager.GetActionSource(args.OwnerId)?.CurrentAction;
    }

    private static void LogGrant(int furnitureConfigId, int dyeSlot, int itemId, string outcome)
    {
        if (!FurnitureRepackPlugin.Verbose.Value) return;
        FurnitureRepackPlugin.Log.LogInfo("[FurnitureRepack] 打包 cfg=" + furnitureConfigId + " dye=" + dyeSlot + " 包裹=" + itemId + " " + outcome);
    }

    private static void Warn(string message)
    {
        FurnitureRepackPlugin.Log.LogWarning("[FurnitureRepack] " + message);
    }

    private static long PlayerBagOwnerId()
    {
        try
        {
            if (!BaseSingleton<ReduxUISystem>.IsInstanceCreated)
                return 0;
            var rus = BaseSingleton<ReduxUISystem>.Instance;
            var dataTree = rus?.reduxStoreLayer?.dataTree;
            if (dataTree == null) return 0;
            return dataTree.TryGetValue(
                       Il2CppType.From(typeof(State_Data_Player)),
                       out var raw)
                ? raw?.TryCast<State_Data_Player>()?.PlayerId ?? 0
                : 0;
        }
        catch { return 0; }
    }
}

[HarmonyLib.HarmonyPatch(typeof(AE_DropFurnitureRemoveGet), nameof(AE_DropFurnitureRemoveGet.Run))]
internal static class SkipMaterialsPatch
{
    [HarmonyLib.HarmonyPrefix]
    private static bool Prefix(EffectBtArgs args, ref bool __result)
    {
        if (!RepackExecutor.IsPackAction(args)) return true;
        __result = true;
        return false;
    }
}

[HarmonyLib.HarmonyPatch(typeof(AE_DisableFurniture), nameof(AE_DisableFurniture.Run))]
internal static class PackPatch
{
    [HarmonyLib.HarmonyPrefix]
    private static bool Prefix(EffectBtArgs args, ref bool __result)
    {
        if (!RepackExecutor.IsPackAction(args)) return true;
        return RepackExecutor.Pack(args, out __result);
    }
}
