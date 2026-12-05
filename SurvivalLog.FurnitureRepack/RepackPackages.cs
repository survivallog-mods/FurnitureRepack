using System;
using System.Collections.Generic;
using GameCore.HotUpdate;
using ItemDict = Il2CppSystem.Collections.Generic.Dictionary<int, GameCore.HotUpdate.Config_Item>;
using ActionDict = Il2CppSystem.Collections.Generic.Dictionary<int, GameCore.HotUpdate.Config_Action>;

namespace SurvivalLog.FurnitureRepack;

[HarmonyLib.HarmonyPatch(typeof(ConfigManager), "InitTowerWaveRewardTiers")]
internal static class ConfigReadyPatch
{
    [HarmonyLib.HarmonyPostfix]
    private static void Postfix(ConfigManager __instance)
    {
        if (RepackTables.Patched) RepackPackages.InjectAll(__instance);
    }
}

internal static class RepackPackages
{
    internal const int ItemBase = 99400000;
    internal const int ActionBase = 100000000;
    internal const int TemplateItemId = 14005;
    internal const string Des = "重新打包生成的包裹，拆封后以木箱形式送到玄关";

    private const int PackageCategory = 14;
    private const string IconPrefix = "../../Res/";
    private const string IconSuffix = ".png";
    private const string IconAssetPrefix = "Assets/RuntimeAssets/Texture/";

    private static readonly Dictionary<int, int> Items = new();

    private static bool _warnedForeign;

    internal static bool Has(int furnitureConfigId)
    {
        return Items.ContainsKey(furnitureConfigId);
    }

    internal static int Find(int furnitureConfigId)
    {
        return Items.TryGetValue(furnitureConfigId, out var itemId) ? itemId : 0;
    }

    internal static void InjectAll(ConfigManager cm)
    {
        try
        {
            var count = Build(cm);
            FurnitureRepackPlugin.Log.LogInfo("[FurnitureRepack] 合成包裹 " + count + " 种");
        }
        catch (Exception e)
        {
            Items.Clear();
            FurnitureRepackPlugin.Log.LogError("[FurnitureRepack] 合成包裹注入中断，中断之后的那部分不能打包：" + e);
        }
    }

    private static int Build(ConfigManager cm)
    {
        Items.Clear();

        var furniture = cm?._Config_Furniture_Dict;
        var items = cm?._Config_Item_Dict;
        var actions = cm?._Config_Action_Dict;
        if (furniture == null || items == null || actions == null)
        {
            FurnitureRepackPlugin.Log.LogWarning("[FurnitureRepack] 配置表未就绪，不合成包裹");
            return 0;
        }

        var template = cm.Get_Config_Item(TemplateItemId);
        var templateAction = template == null ? null : cm.Get_Config_Action(template.UseAction);
        if (template == null || templateAction == null)
        {
            FurnitureRepackPlugin.Log.LogWarning("[FurnitureRepack] 找不到模板包裹 " + TemplateItemId + " 或它的拆封动作，不合成包裹");
            return 0;
        }

        var packaged = new HashSet<int>();
        foreach (var pair in items)
        {
            var row = pair.Value;
            if (row != null && row.TargetFurnitureID > 0 && !IsOwn(row))
                packaged.Add(row.TargetFurnitureID);
        }

        int count = 0;
        foreach (var pair in furniture)
        {
            var cfg = pair.Value;
            if (cfg == null || cfg.RemoveFunc == null || cfg.RemoveFunc.Count == 0) continue;
            if (cfg.SlotType == 0 || string.IsNullOrEmpty(cfg.BagResName) || packaged.Contains(cfg.ID)) continue;

            if (Add(cfg, items, actions, template, templateAction)) count++;
        }
        return count;
    }

    private static bool IsOwn(Config_Item row)
    {
        return row.Category == PackageCategory && row.TargetFurnitureID > 0 && row.ID == ItemBase + row.TargetFurnitureID;
    }

    private static bool Add(Config_Furniture cfg, ItemDict items, ActionDict actions,
        Config_Item template, Config_Action templateAction)
    {
        var itemId = ItemBase + cfg.ID;
        var actionId = ActionBase + itemId;
        items.TryGetValue(itemId, out var existing);
        var own = existing != null && IsOwn(existing) && existing.TargetFurnitureID == cfg.ID;

        if (!own && (existing != null || actions.ContainsKey(actionId)))
        {
            if (!_warnedForeign)
            {
                _warnedForeign = true;
                FurnitureRepackPlugin.Log.LogWarning("[FurnitureRepack] 合成包裹要用的 id 已被占用，跳过家具 " + cfg.ID + "（物品 " + itemId + "）");
            }
            return false;
        }

        var name = cfg.Name_Local + "包裹";
        var assetIcon = AssetIcon(cfg.ICON);
        var hasIcon = assetIcon != null;

        if (!actions.ContainsKey(actionId))
        {
            var action = RepackTables.Clone(templateAction);
            action.ID = actionId;
            action.Name = "拆封 " + name;
            action.Name_Local = action.Name;
            action.NameDoing = "拆封 " + name + "中…";
            action.NameDoing_Local = action.NameDoing;
            if (hasIcon) action.WebIcon = cfg.ICON;
            actions[actionId] = action;
        }

        if (!own)
        {
            var item = RepackTables.Clone(template);
            item.ID = itemId;
            item.ItemName = name;
            item.ItemName_Local = name;
            item.ItemDes2 = Des;
            item.ItemDes2_Local = Des;
            item.TargetFurnitureID = cfg.ID;
            item.price = 0;
            item.TradeValue = 0;
            item.UseAction = actionId;
            if (hasIcon)
            {
                item.Icon = assetIcon;
                item.WebIcon = cfg.ICON;
            }
            items[itemId] = item;
        }

        Items[cfg.ID] = itemId;
        return true;
    }

    private static string AssetIcon(string webIcon)
    {
        if (webIcon == null || !webIcon.StartsWith(IconPrefix, StringComparison.Ordinal) || !webIcon.EndsWith(IconSuffix, StringComparison.Ordinal))
            return null;
        return IconAssetPrefix + webIcon.Substring(IconPrefix.Length, webIcon.Length - IconPrefix.Length - IconSuffix.Length);
    }
}
