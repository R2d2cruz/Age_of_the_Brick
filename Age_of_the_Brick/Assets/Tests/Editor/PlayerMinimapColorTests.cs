using NUnit.Framework;
using UnityEngine;

public class PlayerMinimapColorTests
{
    [Test]
    public void FromMaterial_Null_ReturnsFallback()
    {
        var fb = new Color(0.2f, 0.45f, 1f, 1f);
        Assert.AreEqual(fb, PlayerMinimapColor.FromMaterial(null, fb));
    }

    [Test]
    public void FromMaterial_UsesMaterialColor_WhenNoBaseColorProperty()
    {
        var mat = new Material(Shader.Find("Sprites/Default"));
        mat.color = Color.magenta;
        Color c = PlayerMinimapColor.FromMaterial(mat, Color.black);
        Assert.AreEqual(Color.magenta.r, c.r, 0.01f);
        Assert.AreEqual(Color.magenta.g, c.g, 0.01f);
        Assert.AreEqual(Color.magenta.b, c.b, 0.01f);
        Object.DestroyImmediate(mat);
    }
}