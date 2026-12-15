using Microsoft.Xna.Framework;
using StardewAlchemy.Core.Witchcraft;
using StardewAlchemy.Forms;
using StardewAlchemy.Witchcraft;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;
using SObject = StardewValley.Object;
using WC = StardewAlchemy.Witchcraft.Witchcraft;
using Grimoire = StardewAlchemy.Core.Witchcraft.Grimoire;

namespace StardewAlchemy.Testing;

/// <summary>Play tests for the Witch's Cauldron, the witch's room, crops, brews and pranks.</summary>
internal static class WitchPlayTests
{
    public static void Register(IModMasterTestApi tests)
    {
        tests.AddScenario("witch-data", "Witch items, furniture, crops and recipes are in the game's data, with their art", Data);
        tests.AddScenario("witch-cauldron", "Fill the cauldron, add an ingredient, need power from decorations, brew in game time, bottle into vials", Cauldron);
        tests.AddScenario("witch-room", "Every decoration draws (animated ones animate) and counts for the cauldron's power", Room);
        tests.AddScenario("witch-crops", "Wolfsbane, mandrake and moonpetal grow through their stages and harvest", Crops);
        tests.AddScenario("witch-brews", "Every brew does what it says: buffs, night vision, the Werewolf and Wolfsbane draughts", Brews);
        tests.AddScenario("witch-pranks", "Pranks on a villager: toads, sneezes, squeaks and a hat swap, with no friendship change", PranksTest);
        tests.AddCoverage("witchcraft", "The Witch's Cauldron, the witch's room, crops and brews (phases 3-4)",
            new[] { "witch-data", "witch-cauldron", "witch-room", "witch-crops", "witch-brews" });
        tests.AddScenario("witch-bite", "The early Werewolf Draught (water and the fur tuft, no power) and the secret bite: drinking it before the story ends bites, the Wolfsbane Draught cures it; the cauldron comes the morning after the stakeout", BiteTest);
        tests.AddScenario("witch-notebook", "Abigail's notebook (Episode 1) opens the book at the mystery from its item", NotebookTest);
        tests.AddScenario("witch-grimoire", "The Grimoire opens from its item, its chapters open as you go, and every open chapter draws", GrimoireTest);
        tests.AddScenario("witch-grimoire-deck", "On a Steam Deck screen (1280x800), at UI zoom 100% and 125%, the Grimoire and Abigail's notebook fit: tabs, close button and every page inside the screen", DeckFitTest);
        tests.AddScenario("witch-stink-fart", "Ultra Smelling and the Super Fart Bomb: stink wisps and big fart clouds from behind, on a villager and on you, all day until bedtime", StinkFartTest);
        tests.AddCoverage("pranks", "Pranks (phase 5)", new[] { "witch-pranks", "witch-stink-fart" });
        tests.AddCoverage("grimoire", "The Grimoire guide book", new[] { "witch-grimoire" });
    }

    private static Farmer Who => Game1.player;

    /// <summary>Mod Master's Reset leaves furniture: clear it too.</summary>
    private static void Clear(IPlayTest t)
    {
        t.Reset();
        t.Location.furniture.Clear();
    }

    private static Furniture PlaceFurniture(IPlayTest t, string qualifiedId, Vector2 tile)
    {
        var f = ItemRegistry.Create<Furniture>(qualifiedId);
        f.SetPlacement(tile);
        t.Location.furniture.Add(f);
        return f;
    }

    private static IEnumerable<object?> Data(IPlayTest t)
    {
        foreach (var item in WitchItems.Objects)
        {
            var made = ItemRegistry.Create(item.QualifiedId);
            t.Check($"{item.Name} exists", !ItemRegistry.GetDataOrErrorItem(item.QualifiedId).IsErrorItem, made.DisplayName);
        }
        foreach (var f in WitchDecor.All)
        {
            var data = ItemRegistry.GetDataOrErrorItem(f.QualifiedId);
            t.Check($"{f.Name} exists", !data.IsErrorItem, data.DisplayName);
            var furniture = ItemRegistry.Create<Furniture>(f.QualifiedId);
            t.Check($"{f.Name} is {f.Width / 16}x{f.Height / 16} tiles drawn, {f.FootprintWidth} wide", furniture.sourceRect.Width == f.Width && furniture.sourceRect.Height == f.Height,
                $"source {furniture.sourceRect.Value}");
            t.Check($"{f.Name} has a crafting recipe", CraftingRecipe.craftingRecipes.ContainsKey(f.Id));
        }
        var crops = DataLoader.Crops(Game1.content);
        foreach (var c in WitchCrops.All)
            t.Check($"{c.Harvest.Name} crop", crops.TryGetValue(c.Seed.Id, out var cd) && cd.HarvestItemId == c.Harvest.QualifiedId);
        var tex = Game1.content.Load<Microsoft.Xna.Framework.Graphics.Texture2D>(WitchContent.CropTexture);
        t.Check("the crop sheet is repacked into the game's layout", tex.Width == 256 && tex.Height == 64, $"{tex.Width}x{tex.Height}");
        var shop = DataLoader.Shops(Game1.content);
        t.Check("Krobus sells the witch seeds", shop["ShadowShop"].Items.Any(i => i.ItemId == WitchItems.MandrakeSeeds.QualifiedId));
        yield return t.WaitTicks(1);
    }

    private static IEnumerable<object?> Cauldron(IPlayTest t)
    {
        Clear(t);
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        WC.Unlock(who, giveCauldron: false);
        var cauldron = PlaceFurniture(t, WitchDecor.Cauldron.QualifiedId, t.Tile(4, 2));
        t.StandAt(t.Tile(4, 3), 0);
        yield return t.WaitTicks(5);

        t.Step("fill with water from the watering can");
        t.Hold("(T)WateringCan");
        if (who.CurrentTool is StardewValley.Tools.WateringCan can)
            can.WaterLeft = can.waterCanMax;
        t.Check("the action fills the pot", cauldron.checkForAction(who));
        t.Check("water is in", WC.StateOf(cauldron).Base == BrewBase.Water, WC.StateOf(cauldron).Encode());
        t.CloseMenu();
        t.HoldNothing();

        t.Step("add moonpetal and try with no decorations");
        t.Give(WitchItems.Moonpetal.QualifiedId, 2);
        WC.SetState(cauldron, WC.StateOf(cauldron).WithMain(WitchItems.Moonpetal.QualifiedId));
        t.Check("no power, no brew", WC.StartBrew(cauldron, t.Location, who) == "low-power");
        Game1.activeClickableMenu = new CauldronMenu(cauldron, t.Location);
        yield return t.WaitTicks(10);
        yield return t.Screenshot("cauldron menu: no power yet");
        t.CloseMenu();

        t.Step("decorate");
        PlaceFurniture(t, WitchDecor.CandleCluster.QualifiedId, t.Tile(2, 2));
        PlaceFurniture(t, WitchDecor.CandleCluster.QualifiedId, t.Tile(7, 2));
        PlaceFurniture(t, WitchDecor.SkullCandle.QualifiedId, t.Tile(1, 4));
        int power = WC.PowerOf(t.Location, cauldron);
        t.Check("decorations give power", power == 1 + 1 + 2, $"power {power}");

        t.Step("brew Owl's Eye");
        t.Check("the brew starts", WC.StartBrew(cauldron, t.Location, who) == "");
        t.Check("brewing", WC.StateOf(cauldron).PhaseAt(WC.Now) == CauldronPhase.Brewing);
        yield return t.WaitTicks(30);
        yield return t.Screenshot("cauldron brewing among the candles");
        foreach (var s in t.TimePasses(Brewing.OwlsEye.Minutes / 10))
            yield return s;
        t.Check("ready after two game hours", WC.StateOf(cauldron).PhaseAt(WC.Now) == CauldronPhase.Ready, $"left {WC.StateOf(cauldron).MinutesLeft(WC.Now)} min");
        yield return t.WaitTicks(20);
        yield return t.Screenshot("cauldron ready");

        t.Step("bottle it");
        t.Check("no vials, no bottles", WC.Bottle(cauldron, t.Location, who) == 0);
        t.Give(WitchItems.EmptyVial.QualifiedId, 5);
        int made = WC.Bottle(cauldron, t.Location, who);
        t.Check("two bottles of Owl's Eye", made == Brewing.OwlsEye.Doses && t.Carried(WitchItems.OwlsEye.QualifiedId) == made, $"made {made}");
        t.Check("vials used", t.Carried(WitchItems.EmptyVial.QualifiedId) == 5 - made);
        t.Check("the pot is empty again", WC.StateOf(cauldron).PhaseAt(WC.Now) == CauldronPhase.Empty);
        t.Check("the brew counts", WC.BrewsMade(who) >= made);

        t.Step("a stronger brew needs more power");
        WC.SetState(cauldron, CauldronState.Empty.WithBase(BrewBase.Water).WithMain(WitchItems.Moonpetal.QualifiedId).WithAddIn("(O)340"));
        t.Check("honey makes it need more power", WC.StartBrew(cauldron, t.Location, who) == "low-power");
        PlaceFurniture(t, WitchDecor.CrystalBall.QualifiedId, t.Tile(8, 4));
        PlaceFurniture(t, WitchDecor.MortarPestle.QualifiedId, t.Tile(0, 2));
        t.Check("with more pieces it brews", WC.StartBrew(cauldron, t.Location, who) == "", $"power {WC.PowerOf(t.Location, cauldron)}");
        foreach (var s in t.TimePasses(Brewing.OwlsEye.Minutes / 10))
            yield return s;
        WC.Bottle(cauldron, t.Location, who);
        t.Check("the bottles are silver quality", who.Items.Any(i => i?.QualifiedItemId == WitchItems.OwlsEye.QualifiedId && i.Quality == 1));
        Clear(t);
    }

    private static IEnumerable<object?> Room(IPlayTest t)
    {
        Clear(t);
        var cauldron = PlaceFurniture(t, WitchDecor.Cauldron.QualifiedId, t.Tile(4, 3));
        int x = 0;
        foreach (var d in WitchDecor.Decorations)
        {
            int col = x % 10, row = x / 10 == 0 ? 0 : 4;
            PlaceFurniture(t, d.QualifiedId, t.Tile(col, row));
            x += d.Width / 16;
        }
        WC.SetState(cauldron, CauldronState.Empty.WithBase(BrewBase.Water).WithMain(WitchItems.Moonpetal.QualifiedId).Start(Brewing.OwlsEye, WC.Now));
        t.StandAt(t.Tile(3, 5), 2);
        int power = WC.PowerOf(t.Location, cauldron);
        int expected = WitchDecor.Power(WitchDecor.Decorations.Select(d => d.Id));
        t.Check("one of every piece counts", power == expected, $"power {power}, expected {expected} of {WitchDecor.MaxPower}");
        yield return t.WaitTicks(40);
        yield return t.Screenshot("the witch's room: every decoration, cauldron brewing");
        yield return t.CaptureFrames("witch room animation", 8, 15);
        Clear(t);
    }

    private static IEnumerable<object?> Crops(IPlayTest t)
    {
        Clear(t);
        int i = 0;
        var dirts = new List<(WitchCrop Crop, HoeDirt Dirt, Vector2 Tile)>();
        foreach (var c in WitchCrops.All)
        {
            var tile = t.Tile(1 + i * 3, 2);
            var dirt = new HoeDirt(1, t.Location);
            t.Location.terrainFeatures.Add(tile, dirt);
            dirt.crop = new Crop(c.Seed.Id, (int)tile.X, (int)tile.Y, t.Location);
            dirts.Add((c, dirt, tile));
            i++;
        }
        yield return t.WaitTicks(5);
        t.Step("grow day by day");
        for (int day = 0; day < 12; day++)
            foreach (var (c, dirt, _) in dirts)
            {
                dirt.state.Value = 1;
                if (dirt.crop != null && !dirt.crop.fullyGrown.Value && dirt.crop.currentPhase.Value < dirt.crop.phaseDays.Count - 1)
                    dirt.crop.newDay(1);
            }
        foreach (var (c, dirt, tile) in dirts)
        {
            bool grown = dirt.crop != null && dirt.crop.currentPhase.Value >= dirt.crop.phaseDays.Count - 1;
            t.Check($"{c.Harvest.Name} grows to harvest", grown, $"phase {dirt.crop?.currentPhase.Value}");
        }
        t.StandAt(t.Tile(4, 4), 0);
        yield return t.WaitTicks(5);
        yield return t.Screenshot("witch crops ready to harvest");

        t.Step("every growth stage, side by side");
        Clear(t);
        int col = 0;
        foreach (var c in WitchCrops.All)
            for (int phase = 0; phase <= c.DaysInPhase.Length; phase++, col++)
            {
                var tile = t.Tile(col % 10, 1 + col / 10 * 2);
                var dirt = new HoeDirt(1, t.Location);
                t.Location.terrainFeatures.Add(tile, dirt);
                dirt.crop = new Crop(c.Seed.Id, (int)tile.X, (int)tile.Y, t.Location);
                dirt.crop.currentPhase.Value = Math.Min(phase, c.DaysInPhase.Length);
                dirt.crop.updateDrawMath(tile);
            }
        yield return t.WaitTicks(5);
        yield return t.Screenshot("witch crops: every stage of the three crops");

        t.Step("harvest");
        var first = t.Location.terrainFeatures.Pairs.Select(p => p.Value).OfType<HoeDirt>().FirstOrDefault(d => d.crop != null && d.crop.currentPhase.Value >= d.crop.phaseDays.Count - 1);
        int before = t.Carried(WitchItems.Wolfsbane.QualifiedId) + t.Carried(WitchItems.MandrakeRoot.QualifiedId) + t.Carried(WitchItems.Moonpetal.QualifiedId);
        bool harvested = first != null && first.crop.harvest((int)first.Tile.X, (int)first.Tile.Y, first, null, false);
        yield return t.WaitTicks(60);
        int after = t.Carried(WitchItems.Wolfsbane.QualifiedId) + t.Carried(WitchItems.MandrakeRoot.QualifiedId) + t.Carried(WitchItems.Moonpetal.QualifiedId);
        t.Check("harvesting gives the ingredient", harvested && (after > before || t.Location.debris.Count > 0), $"{before} -> {after}");
        Clear(t);
    }

    private static IEnumerable<object?> Brews(IPlayTest t)
    {
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        t.StandAt(t.Tile(4, 3), 2);
        foreach (var b in new[] { "OwlsEye", "LuckyClover", "FeatherStep", "IronSkin", "MagnetTonic", "SleepySyrup" })
        {
            t.Step("drink " + b);
            var effect = BrewEffects.For(b, 1)!;
            float speed = who.buffs.Speed;
            WC.Drink(who, WitchItems.ByName(b)!, 1);
            yield return t.WaitTicks(2);
            if (b == "FeatherStep")
                t.Check("Feather Step is faster", who.buffs.Speed > speed, $"{speed} -> {who.buffs.Speed}");
            if (b == "SleepySyrup")
                t.Check("Sleepy Syrup is slower", who.buffs.Speed < speed, $"{speed} -> {who.buffs.Speed}");
            t.Check($"{b}: its buff is on, with its icon", who.buffs.AppliedBuffs.TryGetValue(effect.BuffId, out var buff) && buff.iconTexture != null && buff.iconSheetIndex == effect.BuffIconIndex);
        }
        t.Check("Iron Skin adds defence", who.buffs.Defense >= BrewEffects.For("IronSkin", 1)!.Defense);
        yield return t.WaitTicks(5);
        t.Check("Owl's Eye lights the way", Game1.currentLightSources.ContainsKey(WC.NightVisionLightId));
        yield return t.Screenshot("every buff brew at once");
        foreach (var b in new[] { "OwlsEye", "LuckyClover", "FeatherStep", "IronSkin", "MagnetTonic", "SleepySyrup" })
            who.buffs.Remove(BrewEffects.For(b, 1)!.BuffId);

        t.Step("the Werewolf Draught and the Wolfsbane Draught");
        // Not the secret bite here (alchemy:witch-bite tests that): as if it was already bitten and cured.
        bool hadBite = who.mailReceived.Contains(Core.Story.HollowIds.Bitten), hadCure = who.mailReceived.Contains(Core.Story.HollowIds.BiteCured);
        who.mailReceived.Add(Core.Story.HollowIds.Bitten);
        who.mailReceived.Add(Core.Story.HollowIds.BiteCured);
        WC.Drink(who, WitchItems.WerewolfDraught, 0);
        yield return t.WaitUntil(() => Werewolf.IsWerewolf(who) && who.CanMove, "a werewolf", 400);
        t.Check("the Werewolf Draught changes you", Werewolf.IsWerewolf(who));
        WC.Drink(who, WitchItems.WolfsbaneDraught, 0);
        yield return t.WaitUntil(() => !Werewolf.IsWerewolf(who), "human again", 200);
        t.Check("the Wolfsbane Draught changes you back", !Werewolf.IsWerewolf(who));
        if (!hadBite)
            who.mailReceived.Remove(Core.Story.HollowIds.Bitten);
        if (!hadCure)
            who.mailReceived.Remove(Core.Story.HollowIds.BiteCured);
        yield return t.WaitUntil(() => who.CanMove, "free", 200);
    }

    private static IEnumerable<object?> PranksTest(IPlayTest t)
    {
        Clear(t);
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        t.StandAt(t.Tile(3, 3), 1);
        var npc = new NPC(new AnimatedSprite("Characters\\Abigail", 0, 16, 32), t.Tile(4, 3) * 64f, 2, "Abigail");
        t.Location.characters.Add(npc);
        int points = who.friendshipData.TryGetValue("Abigail", out var f) ? f.Points : 0;
        var oldHat = who.hat.Value;
        try
        {
            t.Step("toad in a jar");
            t.Hold(WitchItems.ToadJar.QualifiedId);
            int sprites = t.Location.temporarySprites.Count;
            t.Check("the villager is pranked", npc.checkAction(who, t.Location));
            t.Check("the jar is used", who.ActiveObject == null);
            t.Check("toads rain down", t.Location.temporarySprites.Skip(sprites).Any(s => s.textureName == Ids.Texture("toad")));
            t.Check("no dialogue", Game1.activeClickableMenu == null);
            yield return t.WaitTicks(50);
            yield return t.Screenshot("toad shower");

            t.Step("sneezing snuff and squeaky powder");
            t.Hold(WitchItems.SneezingSnuff.QualifiedId);
            npc.checkAction(who, t.Location);
            t.Hold(WitchItems.SqueakyPowder.QualifiedId);
            npc.checkAction(who, t.Location);
            t.Check("both run", Pranks.Active.Contains("Abigail:SneezingSnuff") && Pranks.Active.Contains("Abigail:SqueakyPowder"), string.Join(", ", Pranks.Active));
            yield return t.WaitTicks(90);
            yield return t.Screenshot("sneezing and squeaking");

            t.Step("hat swap");
            who.hat.Value = ItemRegistry.Create<Hat>("(H)0");
            t.Hold(WitchItems.HatSwapCharm.QualifiedId);
            t.Check("the hat swap works with a hat on", npc.checkAction(who, t.Location));
            t.Check("your hat is on the villager", who.hat.Value == null && who.modData.ContainsKey(Pranks.HatKey));
            yield return t.WaitTicks(20);
            yield return t.Screenshot("villager wearing your hat");
            t.Check("friendship unchanged", (who.friendshipData.TryGetValue("Abigail", out f) ? f.Points : 0) == points);
        }
        finally
        {
            t.Location.characters.Remove(npc);
            Pranks.ClearVillagerHats();
            who.modData.Remove(Pranks.HatKey);
            who.hat.Value = oldHat;
            t.HoldNothing();
        }
    }

    private static IEnumerable<object?> StinkFartTest(IPlayTest t)
    {
        Clear(t);
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        Pranks.StopAll();
        t.StandAt(t.Tile(3, 3), 1);
        var npc = new NPC(new AnimatedSprite("Characters\\Abigail", 0, 16, 32), t.Tile(5, 3) * 64f, 2, "Abigail");
        var bystander = new NPC(new AnimatedSprite("Characters\\Sam", 0, 16, 32), t.Tile(6, 4) * 64f, 2, "Sam");
        t.Location.characters.Add(npc);
        t.Location.characters.Add(bystander);
        int points = who.friendshipData.TryGetValue("Abigail", out var f) ? f.Points : 0;
        // New sprites since a snapshot (not by count: older sprites expire and leave the list, so a count would skip new ones).
        HashSet<TemporaryAnimatedSprite> Snapshot() => new(t.Location.temporarySprites);
        bool Shows(string sheet, string standIn, HashSet<TemporaryAnimatedSprite> before) =>
            t.Location.temporarySprites.Any(s => !before.Contains(s) && (s.textureName == Ids.Texture(sheet) || s.textureName == Ids.Texture(standIn)));
        try
        {
            t.Step("ultra smelling on a villager");
            t.Check("Ultra Smelling has a picture", ItemRegistry.GetDataOrErrorItem(WitchItems.UltraSmelling.QualifiedId) is { IsErrorItem: false });
            t.Hold(WitchItems.UltraSmelling.QualifiedId);
            var sprites = Snapshot();
            t.Check("the villager is pranked", npc.checkAction(who, t.Location));
            t.Check("the bottle is used", who.ActiveObject == null);
            t.Check("it runs", Pranks.Active.Contains("Abigail:UltraSmelling"), string.Join(", ", Pranks.Active));
            // A wisp lives about as long as the gap to the next, so there are moments with none: wait for one, don't sample.
            yield return t.WaitTicks(30);
            yield return t.WaitUntil(() => Shows("stink-lines", "sneeze-puff", sprites), "stink wisps", 180);
            t.Check("stink wisps rise off them", Shows("stink-lines", "sneeze-puff", sprites));
            yield return t.Screenshot("abigail stinks");

            t.Step("super fart bomb on a villager, every facing");
            t.Hold(WitchItems.SuperFartBomb.QualifiedId);
            sprites = Snapshot();
            t.Check("the villager is bombed", npc.checkAction(who, t.Location));
            t.Check("it runs", Pranks.Active.Contains("Abigail:SuperFartBomb"), string.Join(", ", Pranks.Active));
            yield return t.WaitTicks(5);
            t.Check("a fart cloud comes out at once", Shows("fart-cloud", "smoke-puff", sprites));
            foreach (int facing in new[] { 2, 1, 0, 3 })
            {
                npc.faceDirection(facing);
                sprites = Snapshot();
                yield return t.WaitUntil(() => Shows("fart-cloud", "smoke-puff", sprites), "the next fart", 600);
                yield return t.WaitTicks(25);
                yield return t.Screenshot("abigail farts facing " + facing);
            }

            t.Step("on you, from a friend");
            Pranks.Start(who, "SuperFartBomb", 2);
            t.Check("you fart too", Pranks.Active.Contains(who.Name + ":SuperFartBomb"), string.Join(", ", Pranks.Active));
            who.faceDirection(0);
            yield return t.WaitTicks(30);
            yield return t.Screenshot("you fart, gold bomb, facing up");

            t.Step("still going (they end when the day does)");
            yield return t.WaitTicks(300);
            t.Check("both still run", Pranks.Active.Contains("Abigail:SuperFartBomb") && Pranks.Active.Contains("Abigail:UltraSmelling"), string.Join(", ", Pranks.Active));
            t.Check("friendship unchanged", (who.friendshipData.TryGetValue("Abigail", out f) ? f.Points : 0) == points);
        }
        finally
        {
            Pranks.StopAll();
            t.Location.characters.Remove(npc);
            t.Location.characters.Remove(bystander);
            t.HoldNothing();
        }
    }

    private static IEnumerable<object?> BiteTest(IPlayTest t)
    {
        Clear(t);
        t.KeepProgress();
        var who = Who;
        Werewolf.Revert(who, quiet: true);
        foreach (string f in new[] { WC.CauldronFlag, Core.Story.HollowIds.Bitten, Core.Story.HollowIds.BiteCured, Core.Story.HollowIds.StoryComplete,
                     Brewing.WerewolfDraught.LearnFlag, Brewing.WolfsbaneDraught.LearnFlag, WC.StarterVialsFlag })
            who.mailReceived.Remove(f);

        t.Step("the morning after the stakeout, the cauldron is at the door");
        who.mailReceived.Add(Core.Story.HollowIds.Stakeout);
        Story.Episode1.DayStarted(who);
        t.Check("the cauldron is yours", WC.HasCauldron(who) && who.Items.ContainsId(WitchDecor.Cauldron.QualifiedId));
        t.Check("the Werewolf Draught is known", WC.Knows(who, Brewing.WerewolfDraught));
        t.Check("the cure isn't, yet", !WC.Knows(who, Brewing.WolfsbaneDraught));
        t.CloseMenu();

        t.Check("with a few empty vials", t.Carried(WitchItems.EmptyVial.QualifiedId) == WC.StarterVials, $"{t.Carried(WitchItems.EmptyVial.QualifiedId)} vials");

        t.Step("in the pot, as a player would: water from the can in the backpack, the fur tuft, Brew");
        var cauldron = PlaceFurniture(t, WitchDecor.Cauldron.QualifiedId, t.Tile(4, 2));
        t.StandAt(t.Tile(4, 3), 0);
        t.Give("(O)" + Core.Story.HollowIds.GreyFurTuft, 1);
        t.Hold("(T)WateringCan");
        if (who.CurrentTool is StardewValley.Tools.WateringCan can)
            can.WaterLeft = can.waterCanMax;
        t.HoldNothing();
        if (!who.Items.Any(i => i is StardewValley.Tools.WateringCan))
            who.addItemToInventory(ItemRegistry.Create("(T)WateringCan"));
        foreach (var c in who.Items.OfType<StardewValley.Tools.WateringCan>())
            c.WaterLeft = c.waterCanMax;
        var pot = new CauldronMenu(cauldron, t.Location);
        Game1.activeClickableMenu = pot;
        yield return t.WaitTicks(5);
        t.Check("a controller can reach Brew from the backpack", pot.Neighbor(pot.Inventory.inventory[0], 0) == pot.BrewButton);
        t.Check("and the Base slot from Brew", pot.Neighbor(pot.BrewButton, 0) is { } up && pot.Neighbor(up, 3) == pot.BaseSlot);
        t.Check("and Brew from the Base slot", pot.Neighbor(pot.BaseSlot, 2) == pot.BrewButton);
        pot.receiveLeftClick(pot.BaseSlot.bounds.Center.X, pot.BaseSlot.bounds.Center.Y);
        t.Check("the Base slot pours water from the can", WC.StateOf(cauldron).Base == BrewBase.Water, pot.Message);
        int fur = who.Items.IndexOf(who.Items.First(i => i?.QualifiedItemId == "(O)" + Core.Story.HollowIds.GreyFurTuft));
        var furSlot = pot.Inventory.inventory[fur].bounds.Center;
        pot.receiveLeftClick(furSlot.X, furSlot.Y);
        t.Check("the fur tuft goes in", WC.StateOf(cauldron).Main == "(O)" + Core.Story.HollowIds.GreyFurTuft, pot.Message);
        pot.receiveLeftClick(pot.BrewButton.bounds.Center.X, pot.BrewButton.bounds.Center.Y);
        t.Check("it brews with no cauldron power", WC.StateOf(cauldron).PhaseAt(WC.Now) == CauldronPhase.Brewing, pot.Message);
        yield return t.Screenshot("brewing the Werewolf Draught");
        t.CloseMenu();
        foreach (var s in t.TimePasses(Brewing.WerewolfDraught.Minutes / 10))
            yield return s;
        pot = new CauldronMenu(cauldron, t.Location);
        Game1.activeClickableMenu = pot;
        yield return t.WaitTicks(5);
        pot.receiveLeftClick(pot.BottleButton.bounds.Center.X, pot.BottleButton.bounds.Center.Y);
        t.Check("it bottles into the starter vials", t.Carried(WitchItems.WerewolfDraught.QualifiedId) == Brewing.WerewolfDraught.Doses, pot.Message);
        t.CloseMenu();

        t.Step("drink it before the story ends");
        WC.Drink(who, WitchItems.WerewolfDraught, 0);
        yield return t.WaitUntil(() => Werewolf.IsWerewolf(who) && who.CanMove, "a werewolf", 400);
        t.Check("it bites", who.mailReceived.Contains(Core.Story.HollowIds.Bitten));
        yield return t.WaitUntil(() => Game1.activeClickableMenu is StardewValley.Menus.DialogueBox, "the farmer's thought", 400);
        t.Check("the farmer knows", Game1.activeClickableMenu is StardewValley.Menus.DialogueBox box && box.getCurrentString().Contains("the moon is pulling"),
            (Game1.activeClickableMenu as StardewValley.Menus.DialogueBox)?.getCurrentString() ?? "no box");
        yield return t.Screenshot("the secret bite");
        for (int i = 0; i < 20 && Game1.activeClickableMenu is StardewValley.Menus.DialogueBox d; i++)
        {
            d.receiveLeftClick(0, 0);
            yield return t.WaitTicks(20);
        }
        var next = GrimoireMenu.NextLines(who);
        t.Check("the notebook keeps the secret", next.Last().Contains("Find a cure"), next.Last());

        t.Step("the Wolfsbane Draught cures it");
        WC.Drink(who, WitchItems.WolfsbaneDraught, 0);
        yield return t.WaitUntil(() => !Werewolf.IsWerewolf(who), "human again", 300);
        t.Check("cured", who.mailReceived.Contains(Core.Story.HollowIds.BiteCured) && !Story.Bitten.Is(who));
        for (int i = 0; i < 20 && (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox || !who.CanMove); i++)
        {
            if (Game1.activeClickableMenu is StardewValley.Menus.DialogueBox d2)
                d2.receiveLeftClick(0, 0);
            yield return t.WaitTicks(20);
        }
    }

    private static IEnumerable<object?> NotebookTest(IPlayTest t)
    {
        Clear(t);
        foreach (string f in new[] { Core.Story.HollowIds.FoundFur, Core.Story.HollowIds.AbigailLetter, Core.Story.HollowIds.AbigailRoom, Core.Story.HollowIds.TalkedLinus })
            Who.mailReceived.Add(f);
        t.StandAt(t.Tile(4, 3), 2);
        t.Hold("(O)" + Core.Story.HollowIds.AbigailsNotebook);
        var lines = GrimoireMenu.NextLines(Who);
        t.Check("what to do next lists the witnesses still to see", lines.Count == 4 && lines.Any(l => l.Contains("Shane")) && lines.Any(l => l.Contains("Marnie")) && !lines.Skip(1).Any(l => l.Contains("Linus,")), string.Join(" | ", lines));
        t.Check("the action button opens the notebook", t.Action(t.Tile(4, 4)) && Game1.activeClickableMenu is GrimoireMenu);
        t.Check("at the mystery", (Game1.activeClickableMenu as GrimoireMenu)?.Chapter == Grimoire.Mystery, $"chapter {(Game1.activeClickableMenu as GrimoireMenu)?.Chapter}");
        yield return t.Screenshot("Abigail's notebook");
        Game1.exitActiveMenu();

        // Controller / Steam Deck: snapped to a page, LB / RB turn chapters, A opens a page, B closes.
        t.Step("with a controller");
        Who.mailReceived.Add(Grimoire.FirstChange);
        bool snappy = Game1.options.snappyMenus;
        Game1.options.snappyMenus = true;
        try
        {
            GrimoireBook.Open(Grimoire.Mystery);
            var menu = (GrimoireMenu)Game1.activeClickableMenu;
            t.Check("the cursor starts on a page", menu.currentlySnappedComponent?.myID is >= 0 and < 8, $"snapped {menu.currentlySnappedComponent?.myID}");
            var at = menu.currentlySnappedComponent!.bounds.Center;
            menu.receiveLeftClick(at.X, at.Y);
            t.Check("A on it opens that page", menu.Selected != null, menu.Selected ?? "none");
            menu.receiveGamePadButton(Microsoft.Xna.Framework.Input.Buttons.RightShoulder);
            int next = menu.Chapter;
            t.Check("RB turns to the next open chapter", next != Grimoire.Mystery && Grimoire.ChapterOpen(next, GrimoireBook.Has(Who)), $"chapter {next}");
            menu.receiveGamePadButton(Microsoft.Xna.Framework.Input.Buttons.LeftShoulder);
            t.Check("LB turns back", menu.Chapter == Grimoire.Mystery, $"chapter {menu.Chapter}");
            menu.receiveGamePadButton(Microsoft.Xna.Framework.Input.Buttons.B);
            t.Check("B closes the book", Game1.activeClickableMenu == null);
        }
        finally
        {
            Game1.options.snappyMenus = snappy;
            if (Game1.activeClickableMenu is GrimoireMenu)
                Game1.exitActiveMenu();
        }
    }

    private static IEnumerable<object?> DeckFitTest(IPlayTest t)
    {
        Clear(t);
        WC.Unlock(Who, giveCauldron: false);
        foreach (string f in new[] { Core.Story.HollowIds.FoundFur, Core.Story.HollowIds.AbigailLetter, Core.Story.HollowIds.AbigailRoom, Grimoire.FirstChange, Grimoire.Used("Swipe"), Grimoire.Brewed(Brewing.OwlsEye), Grimoire.Brewed(Brewing.ToadJar) })
            Who.mailReceived.Add(f);
        Who.eventsSeen.Add(Core.Story.Stories.IntroEventId);
        var window = new Point(Game1.graphics.PreferredBackBufferWidth, Game1.graphics.PreferredBackBufferHeight);
        float scale = Game1.options.desiredUIScale;
        try
        {
            // Opened on the big window first, then the window shrinks: the open book must re-fit itself.
            GrimoireBook.Open(Grimoire.Mystery);
            yield return t.WaitTicks(5);
            Game1.game1.SetWindowSize(1280, 800);
            yield return t.WaitTicks(30);
            foreach (float ui in new[] { 1f, 1.25f })
            {
                Game1.options.desiredUIScale = ui;
                yield return t.WaitTicks(15); // after a screenshot, Mod Master puts the window back first
                Game1.game1.SetWindowSize(1280, 800);
                yield return t.WaitTicks(30);
                if (Game1.activeClickableMenu is not GrimoireMenu menu)
                {
                    t.Check($"the book is open at UI {ui:0.##}", false);
                    yield break;
                }
                menu.gameWindowSizeChanged(Rectangle.Empty, Rectangle.Empty);
                var screen = new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height);
                string at = $"UI {ui:0.##} ({screen.Width}x{screen.Height} UI px, window {Game1.viewport.Width}x{Game1.viewport.Height})";
                t.Check($"UI {ui:0.##}: the screen is a Steam Deck's", Math.Abs(screen.Width * ui - 1280) < 4 && Math.Abs(screen.Height * ui - 800) < 4, at);
                t.Check($"{at}: the book, its tabs and close button are on screen", screen.Contains(menu.Footprint), $"book {menu.Footprint}");
                t.Check($"{at}: the close button is on screen", screen.Contains(menu.upperRightCloseButton.bounds), $"{menu.upperRightCloseButton.bounds}");
                yield return t.WaitTicks(2);
                t.Check($"{at}: what to do next fits on the page", menu.PageBottom <= menu.yPositionOnScreen + menu.height - 16, $"ends {menu.PageBottom}, book ends {menu.yPositionOnScreen + menu.height}");
                yield return t.Screenshot($"Abigail's notebook at UI {ui:0.##}", 1280, 800);
                var has = GrimoireBook.Has(Who);
                foreach (int c in Enumerable.Range(1, Grimoire.Chapters).Where(c => Grimoire.ChapterOpen(c, has)))
                {
                    menu.ShowChapter(c);
                    string worst = "";
                    int worstBottom = 0;
                    foreach (var e in Grimoire.InChapter(c).Where(e => e.IsOpen(has)))
                    {
                        menu.Choose(e.Id);
                        yield return t.WaitTicks(2);
                        if (menu.PageBottom > worstBottom)
                            (worst, worstBottom) = (e.Id, menu.PageBottom);
                    }
                    t.Check($"{at}: chapter {c}: every page fits", worstBottom <= menu.yPositionOnScreen + menu.height - 16, $"longest {worst} ends {worstBottom}, book ends {menu.yPositionOnScreen + menu.height}");
                    if (worst != "")
                    {
                        menu.Choose(worst);
                        yield return t.WaitTicks(2);
                        yield return t.Screenshot($"grimoire chapter {c} at UI {ui:0.##}, longest page", 1280, 800);
                    }
                }
                menu.ShowChapter(Grimoire.Mystery);
            }
        }
        finally
        {
            Game1.options.desiredUIScale = scale;
            Game1.game1.SetWindowSize(window.X, window.Y);
            if (Game1.activeClickableMenu is GrimoireMenu)
                Game1.exitActiveMenu();
        }
    }

    private static IEnumerable<object?> GrimoireTest(IPlayTest t)
    {
        Clear(t);
        var who = Who;
        WC.Unlock(who, giveCauldron: false);
        who.mailReceived.Add(Grimoire.FirstChange);
        who.mailReceived.Add(Grimoire.Used("Swipe"));
        who.mailReceived.Add(Grimoire.Brewed(Brewing.OwlsEye));
        who.mailReceived.Add(Grimoire.Brewed(Brewing.ToadJar));
        who.eventsSeen.Add(Core.Story.Stories.IntroEventId);
        t.StandAt(t.Tile(4, 3), 2);

        t.Step("use the Grimoire item");
        t.Hold(WitchItems.Grimoire.QualifiedId);
        t.Check("the action button opens the book", t.Action(t.Tile(4, 4)) && Game1.activeClickableMenu is GrimoireMenu);
        if (Game1.activeClickableMenu is not GrimoireMenu menu)
            yield break;
        var has = GrimoireBook.Has(who);
        foreach (int c in Enumerable.Range(1, Grimoire.Chapters))
        {
            bool open = Grimoire.ChapterOpen(c, has);
            if (c == Grimoire.OtherForms)
                t.Check("Other Forms opens with the first change (the Wolfman page)", open == has(Grimoire.FirstChange));
            if (!open)
                continue;
            menu.ShowChapter(c);
            var first = Grimoire.InChapter(c).First(e => e.IsOpen(has));
            menu.Choose(first.Id);
            yield return t.WaitTicks(5);
            yield return t.Screenshot("grimoire chapter " + c);
        }
        t.Check("the mystery has the bus stop page", Grimoire.Entries.First(e => e.Id == "mystery.busstop").IsOpen(has));
        t.Check("Brews shows Owl's Eye", Grimoire.Entries.First(e => e.Recipe == Brewing.OwlsEye).IsOpen(has));
        t.Check("Brews hides recipes not brewed yet", !Grimoire.Entries.First(e => e.Recipe == Brewing.IronSkin).IsOpen(has));
        t.Check("room tier 1 is open", has(Grimoire.TierFlag(1)));
        t.CloseMenu();
        t.HoldNothing();
    }
}
