using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>Everything about a plane that does not change while it is shown.</summary>
/// <param name="Lang">The language of the numbers on its axes.</param>
/// <param name="Area">
/// The part that can be seen in every window. One step to the right is always as long as one step up, otherwise turning would look
/// like bending. So there is usually more to see on two sides.
/// </param>
/// <param name="Description">What there is to see, for people who cannot see it.</param>
/// <param name="Grid">What lies below the drawings.</param>
/// <param name="LinesApart">
/// How far the lines of the grid are from each other. 0 means: as it suits the size of the picture, on a small one perhaps only every
/// second line. If the visitor counts the lines, they must not depend on that.
/// </param>
public sealed record PlaneOptions(Lang Lang, Area Area, string Description, Grid Grid = Grid.Plane, double LinesApart = 0);

/// <summary>What lies below the drawings.</summary>
public enum Grid
{
    /// <summary>Lines in both directions and two axes with numbers.</summary>
    Plane,

    /// <summary>Nothing, for a picture in which the numbers do not matter.</summary>
    None,
}

/// <summary>How the points of a path are drawn.</summary>
public enum PathStyle
{
    Line,
    Dots,
    LineAndDots,
}

/// <summary>Where the name of an arrow stands.</summary>
public enum LabelAt
{
    /// <summary>Beyond its point: for arrows that all begin at 0.</summary>
    Beyond,

    /// <summary>Beside its point, because something else goes on beyond it.</summary>
    Beside,

    /// <summary>Beyond its point if there is room, otherwise around it: where no arrow, no line and no ring crosses it.</summary>
    Clear,

    /// <summary>At its middle, on the left as seen along the arrow: for arrows that begin where others end.</summary>
    Left,

    /// <summary>At its middle, on the right as seen along the arrow.</summary>
    Right,
}

/// <summary>
/// The plane: a grid with axes, the same grid where a matrix takes it, and on them arrows, lines, paths, shapes, angles, dots, names and
/// handles to drag. It appears in <c>&lt;div id="..." class="plane"&gt;&lt;/div&gt;</c> in an experiment. Everything has a name, and drawing something with the same name again
/// replaces it. What has been drawn first lies at the bottom.
/// </summary>
/// <remarks>
/// Create it in OnAfterRenderAsync and dispose it together with the component. It is drawn at most once per frame, and only when
/// something has changed.
/// </remarks>
public sealed partial class Plane : IDisposable
{
    private readonly string _id;
    private readonly Lang _lang;

    private Plane(string id, Lang lang) => (_id, _lang) = (id, lang);

    /// <summary>The part of the plane that can be seen now, at least the one from the options.</summary>
    public Area Visible => GetVisible(_id) is [double xMin, double yMin, double xMax, double yMax] ? new(xMin, yMin, xMax, yMax) : default;

    /// <summary>Loads the JavaScript and draws the empty plane.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="options">What it shows.</param>
    public static async Task<Plane> CreateAsync(NavigationManager navigation, string id, PlaneOptions options)
    {
        await JsModules.LoadAsync(navigation, "plane");
        (double xMin, double yMin, double xMax, double yMax) = options.Area;
        Create(id, options.Description, options.Lang.Culture().Name, xMin, yMin, xMax, yMax, NameOf(options.Grid), options.LinesApart);
        return new Plane(id, options.Lang);
    }

    /// <summary>Draws an arrow.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where its point is.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">Its name. If another name is there already, it moves aside.</param>
    /// <param name="isFaint">Thin and dashed, for something that only helps or that was there before.</param>
    /// <param name="labelAt">Where the label stands.</param>
    public void DrawArrow(string name, Vector2D from, Vector2D to, Colour colour, string label = "", bool isFaint = false, LabelAt labelAt = LabelAt.Beyond) =>
        UpdateArrow(_id, name, from.X, from.Y, to.X, to.Y, colour.CssVariable(), label, NameOf(labelAt), isFaint, isBroad: false);

    /// <summary>
    /// Draws a shadow: an arrow so broad that it can still be seen when another arrow lies on it. Without a length it is a dot. Draw it
    /// before the arrows that may cover it.
    /// </summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where its point is.</param>
    /// <param name="label">What stands beside it.</param>
    /// <param name="labelAt">Where the label stands.</param>
    public void DrawShadow(string name, Vector2D from, Vector2D to, string label = "", LabelAt labelAt = LabelAt.Beyond) =>
        UpdateArrow(_id, name, from.X, from.Y, to.X, to.Y, Colour.Result.CssVariable(), label, NameOf(labelAt), isFaint: false, isBroad: true);

    /// <summary>
    /// Draws the lines of the grid where a matrix takes them. They lie directly on the resting grid, which becomes paler, and below
    /// everything else. If they come too close to each other, only every 2nd, 5th, 10th and so on is drawn, and lines from far outside are
    /// paler. A flat matrix leaves a single line, and one of zeros a dot.
    /// </summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="matrix">The movement.</param>
    public void DrawMovedGrid(string name, Matrix2D matrix) =>
        UpdateMovedGrid(_id, name, matrix.First.X, matrix.First.Y, matrix.Second.X, matrix.Second.Y, matrix.IsFlat);

    /// <summary>Draws a line without ends, for example through all multiples of an arrow.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="through">A place on it. Its label stands beside this place.</param>
    /// <param name="direction">Where it leads. Its length does not matter, but without a length there is only a dot.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">Its name.</param>
    /// <param name="labelAt">On which side the name stands, seen along the line: <see cref="LabelAt.Left"/> or <see cref="LabelAt.Right"/>.</param>
    public void DrawLine(string name, Vector2D through, Vector2D direction, Colour colour, string label = "", LabelAt labelAt = LabelAt.Right) =>
        UpdateLine(_id, name, through.X, through.Y, direction.X, direction.Y, colour.CssVariable(), label, NameOf(labelAt));

    /// <summary>Draws a path from point to point.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="points">All points. They may lie outside of the visible part.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="style">As a line, as dots, or both.</param>
    /// <param name="thickness">The width of the line in pixels. Dots are three times as wide.</param>
    public void DrawPath(string name, Span<Vector2D> points, Colour colour, PathStyle style = PathStyle.Line, double thickness = 2) =>
        UpdatePath(_id, name, AsDoubles(points), colour.CssVariable(), style != PathStyle.Dots, style != PathStyle.Line, thickness);

    /// <summary>Draws a shape with a pale filling, for example <see cref="Figure.F"/> or the parallelogram of two arrows.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="corners">Its corners. The last one is connected to the first.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawShape(string name, Span<Vector2D> corners, Colour colour) =>
        UpdateShape(_id, name, AsDoubles(corners), colour.CssVariable(), isOutline: false);

    /// <summary>
    /// Draws a shape as a dashed outline without a filling, for something that is not there yet, or not any more: it can be told apart from
    /// <see cref="DrawShape"/> without looking at the colour.
    /// </summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="corners">Its corners. The last one is connected to the first.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawOutline(string name, Span<Vector2D> corners, Colour colour) =>
        UpdateShape(_id, name, AsDoubles(corners), colour.CssVariable(), isOutline: true);

    /// <summary>Draws an angle as an arc with a small point that shows the direction. It has the same size at every scale.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="centre">The corner of the angle.</param>
    /// <param name="from">Where it begins, in degrees, for example the <see cref="Vector2D.Direction"/> of an arrow.</param>
    /// <param name="to">Where it ends. More than <paramref name="from"/> means a turn to the left.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">What stands beside it, for example "56°".</param>
    /// <param name="radius">The distance from the corner in pixels, so that several angles can lie around each other.</param>
    public void DrawAngle(string name, Vector2D centre, double from, double to, Colour colour, string label = "", double radius = 36) =>
        UpdateAngle(_id, name, centre.X, centre.Y, double.DegreesToRadians(from), double.DegreesToRadians(to), radius, colour.CssVariable(), label);

    /// <summary>Draws a dot with a name beside it, or only the name.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="label">What stands beside it.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="hasDot">False for the name alone, which then stands exactly at the place.</param>
    public void DrawLabel(string name, Vector2D place, string label, Colour colour, bool hasDot = true) =>
        UpdateLabel(_id, name, place.X, place.Y, label, colour.CssVariable(), hasDot);

    /// <summary>Draws a goal that the visitor should reach: a ring, which is filled as soon as they are there.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="label">What stands above it.</param>
    /// <param name="isReached">Whether it is filled.</param>
    /// <param name="isLabelBelow">Whether the label stands below it instead, because something else is above.</param>
    public void DrawGoal(string name, Vector2D place, string label, bool isReached, bool isLabelBelow = false) =>
        UpdateGoal(_id, name, place.X, place.Y, label, Colour.Chalk.CssVariable(), isReached, isLabelBelow);

    /// <summary>Removes what has been drawn with this name, if there is something.</summary>
    public void Remove(string name) => Remove(_id, name);

    /// <summary>Shows another part of the plane.</summary>
    public void Show(Area area) => Show(_id, area.XMin, area.YMin, area.XMax, area.YMax);

    /// <summary>Changes what lies below the drawings.</summary>
    public void ShowGrid(Grid grid) => ShowGrid(_id, NameOf(grid));

    /// <summary>Shows or hides the circle with the radius 1 around 0.</summary>
    public void ShowUnitCircle(bool isShown) => ShowUnitCircle(_id, isShown);

    /// <summary>
    /// Adds a point that the visitor can move with the mouse, a finger or the keys. It is only a ring: draw an arrow or a dot to the
    /// same place, in <paramref name="moved"/> as well.
    /// </summary>
    /// <param name="name">What a screen reader calls it, for example "first arrow".</param>
    /// <param name="place">Where it is at first.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="track">Where it may go.</param>
    /// <param name="moved">Called with the new place, at most once per frame.</param>
    /// <param name="describe">How a screen reader says the place. If it is left out: "2 to the right, 1 up", and on a circle "56°".</param>
    public Handle AddHandle(string name, Vector2D place, Colour colour, Track track, Action<Vector2D> moved, Func<Vector2D, string>? describe = null)
    {
        var handle = new Handle(this, name, track, moved, describe ?? (place => track.Describe(_lang, place)));
        AddHandle(_id, name, track.HasTwoDirections ? _lang.Pick("2D slider", "2D-Regler") : "", colour.CssVariable(), handle.Drag, handle.Step);
        handle.MoveTo(place);
        return handle;
    }

    /// <summary>True if everything can be found on the canvas, in its colour and where it should be. For tests.</summary>
    public bool IsDrawn() => IsDrawn(_id);

    /// <summary>
    /// For each place, whether a line of a moved grid can be seen there. <see cref="IsDrawn()"/> cannot find rows and columns that are mixed
    /// up, because it only knows the numbers that have been sent. For tests.
    /// </summary>
    public bool[] HasMovedGridAt(Span<Vector2D> places) => [.. MovedGridAt(_id, AsDoubles(places)).Select(found => found != 0)];

    public void Dispose() => Dispose(_id);

    internal void MoveHandle(string name, Vector2D place, string text) => MoveHandle(_id, name, place.X, place.Y, text);

    internal void FixHandle(string name, bool isFixed) => FixHandle(_id, name, isFixed);

    internal void ShowHandle(string name, bool isShown) => ShowHandle(_id, name, isShown);

    private static string NameOf(Grid grid) => grid == Grid.Plane ? "plane" : "none";

    private static string NameOf(LabelAt labelAt) => labelAt switch { LabelAt.Beside => "beside", LabelAt.Clear => "clear", LabelAt.Left => "left", LabelAt.Right => "right", _ => "beyond" };

    // An arrow is nothing but two doubles, so nothing has to be copied.
    private static Span<double> AsDoubles(Span<Vector2D> points) => MemoryMarshal.Cast<Vector2D, double>(points);

    [JSImport("create", "plane")]
    private static partial void Create(string id, string description, string locale, double xMin, double yMin, double xMax, double yMax,
        string grid, double linesApart);

    [JSImport("updateArrow", "plane")]
    private static partial void UpdateArrow(string id, string name, double fromX, double fromY, double toX, double toY, string colour, string label,
        string labelAt, bool isFaint, bool isBroad);

    [JSImport("updateMovedGrid", "plane")]
    private static partial void UpdateMovedGrid(string id, string name, double firstX, double firstY, double secondX, double secondY, bool isFlat);

    [JSImport("updateLine", "plane")]
    private static partial void UpdateLine(string id, string name, double x, double y, double directionX, double directionY, string colour,
        string label, string labelAt);

    [JSImport("updatePath", "plane")]
    private static partial void UpdatePath(string id, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points, string colour,
        bool hasLine, bool hasDots, double thickness);

    [JSImport("updateShape", "plane")]
    private static partial void UpdateShape(string id, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> corners, string colour, bool isOutline);

    [JSImport("updateAngle", "plane")]
    private static partial void UpdateAngle(string id, string name, double x, double y, double from, double to, double radius, string colour, string label);

    [JSImport("updateLabel", "plane")]
    private static partial void UpdateLabel(string id, string name, double x, double y, string label, string colour, bool hasDot);

    [JSImport("updateGoal", "plane")]
    private static partial void UpdateGoal(string id, string name, double x, double y, string label, string colour, bool isReached, bool isLabelBelow);

    [JSImport("remove", "plane")]
    private static partial void Remove(string id, string name);

    [JSImport("show", "plane")]
    private static partial void Show(string id, double xMin, double yMin, double xMax, double yMax);

    [JSImport("showGrid", "plane")]
    private static partial void ShowGrid(string id, string grid);

    [JSImport("showUnitCircle", "plane")]
    private static partial void ShowUnitCircle(string id, bool isShown);

    [JSImport("addHandle", "plane")]
    private static partial void AddHandle(string id, string name, string kind, string colour,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<double, double> drag,
        [JSMarshalAs<JSType.Function<JSType.Number, JSType.Number>>] Action<int, int> step);

    [JSImport("moveHandle", "plane")]
    private static partial void MoveHandle(string id, string name, double x, double y, string text);

    [JSImport("fixHandle", "plane")]
    private static partial void FixHandle(string id, string name, bool isFixed);

    [JSImport("showHandle", "plane")]
    private static partial void ShowHandle(string id, string name, bool isShown);

    [JSImport("visible", "plane")]
    private static partial double[] GetVisible(string id);

    [JSImport("isDrawn", "plane")]
    private static partial bool IsDrawn(string id);

    [JSImport("movedGridAt", "plane")]
    private static partial double[] MovedGridAt(string id, [JSMarshalAs<JSType.MemoryView>] Span<double> points);

    [JSImport("dispose", "plane")]
    private static partial void Dispose(string id);
}

/// <summary>A point that the visitor can move, see <see cref="Plane.AddHandle(string, Vector2D, Colour, Track, Action{Vector2D}, Func{Vector2D, string}?)"/>.</summary>
public sealed class Handle
{
    private readonly Plane _plane;
    private readonly string _name;
    private readonly Track _track;
    private readonly Action<Vector2D> _moved;
    private readonly Func<Vector2D, string> _describe;
    private Vector2D _shown;

    internal Handle(Plane plane, string name, Track track, Action<Vector2D> moved, Func<Vector2D, string> describe) =>
        (_plane, _name, _track, _moved, _describe) = (plane, name, track, moved, describe);

    /// <summary>Where it belongs. A key goes on from here, also while it is shown somewhere else, see <see cref="ShowAt"/>.</summary>
    public Vector2D Place { get; private set; }

    /// <summary>
    /// True while the visitor cannot move it, because its place follows from something else at the moment. C# still can.
    /// Say on the page why, and how to get it free again.
    /// </summary>
    public bool IsFixed { get; private set; }

    /// <summary>Holds the handle where it is, or lets it go again.</summary>
    public void Fix(bool isFixed)
    {
        if (isFixed != IsFixed)
        {
            IsFixed = isFixed;
            _plane.FixHandle(_name, isFixed);
        }
    }

    /// <summary>False while it is not there at all, because the visitor moves something else at the moment.</summary>
    public bool IsShown { get; private set; } = true;

    /// <summary>Hides it or brings it back. It keeps its place, and C# can still move it.</summary>
    public void Show(bool isShown)
    {
        if (isShown != IsShown)
        {
            IsShown = isShown;
            _plane.ShowHandle(_name, isShown);
        }
    }

    /// <summary>Moves it from C#, for example back to its beginning. Nobody is told about it.</summary>
    public void MoveTo(Vector2D place)
    {
        Place = place;
        ShowAt(place);
    }

    /// <summary>
    /// Shows it somewhere else for a while, for example on its way during a movement. Its <see cref="Place"/> stays the same, or a key
    /// would go on from wherever the movement has come to. As soon as the visitor moves it, it is shown where it belongs.
    /// </summary>
    public void ShowAt(Vector2D place)
    {
        _shown = place;
        _plane.MoveHandle(_name, place, _describe(place));
    }

    internal void Drag(double x, double y) => Go(_track.Nearest(new Vector2D(x, y), _plane.Visible));

    internal void Step(int right, int up) => Go(_track.Step(Place, right, up, _plane.Visible));

    private void Go(Vector2D place)
    {
        if (!IsFixed && (place != Place || _shown != Place))
        {
            MoveTo(place);
            _moved(place);
        }
    }
}
