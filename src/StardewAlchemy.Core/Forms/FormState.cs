namespace StardewAlchemy.Core.Forms;

/// <summary>
/// Which form a player is in, as stored on the player (<c>modData</c>): "werewolf@123" means werewolf form on game day 123
/// (the game's total days played). A form lasts until the end of the day it started, so a stale value reads as human.
/// </summary>
public readonly record struct FormState(string Form, int Day)
{
    public const string Human = "";
    public const string Werewolf = "werewolf";

    /// <summary>The <c>modData</c> key the form is kept under; co-op players see it through the game's own sync.</summary>
    public const string ModDataKey = BuildInfo.UniqueId + "/Form";

    public static FormState None => new(Human, 0);

    public string Encode() => Form.Length == 0 ? "" : $"{Form}@{Day}";

    /// <summary>Reads a stored value; anything unreadable is human.</summary>
    public static FormState Decode(string? stored)
    {
        if (string.IsNullOrWhiteSpace(stored))
            return None;
        int at = stored.LastIndexOf('@');
        if (at <= 0 || !int.TryParse(stored[(at + 1)..], out int day) || day < 0)
            return None;
        string form = stored[..at];
        return IsKnown(form) ? new FormState(form, day) : None;
    }

    /// <summary>The form that applies today: the stored one if it started today, else human.</summary>
    public string ActiveOn(int today) => Form.Length > 0 && Day == today ? Form : Human;

    public static bool IsKnown(string form) => form == Werewolf || SmallForm.ByName(form) != null;
}
