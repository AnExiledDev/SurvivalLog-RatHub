using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using ExiledToolkit.Game;
using ExiledToolkit.Kit;
using ExiledToolkit.Web;
using GameCore.HotUpdate;
using GameCore.HotUpdate.Battle.Logic;
using RatHub.Core;

namespace RatHub.Adapters;

/// <summary>
/// The game's side of the window. Cages are the home furniture with a rat cage part; loose rats are the live rats in
/// the bag, the home storage the game counts for building costs and the auto traps. A move takes the steps the game's
/// cage panel takes, then checks the cage's rat count to see whether it took. Each call fails soft: an exception is
/// logged once per kind of call and answered as a refusal.
/// </summary>
internal sealed class GameRats
{
    /// <summary>RatCageComponent.ReserveHealth, the feed reserve that makes caged rats live longer.</summary>
    private const int HealthReserve = 2;

    private readonly Action<string> _log;
    private readonly HashSet<string> _reportedFailures = new();
    private Task<(IconIndex Icons, string Note)>? _iconScan;
    private IconIndex? _icons;

    public GameRats(Action<string> log)
    {
        _log = log;
    }

    public static bool IsLive => LoadedGame() != null;

    /// <summary>Whether a game is loaded, or null while the game is still putting the world together.</summary>
    public static bool? LiveState()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();

        if (world?._GameTimeManager == null || world._AgentManager?.GetLeadingRole() == null || GameSingleton.Existing<ConfigManager>() == null) return null;

        return IsLive;
    }

    public static bool IsAtHomeNow() => LoadedGame() is { } game && IsAtHome(game.Agents);

    public RatScene Read()
    {
        AreIconsIn();

        try
        {
            return ReadHome();
        }
        catch (Exception ex)
        {
            ReportOnce("reading the rats", ex);

            return new RatScene.NotReady(Texts.ReadFailed.Pick(GameLanguage.IsChinese()));
        }
    }

    /// <summary>The placed cages, for the cage settings to write into. Empty while no game is loaded or away from home.</summary>
    public static List<(Furniture Furniture, RatCageComponent Component)> HomeCages()
    {
        var game = LoadedGame();

        return game != null && IsAtHome(game.Value.Agents) ? CageFurniture(game.Value.Agents) : new List<(Furniture, RatCageComponent)>();
    }

    public Outcome Put(Move move)
    {
        var isChinese = GameLanguage.IsChinese();

        try
        {
            return PutRat(move, isChinese);
        }
        catch (Exception ex)
        {
            ReportOnce("putting a rat in a cage", ex);

            return new Outcome(false, Texts.Failed.Pick(isChinese));
        }
    }

    public Outcome Take(PageCommand.Take take)
    {
        var isChinese = GameLanguage.IsChinese();

        try
        {
            return TakeRat(take, isChinese);
        }
        catch (Exception ex)
        {
            ReportOnce("taking a rat out", ex);

            return new Outcome(false, Texts.Failed.Pick(isChinese));
        }
    }

    /// <summary>The switch on the game's cage panel for whether pets put the rats they catch in this cage.</summary>
    public Outcome LetPets(long cageId, bool isAllowed)
    {
        var isChinese = GameLanguage.IsChinese();

        try
        {
            var game = LoadedGame();

            if (game == null) return new Outcome(false, Texts.NoGame.Pick(isChinese));

            var (_, config, agents, _) = game.Value;

            if (!IsHome(agents)) return new Outcome(false, Texts.Away.Pick(isChinese));
            if (CageOf(agents, cageId) is not { } cage) return new Outcome(false, Texts.CageGone.Pick(isChinese));

            cage.Furniture.OnRatCageSetPetPut(isAllowed);

            var name = NameOf(config, agents, cageId);

            return new Outcome(true, (isAllowed ? Texts.PetsOn : Texts.PetsOff).Say(isChinese, name));
        }
        catch (Exception ex)
        {
            ReportOnce("setting whether pets put rats in a cage", ex);

            return new Outcome(false, Texts.Failed.Pick(isChinese));
        }
    }

    internal static (BattleLogicWorld World, ConfigManager Config, AgentManager Agents, LeadingRole Role)? LoadedGame()
    {
        var world = GameSingleton.Existing<BattleLogicWorld>();
        var config = GameSingleton.Existing<ConfigManager>();
        var agents = world?._AgentManager;
        var role = agents?.GetLeadingRole();

        if (world == null || config == null || agents == null || role == null || world._GameTimeManager?.WorldStateType != WorldStateType.PostDisaster) return null;

        return (world, config, agents, role);
    }

    private RatScene ReadHome()
    {
        var game = LoadedGame();

        if (game == null) return new RatScene.NoGame();

        var (world, config, agents, role) = game.Value;
        var isChinese = GameLanguage.IsChinese();

        if (!IsHome(agents)) return new RatScene.NotReady(Texts.Away.Pick(isChinese));

        var lifespan = CageHooks.Lifespan;
        var found = CageFurniture(agents);
        var numbered = NumberedNames(config, found);
        var cages = new List<Cage>(found.Count);

        for (var i = 0; i < found.Count; i++) cages.Add(ReadCage(world, config, found[i].Furniture, found[i].Component, numbered[i], lifespan));

        return new RatScene.Home(cages, ReadLoose(world, config, role.InstanceId, isChinese));
    }

    private Cage ReadCage(BattleLogicWorld world, ConfigManager config, Furniture furniture, RatCageComponent component, string name, Multiplier lifespan)
    {
        return new Cage(furniture.InstanceId, name, component.MaxMouseSlots, ReadCaged(config, component, lifespan))
        {
            Icon = FurnitureIcon(config, furniture.AgentConfigId),
            Work = ReadWork(world, config, furniture, component),
        };
    }

    private List<CagedRat> ReadCaged(ConfigManager config, RatCageComponent component, Multiplier lifespan)
    {
        var rats = new List<CagedRat>();
        var mice = component.GetMice();
        var cageBonus = CageBonus(component);

        for (var slot = 0; mice != null && slot < mice.Count; slot++)
        {
            var mouse = mice[slot];

            if (mouse == null) continue;

            var item = ItemRow(config, mouse.ConfigId);
            var life = item?.Life ?? 0;

            rats.Add(new CagedRat(slot, mouse.ConfigId, ItemName(config, item, mouse.ConfigId), ItemIcon(item), Lifespan.CagedDays(mouse.RemainLifeSeconds, lifespan, cageBonus), Lifespan.CagedMaxDays(life, lifespan, cageBonus)));
        }

        return rats;
    }

    /// <summary>
    /// The numbers the game's cage panel shows. If they can't be read the rats still show, without them.
    /// </summary>
    private CageWork? ReadWork(BattleLogicWorld world, ConfigManager config, Furniture furniture, RatCageComponent component)
    {
        try
        {
            var panel = furniture.BuildRatCagePanelData();

            if (panel == null) return null;

            var power = world._PowerManager.GetRatCageOutput(furniture, component);
            var stop = panel.IsRunning ? CageStop.Running : (CageStop)panel.StopReason;
            var feeds = new List<FeedBonus>(3);

            if (panel.FeedPowerPct > 0) feeds.Add(new FeedBonus(FeedKind.Power, panel.FeedPowerPct, panel.FeedPowerHours));
            if (panel.FeedFoodPct > 0) feeds.Add(new FeedBonus(FeedKind.Food, panel.FeedFoodPct, panel.FeedFoodHours));
            if (panel.FeedLifePct > 0) feeds.Add(new FeedBonus(FeedKind.Life, panel.FeedLifePct, panel.FeedLifeHours));

            return new CageWork(stop, power, panel.PerMousePower, panel.FoodPool, panel.AvailDays, ReadMeal(world, config, panel), panel.CatBonusPct, panel.CatWatching, feeds, panel.PetSwitchShow, panel.PetPutAllowed);
        }
        catch (Exception ex)
        {
            ReportOnce("reading a cage's power and food", ex);

            return null;
        }
    }

    private Meal? ReadMeal(BattleLogicWorld world, ConfigManager config, RatCagePanelData panel)
    {
        var item = panel.ConsumeHeadItemId == 0 ? null : world._ItemManager?.GetItemData(panel.ConsumeHeadItemId);

        if (item == null) return null;

        var row = ItemRow(config, item.ItemConfigId);

        return new Meal(ItemName(config, row, item.ItemConfigId), ItemIcon(row), 1f - panel.ConsumeHeadPct);
    }

    /// <summary>
    /// Every live rat the player can reach. Storage the game leaves out of crafting and eating (locked bags, the brew
    /// barrel and other machine bins) is skipped, the same as Trap Hub skips it for bait. The game does not count what an
    /// auto trap holds as storage, so those rats are read from the traps.
    /// </summary>
    private List<LooseRat> ReadLoose(BattleLogicWorld world, ConfigManager config, long roleId, bool isChinese)
    {
        var loose = new List<LooseRat>();
        var available = world._ItemManager?.GetAllAvailableItems(roleId);
        var places = new Dictionary<long, string>();

        for (var i = 0; available != null && i < available.Count; i++)
        {
            var item = available[i];

            if (item == null || item.ItemCount <= 0 || !IsLiveRat(item.ItemConfigId)) continue;
            if (item.OwnerId != roleId && ItemManager.IsExcludedFromCostPool(item.OwnerId)) continue;

            var place = item.OwnerId == roleId ? Texts.Bag.Pick(isChinese) : PlaceName(world, config, places, item.OwnerId, isChinese);

            loose.Add(ReadLooseRat(world, config, item, place));
        }

        AddTrapRats(world, config, loose, isChinese);

        return loose;
    }

    private LooseRat ReadLooseRat(BattleLogicWorld world, ConfigManager config, ItemData item, string place)
    {
        var row = ItemRow(config, item.ItemConfigId);
        var days = Lifespan.LooseDays(item.StartTime, item.TimeLeft, world._GameTimeManager?.GetHour() ?? 0, item.TimeScale);

        return new LooseRat(item.InstanceId, item.ItemConfigId, ItemName(config, row, item.ItemConfigId), ItemIcon(row), days, place, IsIntact(item, row));
    }

    /// <summary>The live rats stored in the auto traps at home. If they can't be read, the other rats still show.</summary>
    private void AddTrapRats(BattleLogicWorld world, ConfigManager config, List<LooseRat> loose, bool isChinese)
    {
        try
        {
            if (world._TrapManager is not { } traps || traps._placedTraps is not { } placed) return;

            foreach (var trap in placed.Values)
            {
                if (trap == null || TrapRow(config, trap) is not { Prey_Capacity: > 0 } row || !traps.IsTrapInHomeScope(trap)) continue;

                var stored = world._ItemManager?.GetTrapStoreItems(trap.InstanceId);
                var place = GameNames.NonEmpty(GameNames.Translate(config, row.Name)) ?? Texts.Trap.Pick(isChinese);

                for (var i = 0; stored != null && i < stored.Count; i++)
                {
                    if (stored[i] is { ItemCount: > 0 } item && IsLiveRat(item.ItemConfigId)) loose.Add(ReadLooseRat(world, config, item, place) with { IsInTrap = true });
                }
            }
        }
        catch (Exception ex)
        {
            ReportOnce("reading the rats in traps", ex);
        }
    }

    private Outcome PutRat(Move move, bool isChinese)
    {
        var game = LoadedGame();

        if (game == null) return new Outcome(false, Texts.NoGame.Pick(isChinese));

        var (world, config, agents, _) = game.Value;

        if (!IsHome(agents)) return new Outcome(false, Texts.Away.Pick(isChinese));
        if (CageOf(agents, move.CageId) is not { } cage) return new Outcome(false, Texts.CageGone.Pick(isChinese));

        var cageName = NameOf(config, agents, move.CageId);
        var item = world._ItemManager?.GetItemData(move.ItemId);

        if (item == null || item.ItemCount <= 0 || !IsLiveRat(item.ItemConfigId)) return new Outcome(false, Texts.RatGone.Pick(isChinese));

        var ratId = item.ItemConfigId;
        var ownerId = item.OwnerId;
        var isInTrap = TrapStoreConfig.IsStoreOwner(ownerId);

        // A trap that breaks drops the rats it still holds on the floor.
        if (move.IsFromTrap && !isInTrap) return new Outcome(false, Texts.RatGone.Pick(isChinese));

        var row = ItemRow(config, ratId);
        var ratName = ItemName(config, row, ratId);

        if (!IsIntact(item, row)) return new Outcome(false, Texts.CantCage.Say(isChinese, ratName));

        CageTuning.Apply(cage.Component);

        if (cage.Component.IsFull()) return new Outcome(false, Texts.CageFull.Say(isChinese, cageName));

        var before = MouseCount(cage.Component);

        cage.Furniture.OnRatCageMouseAdd(move.ItemId);

        if (MouseCount(cage.Component) <= before) return new Outcome(false, Texts.Refused.Say(isChinese, ratName, cageName));
        if (isInTrap) SettleTrap(world, config, TrapStoreConfig.ToTrapInstanceId(ownerId), ratId);

        return new Outcome(true, Texts.PutOne.Say(isChinese, ratName, cageName));
    }

    /// <summary>
    /// What the game does after the player takes a catch out of an auto trap (TrapManager.OnTakeTrapStoreItem): the
    /// catch reward, the wear on the trap, and room for the next catch. The rat is already in its cage, so a failure here
    /// is only logged.
    /// </summary>
    private void SettleTrap(BattleLogicWorld world, ConfigManager config, long trapId, int ratId)
    {
        try
        {
            if (world._TrapManager is not { } traps || PlacedTrapOf(traps, trapId) is not { } trap || TrapRow(config, trap) is not { } row) return;

            var seedGains = new Il2CppSystem.Collections.Generic.List<Il2CppSystem.Collections.Generic.KeyValuePair<int, int>>();

            traps.SettleTakenStoreItem(trap, row, ratId, seedGains);
            TrapManager.PopSeedGains(seedGains);
            traps.AfterStoreTaken(trap, 1);
        }
        catch (Exception ex)
        {
            ReportOnce("settling a trap after taking its rat", ex);
        }
    }

    private static PlacedTrap? PlacedTrapOf(TrapManager traps, long trapId)
    {
        if (traps._placedTraps is not { } placed) return null;

        foreach (var trap in placed.Values)
        {
            if (trap != null && trap.InstanceId == trapId) return trap;
        }

        return null;
    }

    private static Config_Trap? TrapRow(ConfigManager config, PlacedTrap trap)
    {
        var rows = config._Config_Trap_Dict;

        return rows != null && rows.TryGetValue(trap.TrapConfigId, out var row) ? row : null;
    }

    private Outcome TakeRat(PageCommand.Take take, bool isChinese)
    {
        var game = LoadedGame();

        if (game == null) return new Outcome(false, Texts.NoGame.Pick(isChinese));

        var (_, config, agents, role) = game.Value;

        if (!IsHome(agents)) return new Outcome(false, Texts.Away.Pick(isChinese));
        if (CageOf(agents, take.CageId) is not { } cage) return new Outcome(false, Texts.CageGone.Pick(isChinese));
        if (RatPick.Find(ReadCaged(config, cage.Component, CageHooks.Lifespan), take) is not { } rat) return new Outcome(false, Texts.RatGone.Pick(isChinese));

        return TryTakeToBag(cage.Furniture, cage.Component, rat.Slot, role.InstanceId)
            ? new Outcome(true, Texts.TookOne.Say(isChinese, rat.Name))
            : new Outcome(false, Texts.BagFull.Pick(isChinese));
    }

    /// <summary>
    /// The steps of the game's OnRatCageMouseReturn, without the bag full message it shows of its own. False when the
    /// rat does not fit in the bag.
    /// </summary>
    private static bool TryTakeToBag(Furniture furniture, RatCageComponent cage, int slot, long roleId)
    {
        if (!Furniture.TryRestoreRatCageMouseToBag(roleId, cage.GetMice()[slot])) return false;

        cage.RemoveMouse(slot);
        furniture.NotifyRatCageUpdated();

        return true;
    }

    private static List<(Furniture Furniture, RatCageComponent Component)> CageFurniture(AgentManager agents)
    {
        var found = new List<(Furniture, RatCageComponent)>();
        var furnitures = agents.GetAllFurnitures();

        for (var i = 0; furnitures != null && i < furnitures.Count; i++)
        {
            if (furnitures[i] is not { } furniture) continue;
            if (AgentTools.GetAgentComponent<RatCageComponent>(furniture) is not { } component) continue;

            found.Add((furniture, component));
        }

        return found;
    }

    private static IReadOnlyList<string> NumberedNames(ConfigManager config, List<(Furniture Furniture, RatCageComponent Component)> cages)
    {
        var names = new List<string>(cages.Count);

        foreach (var (furniture, _) in cages) names.Add(FurnitureName(config, furniture.AgentConfigId) ?? $"Cage {furniture.InstanceId}");

        return CageNames.Numbered(names);
    }

    /// <summary>The cage's name with its number, as the window lists it.</summary>
    private static string NameOf(ConfigManager config, AgentManager agents, long cageId)
    {
        var cages = CageFurniture(agents);
        var index = cages.FindIndex(cage => cage.Furniture.InstanceId == cageId);

        return index < 0 ? "" : NumberedNames(config, cages)[index];
    }

    private static (Furniture Furniture, RatCageComponent Component)? CageOf(AgentManager agents, long cageId)
    {
        var furniture = agents.GetAgent(cageId)?.TryCast<Furniture>();
        var component = furniture == null ? null : AgentTools.GetAgentComponent<RatCageComponent>(furniture);

        return furniture != null && component != null ? (furniture, component) : null;
    }

    internal static int MouseCount(RatCageComponent component) => component.GetMice()?.Count ?? 0;

    /// <summary>The cage's life bonus as its panel counts it: from the cage's upgrades and its health reserve.</summary>
    private static float CageBonus(RatCageComponent component) =>
        Lifespan.CageBonus(RatCageEnhanceRules.LifeExtendSum(component.IsReserveOn(HealthReserve), idleByGrid: false));

    private static bool IsLiveRat(int configId)
    {
        var liveToCorpse = RatCageComponent.LiveToCorpse;

        return liveToCorpse != null && liveToCorpse.ContainsKey(configId);
    }

    /// <summary>The game's test for a rat that can go in a cage: one that was never partially eaten.</summary>
    private static bool IsIntact(ItemData item, Config_Item? row)
    {
        var most = ItemValueDisplayHelper.GetEffectiveMaxUseTimes(item, row);

        return most <= 1 || item.UseTimes <= 0 || item.UseTimes >= most;
    }

    private bool IsHome(AgentManager agents)
    {
        try
        {
            return agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId());
        }
        catch (Exception ex)
        {
            ReportOnce("home check", ex);

            return false;
        }
    }

    /// <summary>The same check for the settings writers, which have their own failure log.</summary>
    private static bool IsAtHome(AgentManager agents) => agents.IsHomeMap(ExploreSearchStateManager.GetCurrentMapId());

    private static string PlaceName(BattleLogicWorld world, ConfigManager config, Dictionary<long, string> places, long ownerId, bool isChinese)
    {
        if (places.TryGetValue(ownerId, out var known)) return known;

        var furniture = world._AgentManager?.GetAgent(ownerId)?.TryCast<Furniture>();
        var name = (furniture == null ? null : FurnitureName(config, furniture.AgentConfigId)) ?? Texts.Storage.Pick(isChinese);

        places[ownerId] = name;

        return name;
    }

    private static string? FurnitureName(ConfigManager config, int furnitureConfigId)
    {
        var rows = config._Config_Furniture_Dict;

        if (rows == null || !rows.TryGetValue(furnitureConfigId, out var row)) return null;

        return GameNames.NonEmpty(GameNames.Translate(config, row?.Name));
    }

    private string? FurnitureIcon(ConfigManager config, int furnitureConfigId)
    {
        var rows = config._Config_Furniture_Dict;

        return rows != null && rows.TryGetValue(furnitureConfigId, out var row) && row != null ? Icons().Resolve(GameNames.NonEmpty(row.ICON)) : null;
    }

    private static Config_Item? ItemRow(ConfigManager config, int configId)
    {
        var rows = config._Config_Item_Dict;

        return rows != null && rows.TryGetValue(configId, out var row) ? row : null;
    }

    private static string ItemName(ConfigManager config, Config_Item? item, int id) => GameNames.ItemName(config, item) ?? $"Item {id}";

    private string? ItemIcon(Config_Item? item) => item == null ? null : Icons().Resolve(GameNames.NonEmpty(item.WebIcon) ?? GameNames.NonEmpty(item.Icon));

    private IconIndex Icons() => _icons ?? IconIndex.Empty;

    /// <summary>Whether the web icons are indexed. Exiled's Toolkit walks the icon folder once for every mod, on a worker thread.</summary>
    private bool AreIconsIn()
    {
        if (_icons != null) return true;

        _iconScan ??= WebIcons.StartScan();

        if (!_iconScan.IsCompleted) return false;

        var (icons, note) = _iconScan.Result;

        _icons = icons;
        _iconScan = null;
        _log(note);

        return true;
    }

    private void ReportOnce(string operation, Exception ex)
    {
        if (_reportedFailures.Add(operation)) _log($"{operation} failed (each kind reported once): {ex}");
    }
}
