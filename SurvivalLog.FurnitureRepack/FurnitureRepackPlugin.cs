using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SurvivalLog.ModShared;

namespace SurvivalLog.FurnitureRepack;

[BepInPlugin(Guid, Name, Version)]
public sealed class FurnitureRepackPlugin : BasePlugin
{
    public const string Guid = "com.local.survivallog.furniturerepack";
    public const string Name = "FurnitureRepack";
    public const string Version = "1.0.0";
    internal static new ManualLogSource Log;
    internal static ConfigEntry<bool> Enabled;
    internal static ConfigEntry<bool> Verbose;

    public override void Load()
    {
        Log = base.Log;
        Enabled = Config.Bind("General", "Enabled", true, "家具重新打包总开关（关闭=不加按钮不注入；重启生效）。");
        Verbose = Config.Bind("Debug", "Verbose", false, "打包明细日志。");
        if (Enabled.Value)
        {
            new HarmonyLib.Harmony(Guid).PatchAll();
            RepackTables.Patched = true;
        }
        Log.LogInfo("[FurnitureRepack] loaded（Enabled=" + Enabled.Value + "）");
        WelcomeTip.Install(Log);
    }
}
