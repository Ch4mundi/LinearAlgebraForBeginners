using System.Runtime.InteropServices;

namespace LinearAlgebra.Core.Tests;

public class Vector2DTests
{
    [TestCase(0, 3, 0)]
    [TestCase(90, 0, 3)]
    [TestCase(180, -3, 0)]
    [TestCase(270, 0, -3)]
    [TestCase(-90, 0, -3)]
    [TestCase(450, 0, 3)]
    public void QuarterTurnsAreExact(double degrees, double x, double y) =>
        Assert.That(Vector2D.At(degrees, 3), Is.EqualTo(new Vector2D(x, y)));

    [Test]
    public void LengthAndDirectionComeBack()
    {
        for (int degrees = 0; degrees < 360; degrees++)
        {
            Vector2D arrow = Vector2D.At(degrees, 2.5);

            Assert.That(arrow.Length, Is.EqualTo(2.5).Within(1e-12), $"{degrees}°");
            Assert.That(arrow.Direction, Is.EqualTo(degrees).Within(1e-10), $"{degrees}°");
        }
    }

    [TestCase(1, 0.0)]
    [TestCase(1, -0.0)]
    [TestCase(1, -1e-20)]
    public void StraightToTheRightIsZeroDegrees(double x, double y)
    {
        double? direction = new Vector2D(x, y).Direction;

        Assert.That(direction, Is.EqualTo(0));
        Assert.That(double.IsNegative(direction!.Value), Is.False, "-0");
    }

    [Test]
    public void OnlyTheArrowWithoutLengthHasNoDirection()
    {
        Assert.That(Vector2D.Zero.Direction, Is.Null);
        Assert.That(new Vector2D(1e-300, 0).Direction, Is.EqualTo(0));
    }

    [Test]
    public void AddingIsWalkingOneAfterTheOther()
    {
        var a = new Vector2D(3, 1);
        var b = new Vector2D(-1, 2);

        Assert.That(a + b, Is.EqualTo(new Vector2D(2, 3)));
        Assert.That(b + a, Is.EqualTo(a + b));
        Assert.That(a - b, Is.EqualTo(new Vector2D(4, -1)));
        Assert.That(a + -a, Is.EqualTo(Vector2D.Zero));
        Assert.That(-2 * a, Is.EqualTo(new Vector2D(-6, -2)));
    }

    [Test]
    public void ShadowAndRestStandAtARightAngle()
    {
        var a = new Vector2D(3, 4);
        var line = new Vector2D(2, 0);

        Assert.That(a.ShadowOn(line), Is.EqualTo(new Vector2D(3, 0)));
        Assert.That(a.Dot(line), Is.EqualTo(6), "shadow of length 3, times length 2");

        for (int degrees = 0; degrees < 360; degrees += 7)
        {
            Vector2D other = Vector2D.At(degrees, 1.7);
            Vector2D shadow = a.ShadowOn(other)!.Value;

            Assert.That((a - shadow).Dot(other), Is.EqualTo(0).Within(1e-12), $"{degrees}°");
            Assert.That(shadow.X * other.Y - shadow.Y * other.X, Is.EqualTo(0).Within(1e-12), $"{degrees}°: on the line");
            Assert.That(Math.Abs(a.Dot(other)), Is.EqualTo(shadow.Length * other.Length).Within(1e-12), $"{degrees}°");
        }
    }

    [Test]
    public void ThereIsNoShadowOnNothing() => Assert.That(new Vector2D(1, 2).ShadowOn(Vector2D.Zero), Is.Null);

    // The drawings read arrays of arrows as x, y, x, y ...
    [Test]
    public void AnArrayOfArrowsIsAnArrayOfDoubles()
    {
        Vector2D[] arrows = [new(1, 2), new(3, 4)];

        Assert.That(MemoryMarshal.Cast<Vector2D, double>(arrows).ToArray(), Is.EqualTo(new double[] { 1, 2, 3, 4 }));
    }
}
