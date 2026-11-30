using StardewValley;

namespace StardewAlchemy.Story;

/// <summary>
/// A story talk with a villager, outside cutscenes: lines in their dialogue box (with portraits), farmer thoughts,
/// choices, emotes and code steps, played one after another. Each step waits for the box before it to close.
/// </summary>
internal sealed class Conversation
{
    private readonly List<Action<Action>> steps = new();

    public static Conversation With() => new();

    /// <summary>A villager's line (vanilla dialogue syntax: $h portraits, #$b# box breaks, @ for the player's name).</summary>
    public Conversation Say(NPC npc, string text)
    {
        steps.Add(next =>
        {
            Game1.DrawDialogue(new Dialogue(npc, null, text));
            AfterDialogue(next);
        });
        return this;
    }

    /// <summary>The farmer's thought, in a plain box.</summary>
    public Conversation Think(string text)
    {
        steps.Add(next =>
        {
            Game1.drawObjectDialogue(text.Replace("@", Game1.player.Name));
            AfterDialogue(next);
        });
        return this;
    }

    public Conversation Emote(Character who, int emote, int pauseMs = 900)
    {
        steps.Add(next =>
        {
            who.doEmote(emote);
            DelayedAction.functionAfterDelay(next, pauseMs);
        });
        return this;
    }

    public Conversation Do(Action action)
    {
        steps.Add(next =>
        {
            action();
            next();
        });
        return this;
    }

    /// <summary>A choice; the picked option's index (0-based) goes to <paramref name="then"/>, which adds the steps that follow it.</summary>
    public Conversation Choose(string prompt, string[] options, Action<int, Conversation> then)
    {
        steps.Add(next =>
        {
            var responses = options.Select((o, i) => new Response(i.ToString(), o)).ToArray();
            Game1.currentLocation.createQuestionDialogue(prompt, responses, (_, answer) =>
            {
                var branch = new Conversation();
                then(int.TryParse(answer, out int i) ? i : 0, branch);
                branch.Run(next);
            });
            AfterDialogue(() => { });
        });
        return this;
    }

    /// <summary>How many talks are still playing (play tests wait for 0).</summary>
    public static int Active { get; private set; }

    public void Run(Action? done = null)
    {
        int i = 0;
        Active++;
        void Next()
        {
            if (i >= steps.Count)
            {
                Active = Math.Max(0, Active - 1);
                done?.Invoke();
                return;
            }
            var step = steps[i++];
            step(Next);
        }
        Next();
    }

    /// <summary>Runs <paramref name="next"/> once the dialogue box that just opened has closed.</summary>
    private static void AfterDialogue(Action next)
    {
        if (Game1.activeClickableMenu == null && !Game1.dialogueUp)
        {
            next();
            return;
        }
        var previous = Game1.afterDialogues;
        Game1.afterDialogues = () =>
        {
            previous?.Invoke();
            next();
        };
    }
}
