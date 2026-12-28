using System.Net;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.HtmlRendering.Infrastructure;
using Microsoft.AspNetCore.Components.RenderTree;
using Microsoft.AspNetCore.Components.Web.HtmlRendering;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace LinearAlgebra.Web.Tests;

/// <summary>Shows a component without a browser, and sends events to its elements. JavaScript does not run here.</summary>
#pragma warning disable BL0006 // Frames may change with a new version of .NET. Then these tests stop, and nothing else.
public sealed class LiveRenderer : StaticHtmlRenderer
{
    private const int Root = 0; // the number that the first component gets

    private HtmlRootComponent _root;

    private LiveRenderer(IServiceProvider services) : base(services, NullLoggerFactory.Instance)
    {
    }

    public static async Task<LiveRenderer> ShowAsync<T>(Dictionary<string, object?> parameters) where T : IComponent
    {
        var renderer = new LiveRenderer(new ServiceCollection().BuildServiceProvider());
        await renderer.Dispatcher.InvokeAsync(async () =>
        {
            renderer._root = renderer.BeginRenderingComponent(typeof(T), ParameterView.FromDictionary(parameters));
            await renderer._root.QuiescenceTask;
        });
        return renderer;
    }

    public Task<string> HtmlAsync() => Dispatcher.InvokeAsync(() => WebUtility.HtmlDecode(_root.ToHtmlString()));

    /// <summary>Sends an event such as "oninput" to the element with this aria-label.</summary>
    public Task SendAsync(string label, string name, EventArgs args) => Dispatcher.InvokeAsync(() =>
        DispatchEventAsync(Find(Root, label, name) ?? throw new ArgumentException($"\"{label}\" does not listen to {name}"), null, args));

    // An element is a frame, followed by its attributes. Components have frames of their own.
    private ulong? Find(int component, string label, string name)
    {
        ArrayRange<RenderTreeFrame> frames = GetCurrentRenderTreeFrames(component);
        for (int i = 0; i < frames.Count; i++)
        {
            RenderTreeFrame frame = frames.Array[i];
            if (frame.FrameType == RenderTreeFrameType.Component && Find(frame.ComponentId, label, name) is { } inside)
            {
                return inside;
            }

            if (frame.FrameType == RenderTreeFrameType.Element)
            {
                RenderTreeFrame[] attributes = [.. frames.Array.Take(frames.Count).Skip(i + 1).TakeWhile(next => next.FrameType == RenderTreeFrameType.Attribute)];
                if (attributes.Any(attribute => attribute.AttributeName == "aria-label" && Equals(attribute.AttributeValue, label)))
                {
                    return attributes.Where(attribute => attribute.AttributeName == name).Select(attribute => (ulong?)attribute.AttributeEventHandlerId).FirstOrDefault();
                }
            }
        }

        return null;
    }
}
#pragma warning restore BL0006
