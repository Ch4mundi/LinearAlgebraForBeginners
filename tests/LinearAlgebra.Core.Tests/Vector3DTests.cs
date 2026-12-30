using System.Runtime.InteropServices;

namespace LinearAlgebra.Core.Tests;

/// <summary>The rules of <see cref="Vector2D"/>, for three numbers.</summary>
public class Vector3DTests
{
    [Test]
    public void TheLengthIsExactForWholeNumbers()
    {
        Assert.That(new Vector3D(2, 3, 6).Length, Is.EqualTo(7));
        Assert.That(new Vector3D(-2, 6, -3).Length, Is.EqualTo(7));
        Assert.That(new Vector3D(0, 0, -5).Length, Is.EqualTo(5));
        Assert.That(Vector3D.Zero.Length, Is.EqualTo(0));
    }

    [Test]
    public void AddingIsWalkingOneAfterTheOther()
    {
        var a = new Vector3D(3, 1, -2);
        var b = new Vector3D(-1, 2, 5);

        Assert.That(a + b, Is.EqualTo(new Vector3D(2, 3, 3)));
        Assert.That(b + a, Is.EqualTo(a + b));
        Assert.That(a - b, Is.EqualTo(new Vector3D(4, -1, -7)));
        Assert.That(a + -a, Is.EqualTo(Vector3D.Zero));
        Assert.That(-2 * a, Is.EqualTo(new Vector3D(-6, -2, 4)));
    }

    // Numbers are written on the page, and "-0" would be wrong there. Equality does not find it, because -0 = 0.
    [Test]
    public void NoNumberIsEverMinusZero()
    {
        var arrow = new Vector3D(0, 2, -3);
        Vector3D[] all =
        [
            -arrow, -1 * arrow, 0 * arrow, -Vector3D.Zero, arrow - arrow, arrow + -arrow, -1 * Vector3D.Zero, new Vector3D(-1, 0, 0).ShadowOn(new Vector3D(0, 1, 0))!.Value,
        ];

        Assert.That(all.SelectMany(one => new[] { one.X, one.Y, one.Z }).Where(number => number == 0 && double.IsNegative(number)), Is.Empty);
        Assert.That(double.IsNegative(new Vector3D(-1, 0, 0).Dot(new Vector3D(0, 1, 0))), Is.False);
        Assert.That(double.IsNegative(new Vector3D(-1, -1, -1).Dot(Vector3D.Zero)), Is.False);
    }

    // For (1.5, 2, 5.5) and the arrows of chapter 11, worked out by hand.
    [Test]
    public void TheDotProductAddsThreeProducts()
    {
        var goal = new Vector3D(1.5, 2, 5.5);

        Assert.That(goal.Dot(new Vector3D(0, 1, 2)), Is.EqualTo(13));
        Assert.That(goal.Dot(new Vector3D(1, 1, 1)), Is.EqualTo(9));
        Assert.That(new Vector3D(0.5, -1, 0.5).Dot(new Vector3D(0, 1, 2)), Is.EqualTo(0), "a right angle");
    }

    [Test]
    public void ShadowAndRestStandAtARightAngle()
    {
        var a = new Vector3D(3, 4, 5);
        Assert.That(a.ShadowOn(new Vector3D(0, 0, -2)), Is.EqualTo(new Vector3D(0, 0, 5)));

        var random = new Random(1);
        for (int i = 0; i < 1000; i++)
        {
            var other = new Vector3D(random.NextDouble() - 0.5, random.NextDouble() - 0.5, random.NextDouble() - 0.5);
            Vector3D shadow = a.ShadowOn(other)!.Value;

            Assert.That((a - shadow).Dot(other), Is.EqualTo(0).Within(1e-12), $"{other}");
            Assert.That(Math.Abs(shadow.Dot(other)), Is.EqualTo(shadow.Length * other.Length).Within(1e-12), $"{other}: on the line");
            Assert.That(Math.Abs(a.Dot(other)), Is.EqualTo(shadow.Length * other.Length).Within(1e-12), $"{other}");
        }
    }

    [Test]
    public void ThereIsNoShadowOnNothing() => Assert.That(new Vector3D(1, 2, 3).ShadowOn(Vector3D.Zero), Is.Null);

    // The drawings read arrays of arrows as x, y, z, x, y, z ...
    [Test]
    public void AnArrayOfArrowsIsAnArrayOfDoubles()
    {
        Vector3D[] arrows = [new(1, 2, 3), new(4, 5, 6)];

        Assert.That(MemoryMarshal.Cast<Vector3D, double>(arrows).ToArray(), Is.EqualTo(new double[] { 1, 2, 3, 4, 5, 6 }));
    }
}
