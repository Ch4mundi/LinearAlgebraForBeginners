using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>
/// Moves something on the page, for example turns an arrow. It only says how far the movement has come; whoever uses it decides what
/// that means. Visitors who prefer less motion see the end at once.
/// </summary>
/// <remarks>
/// Create it in OnAfterRenderAsync and dispose it together with the component. Change your numbers first and let the movement only
/// draw the way there: then nothing is wrong if the visitor presses the next button before it has ended.
/// </remarks>
public sealed partial class Motion : IDisposable
{
    // Those that move now. All of them have to end when the page disappears.
    private static readonly HashSet<Motion> s_running = [];

    private static bool s_isLoaded;
    private static int s_count;

    private readonly int _id = ++s_count;
    private Action<double>? _move;
    private double _milliseconds;
    private bool _isEven;

    private Motion()
    {
    }

    public bool IsRunning => _move is not null;

    /// <summary>Loads the JavaScript.</summary>
    public static async Task<Motion> CreateAsync(NavigationManager navigation)
    {
        await JsModules.LoadAsync(navigation, "motion");
        if (!s_isLoaded)
        {
            s_isLoaded = true;
            Watch(() => s_running.ToList().ForEach(motion => motion.Finish()));
        }

        return new Motion();
    }

    /// <summary>Begins a movement. An earlier one that has not ended yet is given up where it is.</summary>
    /// <param name="seconds">How long it takes.</param>
    /// <param name="move">Called once per frame with the share of the way, from 0 to exactly 1. Always called with 1 at the end.</param>
    /// <param name="isEven">
    /// Gives the share of the time instead. For a movement of several parts: each of them can start and end gently then, with <see cref="Course"/>.
    /// </param>
    public void Run(double seconds, Action<double> move, bool isEven = false)
    {
        Stop();
        if (seconds <= 0 || IsUnwanted())
        {
            move(1);
            return;
        }

        (_move, _milliseconds, _isEven) = (move, seconds * 1000, isEven);
        s_running.Add(this);
        Start(_id, Pass);
    }

    /// <summary>Goes to the end at once. Does nothing if nothing is moving.</summary>
    public void Finish()
    {
        Action<double>? move = _move;
        Stop();
        move?.Invoke(1);
    }

    /// <summary>Gives the movement up where it is.</summary>
    public void Stop()
    {
        if (_move is not null)
        {
            _move = null;
            s_running.Remove(this);
            Stop(_id);
        }
    }

    public void Dispose() => Stop();

    /// <summary>How far a movement has come: it starts and ends gently, like everything that has a weight.</summary>
    /// <param name="time">The share of the time that has passed. Less than 0 counts as 0, more than 1 as 1.</param>
    public static double Course(double time)
    {
        double share = Math.Clamp(time, 0, 1);
        return share * share * (3 - 2 * share);
    }

    private void Pass(double milliseconds)
    {
        if (milliseconds >= _milliseconds)
        {
            Finish();
        }
        else
        {
            double time = milliseconds / _milliseconds;
            _move?.Invoke(_isEven ? time : Course(time));
        }
    }

    [JSImport("start", "motion")]
    private static partial void Start(int id, [JSMarshalAs<JSType.Function<JSType.Number>>] Action<double> pass);

    [JSImport("stop", "motion")]
    private static partial void Stop(int id);

    [JSImport("isUnwanted", "motion")]
    private static partial bool IsUnwanted();

    [JSImport("watch", "motion")]
    private static partial void Watch([JSMarshalAs<JSType.Function>] Action hide);
}
