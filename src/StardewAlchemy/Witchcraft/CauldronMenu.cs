using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;
using StardewValley.Objects;
using StardewValley.Tools;

namespace StardewAlchemy.Witchcraft;

/// <summary>
/// The Witch's Cauldron menu: four slots (base, main ingredient, two add-ins), the room's power gauge, the backpack
/// below (click an ingredient to drop it in, click a slot to take it back), and Brew / Bottle / Tip out buttons.
/// Unlike a recipe list, you find recipes by trying ingredients.
/// </summary>
internal sealed class CauldronMenu : IClickableMenu
{
    private const int W = 880, H = 640;
    private readonly Furniture cauldron;
    private readonly GameLocation location;
    private readonly InventoryMenu inventory;
    private readonly ClickableComponent baseSlot, mainSlot, brewButton, bottleButton, tipButton;
    private readonly ClickableComponent[] addInSlots = new ClickableComponent[Brewing.MaxAddIns];
    private string message = "";

    public static IModHelper Helper = null!;
    private static string T(string key, object? tokens = null) => Helper.Translation.Get(key, tokens);

    public CauldronMenu(Furniture cauldron, GameLocation location)
        : base((Game1.uiViewport.Width - W) / 2, (Game1.uiViewport.Height - H) / 2, W, H, true)
    {
        this.cauldron = cauldron;
        this.location = location;
        int x = xPositionOnScreen, y = yPositionOnScreen;
        // Controller ids well clear of the backpack's (0-35) and the game's (101-107, 12340+), so the stick moves
        // between the slots, the buttons and the backpack: slots above the buttons, the buttons above the backpack.
        baseSlot = new ClickableComponent(new Rectangle(x + 64, y + 120, 72, 72), "base") { myID = BaseId, rightNeighborID = BaseId + 1, downNeighborID = BrewId };
        mainSlot = new ClickableComponent(new Rectangle(x + 176, y + 120, 72, 72), "main") { myID = BaseId + 1, leftNeighborID = BaseId, rightNeighborID = BaseId + 2, downNeighborID = BrewId + 1 };
        for (int i = 0; i < addInSlots.Length; i++)
            addInSlots[i] = new ClickableComponent(new Rectangle(x + 336 + i * 96, y + 120, 72, 72), "addin" + i)
            {
                myID = BaseId + 2 + i, leftNeighborID = BaseId + 1 + i, rightNeighborID = i == addInSlots.Length - 1 ? -1 : BaseId + 3 + i, downNeighborID = BrewId + 1 + i,
            };
        brewButton = new ClickableComponent(new Rectangle(x + 64, y + 230, 180, 56), "brew") { myID = BrewId, rightNeighborID = BrewId + 1, upNeighborID = BaseId + 1, downNeighborID = 1 };
        bottleButton = new ClickableComponent(new Rectangle(x + 264, y + 230, 180, 56), "bottle") { myID = BrewId + 1, leftNeighborID = BrewId, rightNeighborID = BrewId + 2, upNeighborID = BaseId + 2, downNeighborID = 4 };
        tipButton = new ClickableComponent(new Rectangle(x + 464, y + 230, 180, 56), "tip") { myID = BrewId + 2, leftNeighborID = BrewId + 1, upNeighborID = BaseId + 3, downNeighborID = 7 };
        inventory = new InventoryMenu(x + (W - 12 * 64) / 2, y + H - 3 * 64 - 48, true, highlightMethod: item => item != null
            && (Brewing.IsIngredient(item.QualifiedItemId) || Brewing.BaseOf(item.QualifiedItemId) != BrewBase.None || item is WateringCan));
        // The backpack's top row goes up to the button above it.
        foreach (var slot in inventory.inventory.Take(12))
        {
            int col = slot.myID % 12;
            slot.upNeighborID = col < 4 ? BrewId : col < 7 ? BrewId + 1 : BrewId + 2;
        }
        allClickableComponents = new List<ClickableComponent> { baseSlot, mainSlot, brewButton, bottleButton, tipButton };
        allClickableComponents.AddRange(addInSlots);
        allClickableComponents.AddRange(inventory.inventory);
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    internal const int BaseId = 9001, BrewId = 9010;

    /// <summary>For the play tests: the component the stick moves to from <paramref name="from"/> (0 up, 1 right, 2 down, 3 left).</summary>
    internal ClickableComponent? Neighbor(ClickableComponent from, int direction) => getComponentWithID(direction switch
    {
        0 => from.upNeighborID, 1 => from.rightNeighborID, 2 => from.downNeighborID, _ => from.leftNeighborID,
    });

    internal ClickableComponent BaseSlot => baseSlot;
    internal ClickableComponent BrewButton => brewButton;
    internal ClickableComponent BottleButton => bottleButton;
    internal InventoryMenu Inventory => inventory;
    internal string Message => message;

    public override void snapToDefaultClickableComponent()
    {
        // An empty pot starts on the Base slot (fill it with water), else on the backpack.
        currentlySnappedComponent = State.Base == BrewBase.None && State.Brewing == null ? baseSlot : inventory.inventory.FirstOrDefault() ?? mainSlot;
        snapCursorToCurrentSnappedComponent();
    }

    private CauldronState State => Witchcraft.StateOf(cauldron);
    private Farmer Who => Game1.player;

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound);
        var state = State;
        var phase = state.PhaseAt(Witchcraft.Now);
        if (brewButton.containsPoint(x, y))
        {
            string why = Witchcraft.StartBrew(cauldron, location, Who);
            message = why == "" ? T("cauldron.started", new { name = Name(state.Main) }) : T("cauldron.why." + why);
            Game1.playSound(why == "" ? "bubbles" : "cancel");
            return;
        }
        if (bottleButton.containsPoint(x, y))
        {
            int n = Witchcraft.Bottle(cauldron, location, Who);
            message = phase != CauldronPhase.Ready ? T("cauldron.not-ready") : n == 0 ? T("cauldron.need-vials") : T("cauldron.bottled", new { count = n });
            if (n == 0)
                Game1.playSound("cancel");
            return;
        }
        if (tipButton.containsPoint(x, y) && phase != CauldronPhase.Empty)
        {
            Witchcraft.EmptyPot(cauldron, location);
            message = T("cauldron.tipped");
            return;
        }
        if (phase is CauldronPhase.Brewing or CauldronPhase.Ready)
            return;

        // The Base slot: water from the watering can in the backpack (no need to hold it).
        if (baseSlot.containsPoint(x, y) && state.Base == BrewBase.None)
        {
            message = FillWithWater() ?? message;
            return;
        }

        // Take an ingredient back out (the base is water or milk and is lost).
        if (mainSlot.containsPoint(x, y) && state.Main != null && state.AddIns.Count == 0)
        {
            Who.addItemByMenuIfNecessary(ItemRegistry.Create(state.Main));
            Witchcraft.SetState(cauldron, state with { Main = null });
            return;
        }
        for (int i = 0; i < addInSlots.Length; i++)
            if (addInSlots[i].containsPoint(x, y) && i == state.AddIns.Count - 1)
            {
                Who.addItemByMenuIfNecessary(ItemRegistry.Create(state.AddIns[i]));
                Witchcraft.SetState(cauldron, state with { AddIns = state.AddIns.Take(i).ToArray() });
                return;
            }

        var clicked = inventory.getItemAt(x, y);
        if (clicked != null)
            message = Put(clicked) ?? message;
    }

    /// <summary>Drops one of an item into the pot where it fits. Returns a message, or null if it went in quietly.</summary>
    private string? Put(Item item)
    {
        var state = State;
        string id = item.QualifiedItemId;
        if (item is WateringCan)
            return state.Base == BrewBase.None ? FillWithWater() : T("cauldron.has-base");
        if (state.Base == BrewBase.None && Brewing.BaseOf(id) == BrewBase.Milk)
        {
            Witchcraft.SetState(cauldron, state.WithBase(BrewBase.Milk));
            Who.Items.ReduceId(id, 1);
            Game1.playSound("slosh");
            return null;
        }
        if (state.Main == null && Brewing.ForMain(id) != null)
        {
            Witchcraft.SetState(cauldron, state.WithMain(id));
            Who.Items.ReduceId(id, 1);
            Game1.playSound("dropItemInWater");
            return null;
        }
        if (state.Main != null && Brewing.AddInFor(id) != null)
        {
            if (state.AddIns.Count >= Brewing.MaxAddIns)
                return T("cauldron.full");
            Witchcraft.SetState(cauldron, state.WithAddIn(id));
            Who.Items.ReduceId(id, 1);
            Game1.playSound("dropItemInWater");
            return null;
        }
        Game1.playSound("cancel");
        return state.Main == null ? T("cauldron.not-main") : T("cauldron.not-addin");
    }

    /// <summary>Pours water from the first watering can in the backpack that has some. Returns a message, or null if it went in.</summary>
    private string? FillWithWater()
    {
        var can = Who.Items.OfType<WateringCan>().OrderByDescending(c => c.WaterLeft).FirstOrDefault();
        if (can == null || can.WaterLeft <= 0)
        {
            Game1.playSound("cancel");
            return T(can == null ? "cauldron.no-can" : "cauldron.can-empty");
        }
        can.WaterLeft = Math.Max(0, can.WaterLeft - 4);
        Witchcraft.SetState(cauldron, State.WithBase(BrewBase.Water));
        Game1.playSound("slosh");
        return T("cauldron.water-in");
    }

    private static string Name(string? qualifiedId) => qualifiedId == null ? "" : ItemRegistry.GetDataOrErrorItem(qualifiedId).DisplayName;

    public override void draw(SpriteBatch b)
    {
        if (!Game1.options.showClearBackgrounds)
            b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.5f);
        NineSlice(b, Game1.content.Load<Texture2D>(Ids.Texture("cauldron-menu")), new Rectangle(xPositionOnScreen, yPositionOnScreen, W, H));

        var state = State;
        int now = Witchcraft.Now;
        var phase = state.PhaseAt(now);
        int power = Witchcraft.PowerOf(location, cauldron);
        var recipe = state.Recipe ?? Brewing.ForMain(state.Main);
        int needed = recipe == null ? 0 : Brewing.PowerNeeded(recipe, state.AddIns);

        SpriteText.drawStringHorizontallyCenteredAt(b, T("item.WitchsCauldron.name"), xPositionOnScreen + W / 2, yPositionOnScreen + 36);

        var slots = Game1.content.Load<Texture2D>(Ids.Texture("cauldron-slots"));
        void Slot(ClickableComponent c, int frame, string? item, string label)
        {
            b.Draw(slots, new Vector2(c.bounds.X, c.bounds.Y), new Rectangle((item == null && frame != 0 ? 3 : frame) * 18, 0, 18, 18), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.87f);
            if (item != null)
                ItemRegistry.Create(item).drawInMenu(b, new Vector2(c.bounds.X + 4, c.bounds.Y + 4), 1f);
            Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(c.bounds.X, c.bounds.Y - 30), Game1.textColor);
        }
        Slot(baseSlot, 0, null, T("cauldron.slot.base"));
        if (state.Base != BrewBase.None)
            Utility.drawTextWithShadow(b, T("cauldron.base." + state.Base.ToString().ToLowerInvariant()), Game1.smallFont, new Vector2(baseSlot.bounds.X + 4, baseSlot.bounds.Y + 24), Game1.textColor);
        Slot(mainSlot, 1, state.Main, T("cauldron.slot.main"));
        for (int i = 0; i < addInSlots.Length; i++)
            Slot(addInSlots[i], 2, i < state.AddIns.Count ? state.AddIns[i] : null, i == 0 ? T("cauldron.slot.addin") : "");

        // Power gauge: fill from the bottom, then the frame.
        var gauge = Game1.content.Load<Texture2D>(Ids.Texture("power-gauge"));
        var gpos = new Vector2(xPositionOnScreen + W - 140, yPositionOnScreen + 70);
        float scale = 3f;
        int fillH = (int)(56 * Math.Clamp(power / (float)Math.Max(1, Math.Max(needed, 24)), 0f, 1f));
        var fillColor = power >= needed ? new Color(120, 230, 160) : new Color(230, 140, 90);
        b.Draw(gauge, gpos + new Vector2(5, 4 + 56 - fillH) * scale, new Rectangle(16 + 5, 4 + 56 - fillH, 7, fillH), fillColor, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.87f);
        b.Draw(gauge, gpos, new Rectangle(0, 0, 16, 64), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0.88f);
        Utility.drawTextWithShadow(b, T("cauldron.power", new { power }), Game1.smallFont, new Vector2(gpos.X - 70, gpos.Y + 64 * scale + 6), Game1.textColor);
        if (needed > 0)
            Utility.drawTextWithShadow(b, T("cauldron.needs", new { needed }), Game1.smallFont, new Vector2(gpos.X - 70, gpos.Y + 64 * scale + 36), power >= needed ? Game1.textColor : Color.DarkRed);

        // Buttons.
        Button(b, brewButton, T("cauldron.brew"), phase == CauldronPhase.Filling);
        Button(b, bottleButton, T("cauldron.bottle"), phase == CauldronPhase.Ready);
        Button(b, tipButton, T("cauldron.tip"), phase != CauldronPhase.Empty);

        // Status line.
        string status = phase switch
        {
            CauldronPhase.Empty => T("cauldron.status.empty"),
            CauldronPhase.Filling => recipe != null && Witchcraft.Knows(Who, recipe) ? T("cauldron.status.recipe", new { name = Name(recipe.Output.QualifiedId) }) : T("cauldron.status.filling"),
            CauldronPhase.Brewing => T("cauldron.status.brewing", new { name = Name(recipe!.Output.QualifiedId), time = Clock(state.MinutesLeft(now)) }),
            _ => T("cauldron.status.ready", new { name = Name(recipe!.Output.QualifiedId), count = state.Doses }),
        };
        Utility.drawTextWithShadow(b, status, Game1.dialogueFont, new Vector2(xPositionOnScreen + 64, yPositionOnScreen + 310), Game1.textColor);
        if (message != "")
            Utility.drawTextWithShadow(b, Game1.parseText(message, Game1.smallFont, W - 128), Game1.smallFont, new Vector2(xPositionOnScreen + 64, yPositionOnScreen + 360), Game1.textColor);

        inventory.draw(b);
        base.draw(b);
        var hovered = inventory.hover(Game1.getMouseX(), Game1.getMouseY(), null);
        if (hovered != null)
            drawToolTip(b, hovered.getDescription(), hovered.DisplayName, hovered);
        drawMouse(b);
    }

    private static string Clock(int minutes) => minutes >= 60 ? $"{minutes / 60}h {minutes % 60:00}m" : $"{minutes}m";

    private static void Button(SpriteBatch b, ClickableComponent c, string label, bool on)
    {
        IClickableMenu.drawTextureBox(b, Game1.mouseCursors, new Rectangle(432, 439, 9, 9), c.bounds.X, c.bounds.Y, c.bounds.Width, c.bounds.Height, on ? Color.White : Color.Gray * 0.7f, 4f, false);
        var size = Game1.smallFont.MeasureString(label);
        Utility.drawTextWithShadow(b, label, Game1.smallFont, new Vector2(c.bounds.Center.X - size.X / 2, c.bounds.Center.Y - size.Y / 2), on ? Game1.textColor : Game1.textColor * 0.5f);
    }

    /// <summary>The art team's 48 x 48 frame: 12 px corners fixed, edges stretched along their length, centre stretched.</summary>
    public static void NineSlice(SpriteBatch b, Texture2D t, Rectangle r, int slice = 12, float scale = 4f)
    {
        int s = (int)(slice * scale);
        int[] sx = { 0, slice, t.Width - slice, t.Width }, sy = { 0, slice, t.Height - slice, t.Height };
        int[] dx = { r.X, r.X + s, r.Right - s, r.Right }, dy = { r.Y, r.Y + s, r.Bottom - s, r.Bottom };
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 3; j++)
                b.Draw(t, new Rectangle(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]), new Rectangle(sx[i], sy[j], sx[i + 1] - sx[i], sy[j + 1] - sy[j]), Color.White, 0f, Vector2.Zero, SpriteEffects.None, 0.86f);
    }
}
