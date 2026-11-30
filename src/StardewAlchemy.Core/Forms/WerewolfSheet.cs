namespace StardewAlchemy.Core.Forms;

/// <summary>
/// The layout of artwork/exports/werewolf.png (the art team's stand and walk sheet, art list row 1): rows are the facings
/// down, right, up, left (the art team's usual order; the game numbers facings 0 up, 1 right, 2 down, 3 left), column 0 is
/// standing and columns 1-4 are the walk cycle. Each cell is 32 x 32 with the feet centred on the bottom row.
/// Every other werewolf sheet is in <see cref="WerewolfSets"/>.
/// </summary>
public static class WerewolfSheet
{
    public const string FileName = "werewolf.png";
    public const int Cell = 32;
    public const int Columns = 5;
    public const int Rows = 4;
    public const int WalkFrames = 4;

    /// <summary>Milliseconds each walk frame shows.</summary>
    public const int WalkFrameMs = 130;

    /// <summary>The point in a cell that sits on the player's feet (bottom centre).</summary>
    public const int OriginX = 16, OriginY = 31;

    /// <summary>The sheet row for a game facing: rows go down, right, up, left.</summary>
    public static int RowFor(int facing) => facing switch { 0 => 2, 1 => 1, 3 => 3, _ => 0 };

    /// <summary>The cell (x, y, width, height in sheet pixels) for a facing, moving or standing, at a time.</summary>
    public static (int X, int Y, int Width, int Height) Source(int facing, bool moving, double milliseconds)
    {
        int col = moving ? 1 + (int)(Math.Max(0, milliseconds) / WalkFrameMs % WalkFrames) : 0;
        return (col * Cell, RowFor(facing) * Cell, Cell, Cell);
    }
}
