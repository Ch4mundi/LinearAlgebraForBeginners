using System.Runtime.InteropServices;
using System.Runtime.InteropServices.JavaScript;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Localization;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>Everything about a picture in space that does not change while it is shown.</summary>
/// <param name="Lang">The language of the words that a screen reader says.</param>
/// <param name="Room">What can be seen from every direction.</param>
/// <param name="Description">
/// What there is to see, for people who cannot see it. If something changes, <see cref="Space.Describe"/> it again.
/// </param>
/// <param name="From">From where it is seen at first.</param>
/// <param name="Direction">
/// Any other direction from which it is seen at first, as for <see cref="Space.LookFrom(Vector3D)"/>. For a picture in which none of the views shows what matters.
/// </param>
/// <param name="Pane">
/// For a picture with perspective: the part of a window pane that can be seen in every window. The eye is at 0 and looks forward, and the pane
/// is 1 away. So the place (1, 1, 2) is seen at (0.5, 0.5). Such a picture cannot be turned, and the room does not matter.
/// </param>
public sealed record SpaceOptions(Lang Lang, Room Room, string Description, View From = View.Slanted, Area? Pane = null, Vector3D? Direction = null);

/// <summary>A part of space that can be seen from every direction.</summary>
/// <param name="Middle">What the picture turns around.</param>
/// <param name="Half">How far it reaches from there to the right, up and forward.</param>
/// <param name="Radius">How far it reaches beyond that in every direction.</param>
public readonly record struct Room(Vector3D Middle, Vector3D Half, double Radius)
{
    /// <summary>For something that turns: it is equally large from every direction.</summary>
    public static Room Ball(double radius) => new(Vector3D.Zero, Vector3D.Zero, radius);

    /// <summary>For something that stays where it is: from every direction, it is as large as possible.</summary>
    public static Room Box(Vector3D from, Vector3D to) => new(0.5 * (from + to), 0.5 * (to - from), 0);
}

/// <summary>From where one looks at a picture in space.</summary>
public enum View
{
    /// <summary>From the upper left in front: one sees the front, the left side and the top.</summary>
    Slanted,

    /// <summary>Right is right, and up is up.</summary>
    Front,

    /// <summary>Forward is left, and up is up.</summary>
    Left,

    /// <summary>Right is right, and forward is up.</summary>
    Above,
}

/// <summary>
/// Space: arrows, lines, dots, rings, a cube with a letter F, sheets that one can see through, and right angles. The visitor turns it with the mouse, a
/// finger or the arrow keys. It appears in <c>&lt;div id="..." class="space"&gt;&lt;/div&gt;</c> in an experiment, with a <c>ViewButtons</c> for the
/// views. Everything has a name, and drawing something with the same name again replaces it. What is in front hides what is behind it, except
/// for names and rings: they always stand in front of everything.
/// </summary>
/// <remarks>
/// Create it in OnAfterRenderAsync and dispose it together with the component: browsers allow only about 16 such pictures at a time. It is
/// drawn at most once per frame, and only when something has changed. Without WebGL, <see cref="IsSupported"/> is false, there are words
/// instead of a picture, and all methods do nothing. Then switch off the controls and show <c>NoSpace</c>.
/// </remarks>
public sealed partial class Space : SpacePicture, IDisposable
{
    private readonly string _id;

    private Space(string id, bool isSupported)
        : base(id, isBeside: false)
    {
        (_id, IsSupported) = (id, isSupported);
        Beside = new SpacePicture(id, isBeside: true);
    }

    /// <summary>Whether this browser can show pictures in space.</summary>
    public bool IsSupported { get; }

    /// <summary>
    /// A second picture on the right of the first one, for example of a goal. It is always seen from the same direction. Draw something in it, and
    /// show it with <see cref="ShowBeside"/>.
    /// </summary>
    public SpacePicture Beside { get; }

    /// <summary>Loads the JavaScript, also three.js, and draws the empty space.</summary>
    /// <param name="navigation">The service that knows the base address of the app.</param>
    /// <param name="id">The id of the element.</param>
    /// <param name="options">What it shows.</param>
    public static async Task<Space> CreateAsync(NavigationManager navigation, string id, SpaceOptions options)
    {
        await JsModules.LoadAsync(navigation, "space");
        (Lang lang, Room room, string description, View view, Area? pane, Vector3D? direction) = options;
        Vector3D from = direction ?? DirectionOf(view);
        bool isSupported = Create(id, lang.Pick("3D picture", "3D-Bild"), description, NoWebGl(lang),
            [room.Middle.X, room.Middle.Y, room.Middle.Z, room.Half.X, room.Half.Y, room.Half.Z, room.Radius],
            pane is { } area ? [area.XMin, area.YMin, area.XMax, area.YMax] : [],
            [from.X, from.Y, from.Z]);
        return new Space(id, isSupported);
    }

    /// <summary>Shows the second picture.</summary>
    /// <param name="size">Its scale compared with that of the first one: 1 for two equally large ones.</param>
    /// <param name="reach">How much of the room has to fit into it, if it shows less than the first one.</param>
    public void ShowBeside(double size = 1, double reach = 1) => ShowBeside(_id, size, reach);

    /// <summary>Hides the second picture. What has been drawn in it is still there when it is shown again.</summary>
    public void HideBeside() => ShowBeside(_id, 0, 1);

    /// <summary>Writes something below each of the two pictures.</summary>
    public void SetCaptions(string first, string second) => SetCaptions(_id, first, second);

    /// <summary>Glides to a view, or shows it at once for visitors who prefer less motion.</summary>
    public void LookFrom(View view) => LookFrom(DirectionOf(view));

    /// <summary>Glides to any other direction.</summary>
    /// <param name="direction">Leads from the middle to the viewer. Its length does not matter.</param>
    public void LookFrom(Vector3D direction) => LookFrom(_id, direction.X, direction.Y, direction.Z);

    /// <summary>Says anew what there is to see, for people who cannot see it.</summary>
    public void Describe(string description) => Describe(_id, description);

    /// <summary>True if there is something on the canvas wherever something should be. For tests.</summary>
    public bool IsDrawn() => IsDrawn(_id);

    public void Dispose() => Dispose(_id);

    /// <summary>From the middle to the viewer. Slanted is from the left, because "Spin" and "Tip backwards" take the front of a cube to its left and its top.</summary>
    public static Vector3D DirectionOf(View view) => view switch
    {
        View.Slanted => new(-3, 3, -4),
        View.Front => new(0, 0, -1),
        View.Left => new(-1, 0, 0),
        View.Above => new(0, 1, 0),
        _ => throw new ArgumentOutOfRangeException(nameof(view)),
    };

    internal static string NoWebGl(Lang lang) => lang.Pick(
        "Your browser cannot show 3D pictures here. Try another browser, or switch on hardware acceleration in its settings.",
        "Dein Browser kann hier keine 3D-\u2060Bilder zeigen. Probiere einen anderen Browser oder schalte in den Einstellungen die Hardwarebeschleunigung ein.");

    [JSImport("create", "space")]
    private static partial bool Create(string id, string kind, string description, string noWebGlMessage,
        [JSMarshalAs<JSType.Array<JSType.Number>>] double[] room, [JSMarshalAs<JSType.Array<JSType.Number>>] double[] pane,
        [JSMarshalAs<JSType.Array<JSType.Number>>] double[] from);

    [JSImport("showBeside", "space")]
    private static partial void ShowBeside(string id, double size, double reach);

    [JSImport("setCaptions", "space")]
    private static partial void SetCaptions(string id, string first, string second);

    [JSImport("lookFrom", "space")]
    private static partial void LookFrom(string id, double x, double y, double z);

    [JSImport("describe", "space")]
    private static partial void Describe(string id, string description);

    [JSImport("isDrawn", "space")]
    private static partial bool IsDrawn(string id);

    [JSImport("dispose", "space")]
    private static partial void Dispose(string id);
}

/// <summary>What can be drawn in space, in a <see cref="Space"/> or in the picture <see cref="Space.Beside"/> it.</summary>
public partial class SpacePicture
{
    private readonly string _id;
    private readonly bool _isBeside;

    internal SpacePicture(string id, bool isBeside) => (_id, _isBeside) = (id, isBeside);

    /// <summary>Draws an arrow. Its point ends exactly at its place, and its line is equally thick at every scale.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where its point is.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">Its name. It looks for a place where it covers nothing. Whatever is drawn first chooses first.</param>
    /// <param name="isFaint">Thin and dashed, for something that only helps or that was there before.</param>
    public void DrawArrow(string name, Vector3D from, Vector3D to, Colour colour, string label = "", bool isFaint = false) =>
        UpdateArrow(_id, _isBeside, name, AsDoubles([from, to]), colour.CssVariable(), label, isFaint);

    /// <summary>Draws a thin line.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="from">Where it begins.</param>
    /// <param name="to">Where it ends. Its name stands there.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">Its name.</param>
    /// <param name="isFaint">Dashed, for something that only helps.</param>
    public void DrawLine(string name, Vector3D from, Vector3D to, Colour colour, string label = "", bool isFaint = false) =>
        UpdateLine(_id, _isBeside, name, AsDoubles([from, to]), colour.CssVariable(), label, isFaint);

    /// <summary>Draws a dot with a name beside it, or only the name.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Where it is.</param>
    /// <param name="colour">Its colour.</param>
    /// <param name="label">What stands beside it.</param>
    /// <param name="hasDot">False for the name alone.</param>
    public void DrawDot(string name, Vector3D place, Colour colour, string label = "", bool hasDot = true) =>
        UpdateDot(_id, _isBeside, name, place.X, place.Y, place.Z, colour.CssVariable(), label, hasDot);

    /// <summary>Draws many dots with colours of their own. They are one piece, so some hundred are no trouble.</summary>
    /// <param name="name">For replacing or removing them later.</param>
    /// <param name="places">Where they are.</param>
    /// <param name="colours">Red, green and blue from 0 to 1, as on a screen, for each of them.</param>
    public void DrawDots(string name, Span<Vector3D> places, Span<Vector3D> colours)
    {
        ArgumentOutOfRangeException.ThrowIfNotEqual(colours.Length, places.Length);
        UpdateDots(_id, _isBeside, name, AsDoubles(places), AsDoubles(colours));
    }

    /// <summary>Draws a ring around a place, for one of many dots. It is always in front, so other dots do not hide it.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="place">Its middle.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawRing(string name, Vector3D place, Colour colour) =>
        UpdateRing(_id, _isBeside, name, place.X, place.Y, place.Z, colour.CssVariable());

    /// <summary>Draws a cube around 0 with a letter F on its front, where a matrix takes it.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="matrix">The movement. At rest, the front looks at the viewer.</param>
    /// <param name="size">The length of its edges at rest.</param>
    public void DrawCube(string name, Matrix3D matrix, double size = 1) =>
        UpdateCube(_id, _isBeside, name, AsDoubles([matrix.First, matrix.Second, matrix.Third]), size);

    /// <summary>Draws a piece of a plane that one can see through: a parallelogram.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="corner">One of its corners.</param>
    /// <param name="first">Leads along its first side to the next corner.</param>
    /// <param name="second">Leads along its second side.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawSheet(string name, Vector3D corner, Vector3D first, Vector3D second, Colour colour) =>
        UpdateSheet(_id, _isBeside, name, AsDoubles([corner, first, second]), colour.CssVariable());

    /// <summary>Draws the sign for a right angle. It has the same size at every scale.</summary>
    /// <param name="name">For replacing or removing it later.</param>
    /// <param name="corner">The corner of the angle.</param>
    /// <param name="first">One of the two directions. Its length does not matter, but without a length there is no angle.</param>
    /// <param name="second">The other one. Nobody tests whether the angle really is a right one.</param>
    /// <param name="colour">Its colour.</param>
    public void DrawRightAngle(string name, Vector3D corner, Vector3D first, Vector3D second, Colour colour = Colour.ChalkSoft) =>
        UpdateRightAngle(_id, _isBeside, name, AsDoubles([corner, first, second]), colour.CssVariable());

    /// <summary>Removes what has been drawn with this name, if there is something.</summary>
    public void Remove(string name) => Remove(_id, _isBeside, name);

    // An arrow is nothing but three doubles, so nothing has to be copied.
    private static Span<double> AsDoubles(Span<Vector3D> places) => MemoryMarshal.Cast<Vector3D, double>(places);

    [JSImport("updateArrow", "space")]
    private static partial void UpdateArrow(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points,
        string colour, string label, bool isFaint);

    [JSImport("updateLine", "space")]
    private static partial void UpdateLine(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points,
        string colour, string label, bool isFaint);

    [JSImport("updateDot", "space")]
    private static partial void UpdateDot(string id, bool isBeside, string name, double x, double y, double z, string colour, string label, bool hasDot);

    [JSImport("updateDots", "space")]
    private static partial void UpdateDots(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points,
        [JSMarshalAs<JSType.MemoryView>] Span<double> colours);

    [JSImport("updateRing", "space")]
    private static partial void UpdateRing(string id, bool isBeside, string name, double x, double y, double z, string colour);

    [JSImport("updateCube", "space")]
    private static partial void UpdateCube(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> columns, double size);

    [JSImport("updateSheet", "space")]
    private static partial void UpdateSheet(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points, string colour);

    [JSImport("updateRightAngle", "space")]
    private static partial void UpdateRightAngle(string id, bool isBeside, string name, [JSMarshalAs<JSType.MemoryView>] Span<double> points, string colour);

    [JSImport("remove", "space")]
    private static partial void Remove(string id, bool isBeside, string name);
}
