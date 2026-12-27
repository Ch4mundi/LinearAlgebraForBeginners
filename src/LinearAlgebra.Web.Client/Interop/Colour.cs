namespace LinearAlgebra.Web.Client.Interop;

/// <summary>The colours on the board. The same thing has the same colour in all drawings and controls, through the whole course.</summary>
public enum Colour
{
    /// <summary>Yellow, for the first unit arrow and the first column of a matrix.</summary>
    First,

    /// <summary>Red, for the second unit arrow and the second column of a matrix.</summary>
    Second,

    /// <summary>Turquoise, for what comes out.</summary>
    Result,

    /// <summary>White, for the arrow of the visitor, and for figures that move along with the plane.</summary>
    Chalk,

    /// <summary>Grey, for helping lines and their names.</summary>
    ChalkSoft,
}

public static class ColourExtensions
{
    /// <summary>The name of the colour in app.css.</summary>
    public static string CssVariable(this Colour colour) => colour switch
    {
        Colour.First => "--first",
        Colour.Second => "--second",
        Colour.Result => "--result",
        Colour.Chalk => "--chalk",
        Colour.ChalkSoft => "--chalk-soft",
        _ => throw new ArgumentOutOfRangeException(nameof(colour)),
    };
}
