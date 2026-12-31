using System;
using BepInEx;
using BepInEx.Configuration;
using BepInEx.Unity.IL2CPP;
using ExiledToolkit;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using HarmonyLib;
using RatHub.Adapters;
using RatHub.Core;
using UnityEngine;

namespace RatHub;

[BepInPlugin(Guid, "Rat Hub", Version)]
[BepInDependency(ToolkitGuid, ToolkitVersion)]
public sealed class Plugin : BasePlugin
{
    internal const string Guid = "com.dev.survivallog.rathub";
    private const string Version = "0.2.2";

    /// <summary>Exiled's Toolkit: its shared helpers, toasts, live settings, UI size and typing check all come from it.</summary>
    private const string ToolkitGuid = "com.dev.survivallog.exiledtoolkit";
    private const string ToolkitVersion = ">=0.51.0";

    private const string LogFileName = "rat-hub.log";

    /// <summary>The name the page script hands its window to the Toolkit's UI size with.</summary>
    private const string UiSizeName = "RatHub";

    private const float MostPower = 100f;
    private const float LeastFood = 0.1f;
    private const float MostFood = 10f;
    private const float LeastLifespan = 0.25f;
    private const float MostLifespan = 10f;

    public override void Load()
    {
        ModUiSize.Bind(Config, UiSizeName);

        var panelKey = Config.Bind("General", "PanelKey", Enum.Parse<KeyCode>(Hotkey.DefaultKey),
            "Key that opens and closes the Rat Hub window. Unbound by default: the rat button in the tool column on the left of the screen opens the window. Set a key here to open it from the keyboard too.\n" +
            "打开和关闭 Rat Hub 窗口的按键。默认不绑定：屏幕左侧工具栏中的老鼠按钮可以打开窗口。在这里设置按键后，也可以用键盘打开。");
        var power = Config.Bind("Cages", "PowerPerRat", 6f, new ConfigDescription(
            "Power each rat in a rat cage makes. 6 is the normal game value.\n" +
            "老鼠笼里每只老鼠的发电量。6 是游戏原本的数值。",
            new AcceptableValueRange<float>(0f, MostPower)));
        var small = BindSize("SmallCageRats", "Small Rat Cage", "「小型老鼠笼」", CageSizes.Game.Small);
        var medium = BindSize("MediumCageRats", "Medium Rat Cage", "「中型老鼠笼」", CageSizes.Game.Medium);
        var large = BindSize("LargeCageRats", "Large Rat Cage", "「大型老鼠笼」", CageSizes.Game.Large);
        var extraLarge = BindSize("ExtraLargeCageRats", "Extra Large Rat Cage", "「超大型老鼠笼」", CageSizes.Game.ExtraLarge);
        var food = Config.Bind("Cages", "FoodUse", 1f, new ConfigDescription(
            "How much food caged rats eat, times the normal amount. 1 is the normal game value, 0.5 is half and 2 is double.\n" +
            "笼中老鼠吃多少食物，按游戏原本食量的倍数计。1 是游戏原本的数值，0.5 是一半，2 是两倍。",
            new AcceptableValueRange<float>(LeastFood, MostFood)));
        var lifespan = Config.Bind("Cages", "RatLifespan", 1f, new ConfigDescription(
            "How long rats live in a cage, times their normal life. 1 is the normal game value and 2 makes them live twice as long. A rat taken out of a cage goes back to its normal time left.\n" +
            "老鼠在笼中能活多久，按正常寿命的倍数计。1 是游戏原本的数值，2 是活两倍长。从笼中取出的老鼠恢复正常的剩余时间。",
            new AcceptableValueRange<float>(LeastLifespan, MostLifespan)));
        var uninstallPrep = Config.Bind("Uninstall", "UninstallPrep", false,
            "Turn this on before you remove Rat Hub, then load your save and go home. Every cage goes back to its normal size, and the rats that no longer fit go to your bag. Make room in your bag if a toast says some are waiting. Then save the game, quit, and remove RatHub.dll. Power, food and lifespan need nothing.\n" +
            "移除 Rat Hub 之前请先打开此项，然后读取存档并回家。所有老鼠笼都会恢复原本的大小，放不下的老鼠会放进背包。如果提示有老鼠在等待，请腾出背包空间。然后存档、退出游戏，再删除 RatHub.dll。发电量、食物和寿命不需要处理。");
        var isLoggingToFile = Config.Bind("Diagnostics", "LogToFile", false, new ConfigDescription(
            "When true, what Rat Hub does is also written to BepInEx\\rat-hub.log, which is kept between game starts. Turn it on when reporting a problem.\n" +
            "设为 true 时，Rat Hub 的操作也会写入 BepInEx\\rat-hub.log，该文件在重启游戏后保留。报告问题时再打开。", null, "ModManager.Advanced"));
        var log = new ModLog(Log, LogFileName);

        // Set before the first log line, since writing to the file stays on until this setting turns it off.
        LiveSettings.Watch(isLoggingToFile, isOn => log.IsFileOn = isOn);

        var hooks = new PatchKit(new Harmony(Guid), log.Write);
        var tuning = new CageTuning(log.Write);
        var uninstall = new UninstallPrep(log.Write);

        log.Write($"===== Rat Hub {Version} started");

        var play = new PlayWatch(PlayHooks.Apply(hooks));
        var session = new RatSession(new GameRats(log.Write), new RatPage(log.Write), play, () => panelKey.Value, log.Write);

        Adapters.GameKeys.Apply(hooks);
        CageHooks.Apply(hooks, log.Write);

        LiveSettings.Watch(() =>
        {
            log.Write($"window key {panelKey.Value}");
            session.KeyChanged();
        }, panelKey);

        LiveSettings.Watch(() =>
        {
            uninstall.Set(uninstallPrep.Value);

            var sizes = uninstallPrep.Value ? CageSizes.Game : new CageSizes(small.Value, medium.Value, large.Value, extraLarge.Value);
            var foodUse = Multiplier.From(food.Value, LeastFood, MostFood);

            tuning.Use(power.Value, foodUse, sizes);
            CageHooks.Lifespan = Multiplier.From(lifespan.Value, LeastLifespan, MostLifespan);

            if (foodUse.IsRejected) log.Write($"FoodUse {food.Value} is out of range, using 1");
            if (CageHooks.Lifespan.IsRejected) log.Write($"RatLifespan {lifespan.Value} is out of range, using 1");

            log.Write($"cages: power {power.Value} a rat, sizes {sizes.Small}/{sizes.Medium}/{sizes.Large}/{sizes.ExtraLarge}, food x{foodUse.Value}, lifespan x{CageHooks.Lifespan.Value}" +
                (uninstallPrep.Value ? ", uninstall prep on (cages at the game's sizes)" : ""));
        }, power, small, medium, large, extraLarge, food, lifespan, uninstallPrep);

        RatTicker.Session = session;
        RatTicker.Tuning = tuning;
        RatTicker.Uninstall = uninstall;
        RatTicker.Log = log.Write;
        AddComponent<RatTicker>();
    }

    private ConfigEntry<int> BindSize(string key, string englishCage, string chineseCage, int gameSize) =>
        Config.Bind("Cages", key, gameSize, new ConfigDescription(
            $"How many rats the {englishCage} holds. {gameSize} is the normal game value. Making it smaller never takes out rats already inside.\n" +
            $"{chineseCage}能装几只老鼠。{gameSize} 是游戏原本的数值。改小不会把已在笼中的老鼠取出。",
            new AcceptableValueRange<int>(1, CageSizes.Most)));
}
