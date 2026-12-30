using LinearAlgebra.Core;

namespace LinearAlgebra.Web.Client.Demos;

/// <summary>
/// The quarter turns that a picture still has to go through, one after the other. The visitor may press the next button in the middle of a turn: then the
/// picture goes on from where it is, and never jumps.
/// </summary>
/// <param name="Legs">What is left of the turns, the next one first.</param>
public sealed record TurningWay(IReadOnlyList<TurningWay.Leg> Legs)
{
    public static readonly TurningWay None = new([]);

    /// <summary>How many quarter turns this way has, for example 1.4.</summary>
    public double Length => Legs.Sum(leg => leg.Length);

    /// <summary>One quarter turn after the other, from rest.</summary>
    public static TurningWay Of(params IEnumerable<Turning> turns)
    {
        (TurningWay way, Matrix3D before) = (None, Matrix3D.Resting);
        foreach (Turning turn in turns)
        {
            way = way.Then(before, turn);
            before = Matrix3D.Turn(turn, 90) * before;
        }

        return way;
    }

    /// <summary>One more quarter turn at the end.</summary>
    /// <param name="before">Where this way has led so far.</param>
    /// <param name="turn">The turn.</param>
    public TurningWay Then(Matrix3D before, Turning turn) => new([.. Legs, new Leg(before, turn, 0, 1)]);

    /// <summary>The last quarter turn is taken back. If the picture has not begun with it yet, it does not even begin.</summary>
    /// <param name="before">Where the picture was before this turn.</param>
    /// <param name="turn">The turn.</param>
    public TurningWay Back(Matrix3D before, Turning turn)
    {
        Leg last = Legs is [.., { To: 1 } leg] ? leg : new Leg(before, turn, 1, 1);
        IEnumerable<Leg> others = last.From < 1 ? Legs.SkipLast(1) : Legs;
        return new([.. others, .. last.From > 0 ? [last with { To = 0 }] : Array.Empty<Leg>()]);
    }

    /// <summary>Where the picture is after a part of this way.</summary>
    /// <param name="distance">
    /// In quarter turns. At the end of the way, and beyond it, the picture is where the last turn ends: the last frame of a movement may come exactly then.
    /// </param>
    public Matrix3D At(double distance)
    {
        (Leg leg, double share) = After(distance).Legs is [Leg next, ..] ? (next, next.From) : (Legs[^1], Legs[^1].To);
        return Matrix3D.Turn(leg.Turn, 90 * share) * leg.Before;
    }

    /// <summary>What is left after a part of this way.</summary>
    public TurningWay After(double distance)
    {
        for (int i = 0; i < Legs.Count; i++)
        {
            Leg leg = Legs[i];
            if (distance < leg.Length)
            {
                return new([leg with { From = leg.From + distance * Math.Sign(leg.To - leg.From) }, .. Legs.Skip(i + 1)]);
            }

            distance -= leg.Length;
        }

        return None;
    }

    /// <summary>A part of a quarter turn.</summary>
    /// <param name="Before">Where the picture is with a share of 0.</param>
    /// <param name="Turn">The turn.</param>
    /// <param name="From">The share of the turn at the beginning.</param>
    /// <param name="To">The share at the end: 1, or 0 if it is taken back.</param>
    public readonly record struct Leg(Matrix3D Before, Turning Turn, double From, double To)
    {
        public double Length => Math.Abs(To - From);
    }
}
