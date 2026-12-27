using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>A rectangle in the plane.</summary>
public readonly record struct Area(double XMin, double YMin, double XMax, double YMax);

/// <summary>
/// Where a handle may go: anywhere, along a circle or along a line, if wanted only in steps, or among a few places. JavaScript reports the
/// place of the pointer, and this decides what becomes of it.
/// </summary>
public abstract record Track
{
    // With the arrow keys: a tenth of a square, or one degree. If the steps of the pointer are larger, those of the keys are, too.
    private const double KeyStep = 0.1;
    private const double KeyStepInDegrees = 1;

    /// <summary>True if the handle can move to the right and up independently.</summary>
    public abstract bool HasTwoDirections { get; }

    /// <summary>Everywhere in the visible part of the plane.</summary>
    /// <param name="snap">
    /// Only multiples of this, for example 1 for whole numbers. With 0.01, nobody notices the steps, and the numbers in the text are
    /// exact, so that a visitor can check a sum.
    /// </param>
    /// <param name="within">Only this part of it, for example so that the sum of two arrows can be seen, too.</param>
    public static Track Free(double snap = 0, Area? within = null) => new FreeTrack(snap, within);

    /// <summary>Along a circle.</summary>
    /// <param name="centre">Its middle.</param>
    /// <param name="radius">Its radius.</param>
    /// <param name="snapInDegrees">Only directions that are a multiple of this.</param>
    public static Track Circle(Vector2D centre, double radius, double snapInDegrees = 0) => new CircleTrack(centre, radius, snapInDegrees);

    /// <summary>Along a straight line.</summary>
    /// <param name="from">One end. The keys to the left and down lead there.</param>
    /// <param name="to">The other end.</param>
    /// <param name="snap">Only places whose distance from the first end is a multiple of this.</param>
    public static Track Line(Vector2D from, Vector2D to, double snap = 0) => new LineTrack(from, to, snap);

    /// <summary>From one of a few places to the next. A handle never stops between them.</summary>
    /// <param name="places">All places. The keys to the right and up lead to the next one in this list.</param>
    public static Track Among(IReadOnlyList<Vector2D> places) => new PlacesTrack(places);

    /// <summary>The place on this track that is nearest to the pointer.</summary>
    /// <param name="pointer">Where the visitor would like to have the handle.</param>
    /// <param name="visible">The part of the plane that can be seen. A handle outside of it could not be brought back.</param>
    public abstract Vector2D Nearest(Vector2D pointer, Area visible);

    /// <summary>The place after an arrow key.</summary>
    /// <param name="place">Where the handle is.</param>
    /// <param name="right">How many steps to the right, negative for the left.</param>
    /// <param name="up">How many steps up, negative for down. On a circle or a line, up and right are the same: further along.</param>
    /// <param name="visible">The part of the plane that can be seen.</param>
    public abstract Vector2D Step(Vector2D place, int right, int up, Area visible);

    /// <summary>The place in words, for people who cannot see it: "2 to the right, 1 up", or on a circle only the direction.</summary>
    public virtual string Describe(Lang lang, Vector2D place) => lang.Pick(
        $"{Size(lang, place.X)} to the {(place.X < 0 ? "left" : "right")}, {Size(lang, place.Y)} {(place.Y < 0 ? "down" : "up")}",
        $"{Size(lang, place.X)} nach {(place.X < 0 ? "links" : "rechts")}, {Size(lang, place.Y)} nach {(place.Y < 0 ? "unten" : "oben")}");

    private static string Size(Lang lang, double value) =>
        lang.Format(Math.Round(Math.Abs(value), 2, MidpointRounding.AwayFromZero), "0.##");

    // The nearest multiple of the step that is still between the ends. A step of 0 allows everything.
    private static double Snap(double value, double min, double max, double step)
    {
        if (step == 0)
        {
            return Math.Clamp(value, min, max);
        }

        // One part in a billion of a step: 0.3 / 0.1 is a little less than 3.
        double count = Math.Clamp(Math.Round(value / step), Math.Ceiling(min / step - 1e-9), Math.Floor(max / step + 1e-9));
        return Math.Round(count * step, 12) + 0.0; // never -0
    }

    // Moves to a multiple of the step, but never backwards, which could happen at the edge.
    private static double Move(double value, int count, double min, double max, double step)
    {
        double moved = Snap(value + count * step, min, max, step);
        return count > 0 ? Math.Max(value, moved) : count < 0 ? Math.Min(value, moved) : value;
    }

    private sealed record FreeTrack(double SnapStep, Area? Within) : Track
    {
        public override bool HasTwoDirections => true;

        public override Vector2D Nearest(Vector2D pointer, Area visible)
        {
            visible = Limit(visible);
            return new Vector2D(
                Snap(pointer.X, visible.XMin, visible.XMax, SnapStep),
                Snap(pointer.Y, visible.YMin, visible.YMax, SnapStep));
        }

        public override Vector2D Step(Vector2D place, int right, int up, Area visible)
        {
            visible = Limit(visible);
            double step = Math.Max(SnapStep, KeyStep);
            return Nearest(new Vector2D(
                Move(place.X, right, visible.XMin, visible.XMax, step),
                Move(place.Y, up, visible.YMin, visible.YMax, step)), visible);
        }

        private Area Limit(Area visible) => Within is not { } area ? visible : new Area(
            Math.Max(visible.XMin, area.XMin), Math.Max(visible.YMin, area.YMin),
            Math.Min(visible.XMax, area.XMax), Math.Min(visible.YMax, area.YMax));
    }

    private sealed record CircleTrack(Vector2D Centre, double Radius, double SnapInDegrees) : Track
    {
        public override bool HasTwoDirections => false;

        public override Vector2D Nearest(Vector2D pointer, Area visible) => At(Snap(Direction(pointer), 0, 360, SnapInDegrees));

        public override Vector2D Step(Vector2D place, int right, int up, Area visible)
        {
            double step = Math.Max(SnapInDegrees, KeyStepInDegrees);
            return At(Move(Direction(place), right + up, double.NegativeInfinity, double.PositiveInfinity, step));
        }

        public override string Describe(Lang lang, Vector2D place) => $"{lang.Format(Math.Round(Direction(place)) % 360, "0")}°";

        // From the middle, every direction is equally near. Then it is the one to the right.
        private double Direction(Vector2D place) => (place - Centre).Direction ?? 0;

        private Vector2D At(double degrees) => Centre + Vector2D.At(degrees, Radius);
    }

    private sealed record LineTrack(Vector2D From, Vector2D To, double SnapStep) : Track
    {
        public override bool HasTwoDirections => false;

        private double Length => (To - From).Length;

        // Without a length there is only one place.
        private Vector2D Direction => Length == 0 ? Vector2D.Zero : 1 / Length * (To - From);

        public override Vector2D Nearest(Vector2D pointer, Area visible) => At(Snap(Along(pointer), 0, Length, SnapStep));

        public override Vector2D Step(Vector2D place, int right, int up, Area visible) =>
            At(Move(Along(place), right + up, 0, Length, Math.Max(SnapStep, KeyStep)));

        private double Along(Vector2D place) => (place - From).Dot(Direction);

        private Vector2D At(double distance) => From + distance * Direction;
    }

    private sealed record PlacesTrack(IReadOnlyList<Vector2D> Places) : Track
    {
        public override bool HasTwoDirections => false;

        public override Vector2D Nearest(Vector2D pointer, Area visible) => Places.MinBy(place => (place - pointer).Length);

        public override Vector2D Step(Vector2D place, int right, int up, Area visible)
        {
            int current = Enumerable.Range(0, Places.Count).MinBy(i => (Places[i] - place).Length);
            return Places[Math.Clamp(current + right + up, 0, Places.Count - 1)];
        }
    }
}
