using System.Collections.Generic;
using ExiledToolkit.Kit;

namespace RatHub.Core;

/// <summary>The words the mod puts on screen: press results, reasons and the window's labels.</summary>
public static class Texts
{
    private const string Log = "BepInEx/LogOutput.log";

    public static readonly Phrase Source = new("Rat Hub", "老鼠笼中心");
    public static readonly Phrase NoGame = new("Load a game first.", "请先载入游戏。");
    public static readonly Phrase Away = new("You are away from home. Rat Hub only works while you are home.", "你不在家中。老鼠笼中心只能在家中使用。");
    public static readonly Phrase ReadFailed = new("Rat Hub could not read your rats, see " + Log + ".", "无法读取老鼠，详见 " + Log + "。");
    public static readonly Phrase Failed = new("Rat Hub failed, see " + Log + ".", "Rat Hub 出错，详见 " + Log + "。");
    public static readonly Phrase Bag = new("your bag", "背包");
    public static readonly Phrase Storage = new("storage", "储物");
    public static readonly Phrase Trap = new("a trap", "陷阱");

    public static readonly Phrase PutOne = new("{0} went into {1}.", "{0}已放进{1}。");
    public static readonly Phrase TookOne = new("{0} went to your bag.", "{0}已放进背包。");
    public static readonly Phrase BagFull = new("Your bag is full or too heavy, so the rat stays in the cage.", "背包已满或超重，老鼠留在笼子里。");
    public static readonly Phrase CageFull = new("{0} is full.", "{0}已经满了。");
    public static readonly Phrase CageGone = new("That cage is gone.", "这个笼子已经不在了。");
    public static readonly Phrase RatGone = new("That rat is not there anymore.", "这只老鼠已经不在了。");
    public static readonly Phrase CantCage = new("{0} can't go in a cage.", "{0}不能放进笼子。");
    public static readonly Phrase Refused = new("The game would not put {0} in {1}.", "游戏没有把{0}放进{1}。");
    public static readonly Phrase PetsOn = new("Pets can put rats in {0} now.", "宠物现在可以把老鼠放进{0}。");
    public static readonly Phrase PetsOff = new("Pets won't put rats in {0} anymore.", "宠物不会再把老鼠放进{0}。");
    public static readonly Phrase NothingToFill = new("No loose rats can go in a cage.", "没有能放进笼子的老鼠。");
    public static readonly Phrase NoCages = new("No rat cages at home. Build one first.", "家中没有老鼠笼。请先建造一个。");
    public static readonly Phrase AllFull = new("Every cage is full.", "所有笼子都满了。");
    public static readonly Phrase StillFilling = new("Rat Hub is still filling your cages.", "还在装笼，请稍等。");
    public static readonly Counted Filled = new(new("{0} rat went into a cage.", "已把 {0} 只老鼠放进笼子。"), new("{0} rats went into cages.", "已把 {0} 只老鼠放进笼子。"));
    public static readonly Counted FillMissed = new(new("{0} rat could not go in.", "{0} 只老鼠没能放进去。"), new("{0} rats could not go in.", "{0} 只老鼠没能放进去。"));

    /// <summary>How a fill went, with the rats that could not go in when there were any.</summary>
    public static string FillResult(bool isChinese, int put, int missed) =>
        JoinTexts.Sentences(isChinese, new[] { Filled.Say(isChinese, put), missed > 0 ? FillMissed.Say(isChinese, missed) : "" });

    public static readonly Counted UninstallNeedsRoom = new(
        new("Rat Hub uninstall: make room in your bag for {0} more rat. It is from a cage holding more than the normal number.",
            "Rat Hub 卸载：请在背包里再腾出 {0} 只老鼠的位置。它来自装得比原本数量多的笼子。"),
        new("Rat Hub uninstall: make room in your bag for {0} more rats. They are from cages holding more than the normal number.",
            "Rat Hub 卸载：请在背包里再腾出 {0} 只老鼠的位置。它们来自装得比原本数量多的笼子。"));
    public static readonly Phrase UninstallDone = new(
        "Rat Hub uninstall: every cage is back to its normal size. Save, quit, then remove the mod.",
        "Rat Hub 卸载：所有笼子都已恢复原本大小。请保存并退出游戏，然后移除本模组。");

    /// <summary>The window's labels, handed to page.js in the game's language.</summary>
    public static readonly IReadOnlyList<(string Key, Phrase Phrase)> Page = new (string, Phrase)[]
    {
        ("title", Source),
        ("subtitle", new("Every living rat at home and how long it has left", "家中所有活着的老鼠和剩余寿命")),
        ("tip", new("Rat Hub: your rats and their cages", "老鼠笼中心：你的老鼠和老鼠笼")),
        ("cages", new("Rat cages", "老鼠笼")),
        ("loose", new("Loose rats", "笼外的老鼠")),
        ("fill", new("Fill all cages", "装满所有笼子")),
        ("filling", new("Filling cages, {0} to go", "正在装笼，还剩 {0} 只")),
        ("take", new("Take out", "取出")),
        ("put", new("Put in cage", "放进笼子")),
        ("goesTo", new("Rats go into: {0}", "老鼠会放进：{0}")),
        ("pickCage", new("Click a cage to put rats in it. Click a rat to take it out.", "点一个笼子，把老鼠放进去。点一只老鼠把它取出来。")),
        ("run", new("Generating", "发电中")),
        ("noRats", new("No rats", "无老鼠")),
        ("noFood", new("No food", "缺食物")),
        ("mains", new("Mains power is on", "市电正常")),
        ("battery", new("Battery full", "蓄电已满")),
        ("power", new("{0} power / 10 min", "{0} 电力 / 10 分钟")),
        ("could", new("{0} power / 10 min when running", "运行时 {0} 电力 / 10 分钟")),
        ("each", new("{0} per rat", "每鼠 {0}")),
        ("satiety", new("{0} satiety left", "剩余饱腹度 {0}")),
        ("eating", new("Eating: {0} ({1}%)", "正在吃：{0}（{1}%）")),
        ("catHome", new("Cat at home: power +{0}%", "猫在家：发电 +{0}%")),
        ("catHere", new("Cat watching: power +{0}%", "猫在监工：发电 +{0}%")),
        ("feed0", new("Power +{0}%", "发电 +{0}%")),
        ("feed1", new("Food use -{0}%", "耗粮 -{0}%")),
        ("feed2", new("Lifespan +{0}%", "寿命 +{0}%")),
        ("pets", new("Pets can put rats here", "宠物可以放入老鼠")),
        ("cantCage", new("{0}. Can't go in a cage.", "{0}。不能放进笼子。")),
        ("noCages", NoCages),
        ("noLoose", new("No live rats in your bag, storage or traps.", "背包、储物和陷阱里没有活着的老鼠。")),
        ("allFull", AllFull),
        ("noGame", NoGame),
        ("escClose", new("Esc closes the window", "按 Esc 关闭窗口")),
        ("keyClose", new("{0} or Esc closes the window", "按 {0} 或 Esc 关闭窗口")),
    };

    /// <summary>
    /// The window's counts, sent as "name.one" and "name". {0} is the count the line is picked by; days can have a
    /// decimal, such as 1.5.
    /// </summary>
    public static readonly IReadOnlyList<(string Name, Counted Counted)> PageCounts = new (string, Counted)[]
    {
        ("count", new(new("{1} of {0} rat", "{1} / {0} 只"), new("{1} of {0} rats", "{1} / {0} 只"))),
        ("free", new(new("{0} empty spot", "{0} 个空位"), new("{0} empty spots", "{0} 个空位"))),
        ("caged", new(new("{0} caged rat", "笼中 {0} 只"), new("{0} caged rats", "笼中 {0} 只"))),
        ("hungry", new(new("{0} cage has no food", "{0} 个笼子缺食物"), new("{0} cages have no food", "{0} 个笼子缺食物"))),
        ("dying", new(new("{0} rat has under a day left", "{0} 只老鼠寿命不足一天"), new("{0} rats have under a day left", "{0} 只老鼠寿命不足一天"))),
        ("foodDays", new(new("Food for {0} day", "食物够吃 {0} 天"), new("Food for {0} days", "食物够吃 {0} 天"))),
        ("hours", new(new("{0} hour left", "还剩 {0} 小时"), new("{0} hours left", "还剩 {0} 小时"))),
        ("days", new(new("{0} day left", "还剩 {0} 天"), new("{0} days left", "还剩 {0} 天"))),
        ("daysOf", new(new("{1} of {0} day left", "还剩 {1} / {0} 天"), new("{1} of {0} days left", "还剩 {1} / {0} 天"))),
        ("daysIn", new(new("{0} day left, in {1}", "还剩 {0} 天，在{1}"), new("{0} days left, in {1}", "还剩 {0} 天，在{1}"))),
    };

    /// <summary>The words page.js reads by name, sent in the game's language and again when the translation changes.</summary>
    public static readonly ExiledToolkit.Web.PageWords Words = new("window.__slrathubWords", Page, PageCounts);
}
