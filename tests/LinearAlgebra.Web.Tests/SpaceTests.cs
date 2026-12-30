using System.Security.Cryptography;
using System.Text.RegularExpressions;
using LinearAlgebra.Core;
using LinearAlgebra.Web.Client.Interop;

namespace LinearAlgebra.Web.Tests;

/// <summary>What can be said about pictures in space without a browser. Whether things are where they belong is tried by tools/try/space-stage.mjs.</summary>
public class SpaceTests
{
    private static string Scripts => Path.GetDirectoryName(Repository.Find("src", "LinearAlgebra.Web", "wwwroot", "js", "space.js"))!;

    // Whoever builds another bundle with tools/three changes this number, and knows then that every picture in space has to be looked at again.
    [Test]
    public void ThreeJsIsTheBundleThatWasTested()
    {
        byte[] bundle = File.ReadAllBytes(Path.Combine(Scripts, "three.bundle.js"));

        Assert.That(Convert.ToHexStringLower(SHA256.HashData(bundle)), Is.EqualTo("c8a2ab6be0e0edecd6ea6437931dc653cfe6f0e778db30c4b971ea5af2493161"));
    }

    [Test]
    public void TheLicenceOfThreeJsLiesBesideIt() =>
        Assert.That(File.ReadAllText(Path.Combine(Scripts, "three.LICENSE.txt")), Does.StartWith("The MIT License").And.Contain("three.js authors"));

    // We count forward, away from the viewer, and three.js counts towards them. If a second place knew about it, one of them would be forgotten some day.
    [Test]
    public void TheSignIsChangedInOnePlace()
    {
        string[] own = [.. Directory.GetFiles(Scripts, "*.js").Where(file => !file.EndsWith("three.bundle.js", StringComparison.Ordinal)).Select(File.ReadAllText)];

        Assert.That(own.Sum(script => Regex.Count(script, @"scale\.z = -1;")), Is.EqualTo(1));
        Assert.That(own.Sum(script => Regex.Count(script, @"-\s?\w*\.z\b|-z\b|\.z \* -1")), Is.Zero);
    }

    [Test]
    public void ARoomLiesAroundItsMiddle()
    {
        Assert.That(Room.Ball(2), Is.EqualTo(new Room(new(0, 0, 0), new(0, 0, 0), 2)));
        Assert.That(Room.Box(new(-1, 0, 2), new(3, 1, 8)), Is.EqualTo(new Room(new(1, 0.5, 5), new(2, 0.5, 3), 0)));
    }

    [Test]
    public void EveryViewHasADirectionOfItsOwn()
    {
        Vector3D[] all = [.. Enum.GetValues<View>().Select(Space.DirectionOf)];

        Assert.That(all, Is.Unique);
        Assert.That(all.Take(1), Has.All.Matches<Vector3D>(from => from.X < 0 && from.Y > 0 && from.Z < 0), "slanted is from the left, from above, and in front");
    }
}
