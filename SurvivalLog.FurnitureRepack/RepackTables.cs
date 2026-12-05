using System;
using System.Reflection;
using GameCore.HotUpdate;
using Il2CppInterop.Runtime.InteropTypes;
using SurvivalLog.ModShared;

namespace SurvivalLog.FurnitureRepack;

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

    private static bool _warnedForeign;

    internal static bool Ensure()
    {
        var cm = BagTable.Cm();
        var funcDict = cm?._Config_FurnitureFunc_Dict;
        var actionDict = cm?._Config_Action_Dict;
        if (funcDict == null || actionDict == null) return false;
        var src = cm.Get_Config_Action(SourceActionId);
        if (src == null) return false;

        funcDict.TryGetValue(PackFuncId, out var func);
        actionDict.TryGetValue(PackActionId, out var act);
        if (func != null && !IsOwnFunc(func))
        {
            WarnForeign("Config_FurnitureFunc", PackFuncId);
            return false;
        }
        if (act != null && act.EffectConfigID != src.EffectConfigID)
        {
            WarnForeign("Config_Action", PackActionId);
            return false;
        }

        var newFunc = func == null ? BuildFunc() : null;
        var newAct = act == null ? CloneAction(src) : null;
        if (newFunc != null) funcDict[PackFuncId] = newFunc;
        if (newAct != null) actionDict[PackActionId] = newAct;
        return true;
    }

    internal static T Clone<T>(T src) where T : Il2CppObjectBase, new()
    {
        var row = new T();
        foreach (var p in typeof(T).GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
        {
            if (!p.CanRead || !p.CanWrite) continue;

            var value = p.GetValue(src);
            if (value is Il2CppSystem.Collections.Generic.List<int> ints)
            {
                var copy = new Il2CppSystem.Collections.Generic.List<int>();
                foreach (var v in ints) copy.Add(v);
                value = copy;
            }
            else if (value is Il2CppSystem.Collections.Generic.List<float> floats)
            {
                var copy = new Il2CppSystem.Collections.Generic.List<float>();
                foreach (var v in floats) copy.Add(v);
                value = copy;
            }
            p.SetValue(row, value);
        }
        return row;
    }

    private static bool IsOwnFunc(Config_FurnitureFunc func)
    {
        return func.FuncType == 2 && func.ActionIds != null && func.ActionIds.Contains(PackActionId);
    }

    private static void WarnForeign(string table, int id)
    {
        if (_warnedForeign) return;
        _warnedForeign = true;
        FurnitureRepackPlugin.Log.LogWarning("[FurnitureRepack] 官方表已占用 " + table + " " + id + "，不注入「重新打包」");
    }

    private static Config_FurnitureFunc BuildFunc()
    {
        var actionIds = new Il2CppSystem.Collections.Generic.List<int>();
        actionIds.Add(PackActionId);

        return new Config_FurnitureFunc
        {
            ID = PackFuncId,
            BtnName = BtnName,
            BtnName_Local = BtnName,
            BtnTips = BtnTips,
            BtnTips_Local = BtnTips,
            ConfirmInfo = "",
            ConfirmInfo_Local = "",
            VisibilityConditionSetId = 0,
            DemoTwoMode = 0,
            ConditionSetId = 0,
            BtnIcon = BtnIcon,
            Chapter = 0,
            FunCD = 0,
            DailyMax = 0,
            RewardSetId = 0,
            FuncType = 2,
            ActionIds = actionIds,
            JumpMapId = 0,
            RecommendWeight = 0,
            PreviewAttrDelta = "",
            GroupKey = "",
            GroupOrder = 0
        };
    }

    private static Config_Action CloneAction(Config_Action src)
    {
        var row = Clone(src);
        row.ID = PackActionId;
        row.Name = BtnName;
        row.Name_Local = BtnName;
        row.NameDoing = BtnNameDoing;
        row.NameDoing_Local = BtnNameDoing;
        row.WebIcon = BtnIcon;
        return row;
    }
}
