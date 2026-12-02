using Microsoft.Xna.Framework;
using StardewAlchemy.Core;
using StardewAlchemy.Core.Forms;
using StardewValley;

namespace StardewAlchemy.Forms;

/// <summary>
/// What each werewolf player is doing, for the animator. Abilities are started on the player's own machine and shared
/// through the player's <c>modData</c> ("swipe#12"), so co-op players see each other's swipes and howls.
/// </summary>
internal sealed class WolfActor
{
    public const string ActionKey = BuildInfo.UniqueId + "/Act";

    public string? Action;
    public double ActionStart;
    private int seenSeq = -1;
    private int seq;

    private int lastFacing = -1;
    private Vector2 lastPosition;
    private double movingSince = -1;
    private double lastMovedAt = double.MinValue;
    private int lastHealth = -1;
    private double hurtAt = double.MinValue;
    private double faintStart = -1, eatStart = -1, holdStart = -1;
    public double StillSince = Now;

    /// <summary>For play tests: forces a clip and time for drawing (null = what the player is really doing).</summary>
    public (WerewolfClip Clip, double Ms)? Forced;

    public static double Now => Game1.currentGameTime?.TotalGameTime.TotalMilliseconds ?? 0;

    /// <summary>Starts an ability on this (local) player and shares it.</summary>
    public void Start(Farmer who, string? action)
    {
        Action = action;
        ActionStart = Now;
        seq = Math.Max(seq, seenSeq) + 1;
        seenSeq = seq;
        who.modData[ActionKey] = $"{action ?? ""}#{seq}";
    }

    public double ActionMs => Now - ActionStart;

    /// <summary>True while an ability is still playing (a fidget doesn't count: anything interrupts it).</summary>
    public bool Busy => Action != null && !IsFidget(Action) && !WerewolfActions.IsOver(Action, ActionMs);

    private static bool IsFidget(string action) => action.StartsWith("fidget");

    /// <summary>Once a tick: follows what the player is doing.</summary>
    public void Update(Farmer who)
    {
        double now = Now;
        if (!who.IsLocalPlayer && who.modData.TryGetValue(ActionKey, out string? shared))
        {
            int hash = shared.LastIndexOf('#');
            if (hash >= 0 && int.TryParse(shared[(hash + 1)..], out int s) && s != seenSeq)
            {
                seenSeq = s;
                string name = shared[..hash];
                Action = name.Length == 0 ? null : name;
                ActionStart = now;
            }
        }
        if (Action != null && WerewolfActions.IsOver(Action, now - ActionStart))
            Action = null;

        // Moving one way: the player really moved in the last moment and didn't turn (bumping into something stops it).
        if (who.Position != lastPosition)
            lastMovedAt = now;
        bool moved = MovedRecently(now);
        if (!moved)
            movingSince = -1;
        else if (movingSince < 0 || who.FacingDirection != lastFacing)
            movingSince = now;
        lastFacing = who.FacingDirection;
        lastPosition = who.Position;

        if (lastHealth >= 0 && who.health < lastHealth)
            hurtAt = now;
        lastHealth = who.health;

        bool fainting = who.FarmerSprite.isPassingOut() || who.passedOut || (who.health <= 0 && Game1.killScreen && who.IsLocalPlayer);
        faintStart = fainting ? (faintStart < 0 ? now : faintStart) : -1;
        eatStart = who.isEating ? (eatStart < 0 ? now : eatStart) : -1;
        bool holding = !who.isEating && who.FarmerSprite.CurrentFrame == 57;
        holdStart = holding ? (holdStart < 0 ? now : holdStart) : -1;

        if (Choose(who).Clip != WerewolfSets.Idle)
            StillSince = now;
    }

    public static bool IsMoving(Farmer who) => who.isMoving() && !who.UsingTool;

    private bool MovedRecently(double now) => now - lastMovedAt < 120;

    public WolfPose Pose(Farmer who)
    {
        double now = Now;
        return new WolfPose
        {
            Action = Action,
            ActionMs = now - ActionStart,
            SinceHurtMs = hurtAt == double.MinValue ? null : now - hurtAt,
            FaintingMs = faintStart < 0 ? null : now - faintStart,
            Eating = eatStart >= 0,
            EatingMs = eatStart < 0 ? 0 : now - eatStart,
            HoldingUp = holdStart >= 0,
            HoldingUpMs = holdStart < 0 ? 0 : now - holdStart,
            Sitting = who.IsSitting(),
            InBed = who.isInBed.Value,
            Swimming = who.swimming.Value,
            Moving = IsMoving(who) || MovedRecently(now),
            MovingOneWayMs = movingSince < 0 ? 0 : now - movingSince,
            LopeAfterMs = WolfLevel.LopeAfterMs(WolfLevels.Of(who)),
            ClockMs = now,
        };
    }

    public (WerewolfClip Clip, double Ms) Choose(Farmer who) => Forced ?? FormAnimator.Choose(Pose(who));
}

internal static class WolfActors
{
    private static readonly Dictionary<long, WolfActor> actors = new();

    public static WolfActor For(Farmer who)
    {
        if (!actors.TryGetValue(who.UniqueMultiplayerID, out var actor))
            actors[who.UniqueMultiplayerID] = actor = new WolfActor();
        return actor;
    }

    public static void UpdateAll()
    {
        foreach (var who in Game1.getOnlineFarmers())
            if (Werewolf.IsWerewolf(who))
                For(who).Update(who);
    }

    public static void Forget(Farmer who) => actors.Remove(who.UniqueMultiplayerID);
}
