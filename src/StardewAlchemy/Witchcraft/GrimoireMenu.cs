using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewAlchemy.Core.Forms;
using StardewAlchemy.Core.Witchcraft;
using StardewModdingAPI;
using StardewValley;
using StardewValley.BellsAndWhistles;
using StardewValley.Menus;

namespace StardewAlchemy.Witchcraft;

/// <summary>
/// The Grimoire: a two-page book. Chapter tabs along the top (the art team's tab and icon per chapter, locked until a
/// page in it opens), the chapter header and its pages on the left, the chosen page on the right with its goals, a live
/// recipe or decoration, and how many goals of the chapter are done.
/// </summary>
internal sealed class GrimoireMenu : IClickableMenu
{
    /// <summary>Page rows on the left page at most; fewer on a short screen (Steam Deck, a big UI zoom).</summary>
    private const int MaxRows = 8;
    /// <summary>How far the chapter tabs stand above the book, and the gap kept to the screen's edges.</summary>
    private const int TabRise = 80, Edge = 16;
    public static IModHelper Helper = null!;
    private static string T(string key, object? tokens = null) => Helper.Translation.Get(key, tokens);

    private readonly List<ClickableComponent> tabs = new(), rows = new();
    private readonly Func<string, bool> has;
    private int scroll;
    private int Rows = MaxRows;

    public int Chapter { get; private set; }
    public string? Selected { get; private set; }

    public GrimoireMenu(int chapter = 0)
        : base(0, 0, 1200, 760, true)
    {
        has = GrimoireBook.Has(Game1.player);
        Chapter = chapter > 0 ? chapter : Enumerable.Range(1, Grimoire.Chapters).FirstOrDefault(c => Grimoire.ChapterOpen(c, has), 1);
        Layout();
        Game1.playSound("shwip");
    }

    private int LeftX => xPositionOnScreen + 64;
    private int RightX => xPositionOnScreen + width / 2 + 40;
    private int PageW => width / 2 - 104;
    private List<GrimoireEntry> Entries => Grimoire.InChapter(Chapter).ToList();

    /// <summary>
    /// Fits the book to the screen in UI pixels (the window size and the UI zoom): the tabs above the book and the
    /// close button stay on screen, and the left page shows as many page rows as fit (the rest scroll).
    /// </summary>
    private void Layout()
    {
        var (x, y, w, h) = Fit(Game1.uiViewport.Width, Game1.uiViewport.Height);
        xPositionOnScreen = x;
        yPositionOnScreen = y;
        width = w;
        height = h;
        Rows = Math.Clamp((height - 248) / 60, 3, MaxRows);
        scroll = Math.Clamp(scroll, 0, Math.Max(0, Entries.Count - Rows));
        int tabStep = Math.Min(104, (width - 64 - 72) / Grimoire.Chapters);
        tabs.Clear();
        for (int c = 1; c <= Grimoire.Chapters; c++)
            tabs.Add(new ClickableComponent(new Rectangle(xPositionOnScreen + 64 + (c - 1) * tabStep, yPositionOnScreen - TabRise, 96, 96), c.ToString()) { myID = 100 + c });
        rows.Clear();
        for (int i = 0; i < Rows; i++)
            rows.Add(new ClickableComponent(new Rectangle(LeftX, yPositionOnScreen + 200 + i * 60, PageW, 56), i.ToString()) { myID = i });
        upperRightCloseButton = new ClickableTextureComponent(new Rectangle(xPositionOnScreen + width - 36, yPositionOnScreen - 8, 48, 48), Game1.mouseCursors, new Rectangle(337, 494, 12, 12), 4f) { myID = CloseId };
        allClickableComponents = tabs.Concat(rows).Append(upperRightCloseButton).ToList();
        // Controller and Steam Deck: the d-pad or stick moves between the tabs, the pages and the close button; the
        // first and last page rows scroll the list when there are more pages than rows.
        for (int c = 0; c < tabs.Count; c++)
        {
            tabs[c].leftNeighborID = c > 0 ? tabs[c - 1].myID : -1;
            tabs[c].rightNeighborID = c < tabs.Count - 1 ? tabs[c + 1].myID : CloseId;
            tabs[c].downNeighborID = 0;
        }
        for (int i = 0; i < rows.Count; i++)
        {
            rows[i].upNeighborID = i == 0 ? ClickableComponent.CUSTOM_SNAP_BEHAVIOR : i - 1;
            rows[i].downNeighborID = i == rows.Count - 1 ? ClickableComponent.CUSTOM_SNAP_BEHAVIOR : i + 1;
            rows[i].rightNeighborID = CloseId;
        }
        upperRightCloseButton.leftNeighborID = tabs[^1].myID;
        upperRightCloseButton.downNeighborID = 0;
        if (Game1.options.SnappyMenus)
            snapToDefaultClickableComponent();
    }

    private const int CloseId = 200;

    /// <summary>The book's place and size on a screen this big (UI pixels), tabs above it included.</summary>
    public static (int X, int Y, int Width, int Height) Fit(int screenW, int screenH)
    {
        int w = Math.Min(1200, screenW - 2 * Edge);
        int h = Math.Min(760, screenH - TabRise - 2 * Edge);
        return ((screenW - w) / 2, TabRise + Edge + (screenH - TabRise - 2 * Edge - h) / 2, w, h);
    }

    /// <summary>The whole book on screen: frame, tabs and close button (for the play test).</summary>
    public Rectangle Footprint => new(xPositionOnScreen, yPositionOnScreen - TabRise, width + 12, height + TabRise);

    public override void snapToDefaultClickableComponent()
    {
        var entries = Entries;
        int first = Enumerable.Range(0, Math.Min(Rows, entries.Count - scroll)).FirstOrDefault(i => entries[scroll + i].IsOpen(has), -1);
        currentlySnappedComponent = getComponentWithID(first >= 0 ? first : 100 + Chapter);
        snapCursorToCurrentSnappedComponent();
    }

    /// <summary>Past the first or last page row: scroll the list, or from the top row go up to the chapter's tab.</summary>
    protected override void customSnapBehavior(int direction, int oldRegion, int oldID)
    {
        int max = Math.Max(0, Entries.Count - Rows);
        if (direction == 0 && oldID == 0)
        {
            if (scroll > 0)
                scroll--;
            else
                currentlySnappedComponent = getComponentWithID(100 + Chapter);
        }
        else if (direction == 2 && oldID == rows.Count - 1 && scroll < max)
            scroll++;
        snapCursorToCurrentSnappedComponent();
    }

    /// <summary>The shoulder buttons (LB, RB) and triggers turn to the previous or next open chapter; B closes the book.</summary>
    public override void receiveGamePadButton(Buttons b)
    {
        base.receiveGamePadButton(b);
        int step = b switch
        {
            Buttons.LeftShoulder or Buttons.LeftTrigger => -1,
            Buttons.RightShoulder or Buttons.RightTrigger => 1,
            _ => 0,
        };
        if (step != 0)
        {
            for (int c = Chapter + step; c >= 1 && c <= Grimoire.Chapters; c += step)
                if (Grimoire.ChapterOpen(c, has))
                {
                    ShowChapter(c);
                    if (Game1.options.SnappyMenus)
                        snapToDefaultClickableComponent();
                    return;
                }
            Game1.playSound("cancel");
        }
        else if (b == Buttons.B && Game1.activeClickableMenu == this)
            exitThisMenu();
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds) => Layout();

    public void ShowChapter(int chapter)
    {
        Chapter = chapter;
        scroll = 0;
        Selected = null;
        Game1.playSound("shwip");
    }

    public void Choose(string id)
    {
        Selected = id;
        Game1.playSound("smallSelect");
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        base.receiveLeftClick(x, y, playSound);
        foreach (var tab in tabs)
            if (tab.containsPoint(x, y))
            {
                int c = int.Parse(tab.name);
                if (Grimoire.ChapterOpen(c, has))
                    ShowChapter(c);
                else
                    Game1.playSound("cancel");
                return;
            }
        var entries = Entries;
        for (int i = 0; i < rows.Count; i++)
            if (rows[i].containsPoint(x, y) && scroll + i < entries.Count && entries[scroll + i].IsOpen(has))
            {
                Choose(entries[scroll + i].Id);
                return;
            }
    }

    /// <summary>The story's next step (Core StoryNext), on the right page of the Mystery until a page is picked.</summary>
    public static IReadOnlyList<string> NextLines(Farmer who) =>
        Core.Story.StoryNext.For(GrimoireBook.Has(who), Math.Clamp(ModEntry.Config?.StoryEpisodes ?? 6, 1, 6)).Select(k => T("story.next." + k)).ToList();

    private void DrawNext(SpriteBatch b)
    {
        int y = yPositionOnScreen + 64;
        Utility.drawTextWithShadow(b, T("story.next.title"), Game1.dialogueFont, new Vector2(RightX, y), Game1.textColor);
        y += 64;
        // A short screen (Steam Deck at a big UI zoom): shrink the writing until it fits on the page.
        var lines = NextLines(Game1.player);
        int bottom = yPositionOnScreen + height - 40;
        float scale = 1f;
        List<string> parsed;
        int Height(List<string> ps, float sc) => ps.Sum(p => (int)(Game1.smallFont.MeasureString(p).Y * sc) + (int)(14 * sc));
        do
        {
            float sc = scale;
            parsed = lines.Select(l => Game1.parseText(l, Game1.smallFont, (int)(PageW / sc))).ToList();
            if (y + Height(parsed, sc) <= bottom || scale <= 0.7f)
                break;
            scale -= 0.05f;
        } while (true);
        foreach (string text in parsed)
        {
            Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(RightX, y), Game1.textColor, scale);
            y += (int)(Game1.smallFont.MeasureString(text).Y * scale) + (int)(14 * scale);
        }
        PageBottom = y;
    }

    /// <summary>Where the right page's writing ended at the last draw (for the play test: it must stay inside the book).</summary>
    public int PageBottom { get; private set; }

    public override void receiveScrollWheelAction(int direction) =>
        scroll = Math.Clamp(scroll + (direction > 0 ? -1 : 1), 0, Math.Max(0, Entries.Count - Rows));

    public override void draw(SpriteBatch b)
    {
        b.Draw(Game1.fadeToBlackRect, Game1.graphics.GraphicsDevice.Viewport.Bounds, Color.Black * 0.6f);

        // Tabs above the book.
        var tabTex = Game1.content.Load<Texture2D>(Ids.Texture("grimoire-tab"));
        var icons = Game1.content.Load<Texture2D>(Ids.Texture("grimoire-chapters"));
        foreach (var tab in tabs)
        {
            int c = int.Parse(tab.name);
            bool open = Grimoire.ChapterOpen(c, has);
            int frame = !open ? 2 : c == Chapter ? 1 : 0;
            b.Draw(tabTex, new Vector2(tab.bounds.X, tab.bounds.Y), new Rectangle(frame * 24, 0, 24, 24), Color.White, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.86f);
            b.Draw(icons, new Vector2(tab.bounds.X + 16, tab.bounds.Y + 16), new Rectangle((c - 1) * 16, 0, 16, 16), open ? Color.White : Color.Black * 0.5f, 0f, Vector2.Zero, 4f, SpriteEffects.None, 0.87f);
        }

        CauldronMenu.NineSlice(b, Game1.content.Load<Texture2D>(Ids.Texture("grimoire-frame")), new Rectangle(xPositionOnScreen, yPositionOnScreen, width, height));

        // Left page: header, chapter name, goals, the pages.
        var headers = Game1.content.Load<Texture2D>(Ids.Texture("grimoire-headers"));
        b.Draw(headers, new Vector2(LeftX + (PageW - 384) / 2, yPositionOnScreen + 48), new Rectangle((Chapter - 1) * 128, 0, 128, 32), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0.87f);
        string chapterName = T($"grimoire.chapter.{Chapter}");
        var (done, total) = Grimoire.Goals(Chapter, has);
        // On a narrow page (Steam Deck) the chapter name shrinks so it doesn't run under the goals count.
        string goals = total > 0 ? T("grimoire.goals", new { done, total }) : "";
        int goalsW = total > 0 ? (int)Game1.smallFont.MeasureString(goals).X : 0;
        float nameW = Game1.dialogueFont.MeasureString(chapterName).X;
        float nameScale = Math.Clamp((PageW - goalsW - 16) / nameW, 0.6f, 1f);
        Utility.drawTextWithShadow(b, chapterName, Game1.dialogueFont, new Vector2(LeftX, yPositionOnScreen + 150 + (1 - nameScale) * 24), Game1.textColor, nameScale);
        if (total > 0)
            Utility.drawTextWithShadow(b, goals, Game1.smallFont, new Vector2(LeftX + PageW - goalsW, yPositionOnScreen + 162), Game1.textColor);

        var entries = Entries;
        var locked = Game1.content.Load<Texture2D>(Ids.Texture("grimoire-locked"));
        for (int i = 0; i < rows.Count && scroll + i < entries.Count; i++)
        {
            var e = entries[scroll + i];
            var r = rows[i].bounds;
            bool open = e.IsOpen(has);
            if (e.Id == Selected)
                b.Draw(Game1.staminaRect, r, new Color(255, 230, 160) * 0.35f);
            if (!open)
                b.Draw(locked, new Vector2(r.X, r.Y + 4), new Rectangle(0, 0, 16, 16), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0.88f);
            else if (e.Icon != null)
                ItemRegistry.Create(e.Icon).drawInMenu(b, new Vector2(r.X - 8, r.Y - 8), 0.75f, 1f, 0.88f, StackDrawType.Hide);
            else
                b.Draw(icons, new Vector2(r.X, r.Y + 4), new Rectangle((Chapter - 1) * 16, 0, 16, 16), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0.88f);
            Utility.drawTextWithShadow(b, open ? T($"grimoire.{e.Id}.title") : T("grimoire.locked"), Game1.smallFont, new Vector2(r.X + 64, r.Y + 12), open ? Game1.textColor : Game1.textColor * 0.45f);
            if (open && e.Goals.Length > 0 && e.Goals.All(g => has(g.Flag)))
                DrawBox(b, new Vector2(r.Right - 40, r.Y + 14), true);
        }

        // Right page: the chosen page.
        var chosen = entries.FirstOrDefault(e => e.Id == Selected && e.IsOpen(has));
        if (chosen == null && Chapter == Grimoire.Mystery)
            DrawNext(b);
        else if (chosen == null)
            Utility.drawTextWithShadow(b, Game1.parseText(T("grimoire.pick"), Game1.smallFont, PageW), Game1.smallFont, new Vector2(RightX, yPositionOnScreen + 80), Game1.textColor * 0.7f);
        else
            DrawPage(b, chosen);

        base.draw(b);
        drawMouse(b);
    }

    private void DrawPage(SpriteBatch b, GrimoireEntry e)
    {
        float y = yPositionOnScreen + 64;
        SpriteText.drawString(b, T($"grimoire.{e.Id}.title"), RightX, (int)y);
        y += 72;
        string body = T($"grimoire.{e.Id}.text", new { nights = GrimoireBook.NightsToMoon(Game1.player) });
        string parsed = Game1.parseText(body, Game1.smallFont, PageW);
        Utility.drawTextWithShadow(b, parsed, Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
        y += Game1.smallFont.MeasureString(parsed).Y + 24;

        if (e.Recipe is { } r)
        {
            string main = string.Join(" / ", r.Mains.Where(m => !ItemRegistry.GetDataOrErrorItem(m).IsErrorItem).Select(m => ItemRegistry.GetDataOrErrorItem(m).DisplayName));
            string baseName = T(r.Base == BrewBase.Milk ? "cauldron.base.milk" : r.Base == BrewBase.Water ? "cauldron.base.water" : "grimoire.base.any");
            foreach (string line in new[]
            {
                T("grimoire.recipe.base", new { name = baseName }), T("grimoire.recipe.main", new { name = main }),
                T("grimoire.recipe.power", new { power = r.Power }), T("grimoire.recipe.time", new { hours = r.Minutes / 60f, doses = r.Doses }),
            })
            {
                Utility.drawTextWithShadow(b, line, Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
                y += 36;
            }
            y += 12;
        }
        if (e.Decoration is { } d)
        {
            string mats = string.Join(", ", d.Recipe.Select(m => $"{ItemRegistry.GetDataOrErrorItem(m.Item).DisplayName} x{m.Count}"));
            Utility.drawTextWithShadow(b, Game1.parseText(T("grimoire.decor", new { tier = d.Tier, mats }), Game1.smallFont, PageW), Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
            y += 84;
        }
        if (e.WolfLevelPage)
            y = DrawWolfLevel(b, y);
        foreach (var g in e.Goals)
        {
            DrawBox(b, new Vector2(RightX, y + 6), has(g.Flag));
            Utility.drawTextWithShadow(b, T($"grimoire.goal.{(e.Id.StartsWith("recipe.") ? "brew" : e.Id + "." + g.Key)}"), Game1.smallFont, new Vector2(RightX + 52, y), Game1.textColor);
            y += 40;
        }
        PageBottom = (int)y;
    }

    /// <summary>The wolf level page's live part: level and XP bar, claw damage, the next unlock and those already had.</summary>
    private float DrawWolfLevel(SpriteBatch b, float y)
    {
        var who = Game1.player;
        var state = StardewAlchemy.Forms.WolfLevels.State(who);
        int xp = state?.Xp ?? 0, level = WolfLevel.LevelFor(xp);
        string head = T("wolflevel.page.level", new { level, max = WolfLevel.Max });
        Utility.drawTextWithShadow(b, head, Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
        // The XP bar, after the level.
        int barX = RightX + (int)Game1.smallFont.MeasureString(head).X + 16, barW = Math.Max(80, RightX + PageW - barX), barY = (int)y + 8;
        var (into, span) = WolfLevel.Progress(xp);
        float fill = span == 0 ? 1f : into / (float)span;
        b.Draw(Game1.staminaRect, new Rectangle(barX, barY, barW, 20), new Color(60, 40, 30) * 0.6f);
        b.Draw(Game1.staminaRect, new Rectangle(barX + 2, barY + 2, (int)((barW - 4) * fill), 16), new Color(120, 150, 230));
        y += 36;
        string xpLine = level >= WolfLevel.Max ? T("wolflevel.page.max", new { xp }) : T("wolflevel.page.xp", new { into, span });
        Utility.drawTextWithShadow(b, xpLine, Game1.smallFont, new Vector2(RightX, y), Game1.textColor * 0.8f);
        y += 36;
        var (min, max) = WolfLevel.SwipeDamage(level, false);
        var (umin, umax) = WolfLevel.SwipeDamage(level, true);
        Utility.drawTextWithShadow(b, T("wolflevel.page.claws", new { min, max, umin, umax }), Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
        y += 40;
        string tool = T($"wolflevel.tool.{WolfLevel.ClawToolLevel(level)}");
        Utility.drawTextWithShadow(b, T("wolflevel.page.tools", new { tool }), Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
        y += 40;
        if (WolfLevel.PerkAt(level + 1) is { } next)
        {
            string text = Game1.parseText(T("wolflevel.page.next", new { level = next.Level, name = T($"wolflevel.perk.{next.Id}.name"), what = T($"wolflevel.perk.{next.Id}.text") }), Game1.smallFont, PageW);
            Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(RightX, y), Game1.textColor * 0.7f);
            y += Game1.smallFont.MeasureString(text).Y + 12;
        }
        var have = WolfLevel.Perks.Where(p => WolfLevel.Has(level, p)).Select(p => T($"wolflevel.perk.{p.Id}.name")).ToList();
        if (have.Count > 0)
        {
            string text = Game1.parseText(T("wolflevel.page.have", new { names = string.Join(", ", have) }), Game1.smallFont, PageW);
            Utility.drawTextWithShadow(b, text, Game1.smallFont, new Vector2(RightX, y), Game1.textColor);
            y += Game1.smallFont.MeasureString(text).Y + 12;
        }
        return y;
    }

    private static void DrawBox(SpriteBatch b, Vector2 at, bool ticked) =>
        b.Draw(Game1.content.Load<Texture2D>(Ids.Texture("grimoire-goal")), at, new Rectangle(ticked ? 9 : 0, 0, 9, 9), Color.White, 0f, Vector2.Zero, 3f, SpriteEffects.None, 0.88f);
}
