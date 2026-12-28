using System.Runtime.InteropServices.JavaScript;
using Microsoft.AspNetCore.Components;

namespace LinearAlgebra.Web.Client.Interop;

/// <summary>
/// Gives the browser a turn in the middle of a long calculation. While C# calculates, the browser can neither draw nor react.
/// </summary>
public static partial class Turn
{
    // Whoever waits for a message. The first one goes on with the first message.
    private static readonly Queue<TaskCompletionSource> s_waiting = [];

    private static bool s_isLoaded;

    /// <summary>
    /// Call this in OnAfterRenderAsync of a component whose work should also go on in a hidden tab. Without it, <see cref="GiveAsync"/>
    /// works as well, but a hidden tab gets on by only one portion per second.
    /// </summary>
    public static async Task LoadAsync(NavigationManager navigation)
    {
        await JsModules.LoadAsync(navigation, "turn");
        if (!s_isLoaded)
        {
            Listen(() => s_waiting.Dequeue().SetResult());
            s_isLoaded = true;
        }
    }

    /// <summary>Waits until the browser has had its turn.</summary>
    /// <exception cref="OperationCanceledException">The calculation has been stopped.</exception>
    public static async Task GiveAsync(CancellationToken stop)
    {
        if (!s_isLoaded || !IsHidden())
        {
            await Task.Delay(1, stop);
            return;
        }

        // JavaScript could also return a promise, but then .NET would go on with the help of a timer, and be just as slow.
        stop.ThrowIfCancellationRequested();
        var message = new TaskCompletionSource();
        s_waiting.Enqueue(message);
        Send();
        await message.Task;
        stop.ThrowIfCancellationRequested();
    }

    [JSImport("listen", "turn")]
    private static partial void Listen([JSMarshalAs<JSType.Function>] Action goOn);

    [JSImport("send", "turn")]
    private static partial void Send();

    [JSImport("isHidden", "turn")]
    private static partial bool IsHidden();
}
