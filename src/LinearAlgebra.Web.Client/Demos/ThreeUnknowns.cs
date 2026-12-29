using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Controls;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The rules of the experiment "One unknown after the other": three equations with three unknowns. The visitor takes one equation away from another so often that
/// an unknown disappears, three times. Then the equations look like stairs, and the unknowns follow from the bottom up.
/// </summary>
/// <remarks>
/// The steps are those of a person with whole numbers. <see cref="Elimination"/> begins with the largest number and exchanges equations for that. It only checks the
/// results, in the tests.
/// </remarks>
/// <param name="List">Which third equation there is, counted from 0.</param>
/// <param name="Done">How many steps have been written down.</param>
/// <param name="Times">How often one equation is taken away from the other one at the moment.</param>
public sealed record ThreeUnknowns(int List, int Done = 0, int Times = 0)
{
    /// <summary>The slider goes from 0 to this.</summary>
    public const int Largest = 4;

    // So many steps until the equations look like stairs.
    private const int StepsDown = 3;

    /// <summary>The first two equations are the same in all three lists.</summary>
    public static readonly Equation First = new(1, 1, 1, 6), Second = new(2, 3, 1, 11);

    /// <summary>With the first one there is one solution. The second one is the sum of the first two equations, and the third one contradicts it.</summary>
    public static readonly IReadOnlyList<Equation> Thirds = [new(1, 2, 3, 14), new(3, 4, 2, 17), new(3, 4, 2, 18)];

    public static readonly ThreeUnknowns Beginning = new(0);

    // Which equation is taken away from which one, counted from 0, and what should disappear there.
    private static readonly (int Changed, int Taken, string Unknown, Func<Equation, double> Count)[] s_down =
    [
        (1, 0, "x", equation => equation.OfX),
        (2, 0, "x", equation => equation.OfX),
        (2, 1, "y", equation => equation.OfY),
    ];

    /// <summary>Whether an unknown should disappear. Otherwise it goes from the bottom up, or nothing is left to do.</summary>
    public bool IsGoingDown => Done < StepsDown;

    /// <summary>The three equations after the steps that have been written down.</summary>
    public IReadOnlyList<Equation> Equations
    {
        get
        {
            Equation[] all = [First, Second, Thirds[List]];
            for (int step = 0; step < Done; step++)
            {
                if (step < StepsDown)
                {
                    (int changed, int taken, _, Func<Equation, double> count) = s_down[step];
                    all[changed] = all[changed].Minus(count(all[changed]) / count(all[taken]), all[taken]);
                }
                else if (step == StepsDown)
                {
                    all[2] = all[2].DividedBy(all[2].OfZ);
                }
                else if (step == StepsDown + 1)
                {
                    all[1] = all[1].Minus(all[1].OfZ, all[2]); // z is a number now, so this puts it in
                }
                else
                {
                    all[0] = all[0].Minus(all[0].OfZ, all[2]).Minus(all[0].OfY, all[1]);
                }
            }

            return all;
        }
    }

    /// <summary>Which equation is going to change, counted from 0, and which one is taken away from it. Only on the way down.</summary>
    public (int Changed, int Taken)? Pair => IsGoingDown ? (s_down[Done].Changed, s_down[Done].Taken) : null;

    /// <summary>What becomes of the changed equation with the position of the slider. Only on the way down.</summary>
    public Equation? New => Pair is var (changed, taken) && Equations is var all ? all[changed].Minus(Times, all[taken]) : null;

    /// <summary>What the last equation of the stairs says about the solutions. Null as long as there are no stairs.</summary>
    public SolutionKind? Kind => IsGoingDown ? null
        : Equations[2] is { OfZ: 0, Right: var right } ? right == 0 ? SolutionKind.Endless : SolutionKind.None
        : SolutionKind.One;

    public bool IsFinished => Kind switch { null => false, SolutionKind.One => Done == StepsDown + 3, _ => true };

    /// <summary>Whether the next step can be written down: on the way down only if the unknown has disappeared.</summary>
    public bool CanWrite => IsGoingDown ? Left == 0 : !IsFinished;

    // How much of the unknown is left that should disappear.
    private double Left => New is { } equation ? s_down[Done].Count(equation) : 0;

    public ThreeUnknowns Take(int times) => this with { Times = times };

    /// <summary>Writes the next step down. The slider begins at 0 again.</summary>
    public ThreeUnknowns Write() => CanWrite ? this with { Done = Done + 1, Times = 0 } : this;

    /// <summary>Undoes the last step: everything is as it was before it was written down, the slider as well.</summary>
    public ThreeUnknowns Back()
    {
        if (Done == 0)
        {
            return this;
        }

        ThreeUnknowns before = this with { Done = Done - 1, Times = 0 };
        return before.IsGoingDown ? Enumerable.Range(0, Largest + 1).Select(before.Take).Single(state => state.CanWrite) : before;
    }

    // ---- What it says ----

    /// <summary>What to do next.</summary>
    public string Task(Lang lang)
    {
        if (Pair is var (changed, taken))
        {
            string unknown = s_down[Done].Unknown;
            return lang.Pick($"Take equation {taken + 1} away from equation {changed + 1} so often that {unknown} disappears.",
                $"Zieh Gleichung {taken + 1} so oft von Gleichung {changed + 1} ab, dass {unknown} verschwindet.");
        }

        return IsFinished ? lang.Pick("Finished. “Back” undoes the last step.", "Fertig. „Zurück“ macht den letzten Schritt rückgängig.")
            : lang.Pick("Now from the bottom up: the last equation comes first.", "Jetzt von unten nach oben: Die letzte Gleichung kommt zuerst.");
    }

    /// <summary>What the button does that writes the next step down.</summary>
    public string Action(Lang lang) => (IsFinished ? Done - 1 : Done) switch
    {
        < StepsDown => lang.Pick("Write it down", "Aufschreiben"),
        StepsDown => lang.Pick($"Divide by {Number(lang, StairsAt(StepsDown)[2].OfZ)}", $"Durch {Number(lang, StairsAt(StepsDown)[2].OfZ)} teilen"),
        StepsDown + 1 => lang.Pick($"Put in {Equations[2].Text(lang)}", $"{Equations[2].Text(lang)} einsetzen"),
        _ => lang.Pick("Put in both", "Beide einsetzen"),
    };

    /// <summary>What has come out of the last step, or what the position of the slider leads to.</summary>
    public IReadOnlyList<string> Sentences(Lang lang)
    {
        if (New is { } equation)
        {
            string unknown = s_down[Done].Unknown;
            if (Left != 0)
            {
                string left = $"{(Left < 0 ? "\u2212" : "")}{(Math.Abs(Left) == 1 ? "" : Number(lang, Math.Abs(Left)))}{unknown}";
                return Times == 0 ? [lang.Pick("Nothing has been taken away yet.", "Noch ist nichts abgezogen.")]
                    : Left > 0 ? [lang.Pick($"Not often enough: {left} is left.", $"Noch nicht oft genug: {left} bleibt übrig.")]
                    : [lang.Pick($"Too often: {left} is left.", $"Zu oft: {left} bleibt übrig.")];
            }

            bool isNothingLeft = equation is { OfX: 0, OfY: 0, OfZ: 0 };
            return
            [
                isNothingLeft ? lang.Pick($"{unknown} has disappeared, and z with it.", $"{unknown} ist verschwunden und z gleich mit.")
                    : lang.Pick($"{unknown} has disappeared.", $"{unknown} ist verschwunden."),
                .. isNothingLeft ? new[] { Meaning(lang, equation) } : [],
                lang.Pick($"Write the new equation down: it takes the place of equation {Pair!.Value.Changed + 1}.", $"Schreib die neue Gleichung auf: Sie ersetzt Gleichung {Pair!.Value.Changed + 1}."),
            ];
        }

        IReadOnlyList<Equation> all = Equations;
        return Kind switch
        {
            SolutionKind.Endless =>
            [
                Meaning(lang, all[2]),
                lang.Pick($"So there are endlessly many solutions. Two of them for x, y and z: {Examples} and {OtherExamples}.", $"Also gibt es unendlich viele Lösungen. Zwei davon für x, y und z: {Examples} und {OtherExamples}."),
            ],
            SolutionKind.None =>
            [
                Meaning(lang, all[2]),
                lang.Pick("So no three numbers fit all three equations: there is no solution.", "Also passen keine drei Zahlen zu allen drei Gleichungen: Es gibt keine Lösung."),
            ],
            _ => (Done - StepsDown) switch
            {
                0 =>
                [
                    lang.Pick("The equations look like stairs now.", "Die Gleichungen sehen jetzt aus wie eine Treppe."),
                    lang.Pick($"The last one only has z left: {all[2].Text(lang)}.", $"In der letzten gibt es nur noch z: {all[2].Text(lang)}."),
                ],
                1 => [lang.Pick($"Both sides divided by {Number(lang, StairsAt(StepsDown)[2].OfZ)}: {all[2].Text(lang)}.", $"Beide Seiten durch {Number(lang, StairsAt(StepsDown)[2].OfZ)} geteilt: {all[2].Text(lang)}.")],
                2 => [lang.Pick($"Equation 2: {PutIn(lang, 1)}, so {all[1].Text(lang)}.", $"Gleichung 2: {PutIn(lang, 1)}, also {all[1].Text(lang)}.")],
                _ =>
                [
                    lang.Pick($"Equation 1: {PutIn(lang, 0)}, so {all[0].Text(lang)}.", $"Gleichung 1: {PutIn(lang, 0)}, also {all[0].Text(lang)}."),
                    lang.Pick($"There is exactly one solution: {all[0].Text(lang)}, {all[1].Text(lang)} and {all[2].Text(lang)}.", $"Es gibt genau eine Lösung: {all[0].Text(lang)}, {all[1].Text(lang)} und {all[2].Text(lang)}."),
                ],
            },
        };
    }

    // If endlessly many solutions are left, these are two of them, for x, y and z.
    private const string Examples = "1,\u00A02,\u00A03", OtherExamples = "3,\u00A01,\u00A02";

    // Without an unknown, only "0 = 0" or something like "0 = 1" is left.
    private static string Meaning(Lang lang, Equation equation) => equation.Right == 0
        ? lang.Pick($"{equation.Text(lang)} is always true: it says nothing new.", $"{equation.Text(lang)} stimmt immer: Das sagt nichts Neues.")
        : lang.Pick($"{equation.Text(lang)} can never be true.", $"{equation.Text(lang)} kann nie stimmen.");

    // An equation of the stairs with the numbers that are known already: y − 3 = −1.
    private string PutIn(Lang lang, int row)
    {
        Equation equation = StairsAt(StepsDown)[row];
        IReadOnlyList<Equation> known = Equations;
        double[] parts = row == 1 ? [equation.OfZ * known[2].Right] : [equation.OfY * known[1].Right, equation.OfZ * known[2].Right];
        string unknown = row == 1 ? "y" : "x";
        return $"{unknown}{string.Concat(parts.Select(part => $"\u00A0{(part < 0 ? "\u2212" : "+")}\u00A0{Number(lang, Math.Abs(part))}"))}\u00A0=\u00A0{Number(lang, equation.Right)}";
    }

    private IReadOnlyList<Equation> StairsAt(int done) => (this with { Done = done }).Equations;

    private static string Number(Lang lang, double value) => Controls.Write.Number(lang, value);
}
