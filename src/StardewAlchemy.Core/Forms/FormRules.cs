namespace StardewAlchemy.Core.Forms;

/// <summary>What a form changes. Every number for a form lives here, with a test that pins it.</summary>
public sealed record FormRules(int SpeedBonus, bool BlocksTools)
{
    /// <summary>Werewolf: faster on its feet; paws can't hold tools or weapons. Doors, chests and menus still work.</summary>
    public static readonly FormRules Werewolf = new(SpeedBonus: 2, BlocksTools: true);

    public static readonly FormRules Human = new(SpeedBonus: 0, BlocksTools: false);

    public static FormRules For(string form) => form == FormState.Werewolf ? Werewolf : Human;
}
