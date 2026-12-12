using NUnit.Framework;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Covers <see cref="PlayerColorPaletteSO"/> and the shipped palette wiring
/// (lobby and <see cref="PlayerManager"/> must share the same asset).
/// </summary>
public class PlayerColorMaterialTests
{
    const string PalettePath = "Assets/Data/Match/PlayerColorPalette.asset";
    const string MatchSystemsPath = "Assets/Prefabs/Match/MatchSystems.prefab";
    static readonly string[] ExpectedMaterialNames =
    {
        "BluePlayer", "RedPlayer", "GreenPlayer", "YellowPlayer",
        "CyanPlayer", "MagentaPlayer", "OrangePlayer", "WhitePlayer"
    };

    PlayerColorPaletteSO MakePalette(params (string name, Material mat)[] items)
    {
        var palette = ScriptableObject.CreateInstance<PlayerColorPaletteSO>();
        _created.Add(palette);
        var so = new SerializedObject(palette);
        SerializedProperty list = so.FindProperty("entries");
        list.arraySize = items.Length;
        for (int i = 0; i < items.Length; i++)
        {
            SerializedProperty e = list.GetArrayElementAtIndex(i);
            e.FindPropertyRelative("displayName").stringValue = items[i].name;
            e.FindPropertyRelative("material").objectReferenceValue = items[i].mat;
        }
        so.ApplyModifiedPropertiesWithoutUndo();
        return palette;
    }

    Material MakeMaterial(Color color)
    {
        var mat = new Material(Shader.Find("Sprites/Default")) { color = color };
        _created.Add(mat);
        return mat;
    }

    readonly System.Collections.Generic.List<Object> _created = new System.Collections.Generic.List<Object>();

    [TearDown]
    public void TearDown()
    {
        foreach (Object o in _created)
            Object.DestroyImmediate(o);
        _created.Clear();
    }

    [Test]
    public void GetMaterial_OutOfRange_ReturnsNull()
    {
        PlayerColorPaletteSO palette = MakePalette(("A", MakeMaterial(Color.red)));
        Assert.IsNull(palette.GetMaterial(-1));
        Assert.IsNull(palette.GetMaterial(1));
    }

    [Test]
    public void GetColor_DerivesFromMaterial_AndFallsBackWhenMissing()
    {
        PlayerColorPaletteSO palette = MakePalette(("A", MakeMaterial(Color.green)), ("B", null));
        Color derived = palette.GetColor(0, Color.black);
        Assert.AreEqual(Color.green.g, derived.g, 0.01f);
        Assert.AreEqual(Color.green.r, derived.r, 0.01f);
        Assert.AreEqual(Color.black, palette.GetColor(1, Color.black));
        Assert.AreEqual(Color.black, palette.GetColor(9, Color.black));
    }

    [Test]
    public void GetDisplayName_UsesLabelOrGenericFallback()
    {
        PlayerColorPaletteSO palette = MakePalette(("Blue", null), ("", null));
        Assert.AreEqual("Blue", palette.GetDisplayName(0));
        Assert.AreEqual("Color 2", palette.GetDisplayName(1));
    }

    [Test]
    public void ShippedPalette_HasEightEntriesInExpectedOrder_AndNeutral()
    {
        var palette = AssetDatabase.LoadAssetAtPath<PlayerColorPaletteSO>(PalettePath);
        Assert.IsNotNull(palette, "PlayerColorPalette asset missing.");
        Assert.GreaterOrEqual(palette.Count, MapPresetPlayerLimits.MaxPlayers);

        for (int i = 0; i < ExpectedMaterialNames.Length; i++)
        {
            Assert.IsNotNull(palette.GetMaterial(i), $"Material {i} is null.");
            Assert.AreEqual(ExpectedMaterialNames[i], palette.GetMaterial(i).name, $"colorIndex {i}");
        }

        Assert.IsNotNull(palette.NeutralMaterial, "Neutral material missing.");
    }

    [Test]
    public void MatchSystems_PlayerManager_UsesShippedPalette()
    {
        var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(MatchSystemsPath);
        Assert.IsNotNull(prefab, "MatchSystems prefab missing.");
        var manager = prefab.GetComponentInChildren<PlayerManager>(true);
        Assert.IsNotNull(manager, "PlayerManager missing in MatchSystems.");

        var palette = AssetDatabase.LoadAssetAtPath<PlayerColorPaletteSO>(PalettePath);
        Assert.AreSame(palette, manager.ColorPalette);
    }
}
