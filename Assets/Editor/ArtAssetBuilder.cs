using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// 生成占位 sprite 资产（Block / Circle），供场景里的实体对象引用。
/// 这样实体外观可以在 Inspector 里直接换图 / 改色 / 改大小，而不是运行时才生成。
/// </summary>
public static class ArtAssetBuilder
{
    const string Dir = "Assets/Art/Sprites";

    public static Sprite Block { get; private set; }
    public static Sprite Circle { get; private set; }

    [MenuItem("Lian/0. 生成占位贴图资产")]
    public static void BuildAssets()
    {
        EnsureFolder();
        Block = MakeSquare("Block", 16, new Color(0.92f, 0.92f, 0.92f, 1f), new Color(0.35f, 0.35f, 0.38f, 1f));
        Circle = MakeCircle("Circle", 12, Color.white);
        AssetDatabase.SaveAssets();
        Debug.Log("[Lian] 占位贴图已生成: " + Dir);
    }

    /// <summary>加载（必要时生成）并返回两个 sprite，供场景构建脚本使用。</summary>
    public static void Ensure()
    {
        if (Block == null) Block = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/Block.png");
        if (Circle == null) Circle = AssetDatabase.LoadAssetAtPath<Sprite>(Dir + "/Circle.png");
        if (Block == null || Circle == null) BuildAssets();
    }

    static void EnsureFolder()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Art")) AssetDatabase.CreateFolder("Assets", "Art");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Art", "Sprites");
    }

    static Sprite Import(string name, Color32[] pixels, int size)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();

        string path = Dir + "/" + name + ".png";
        File.WriteAllBytes(path, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport);
        var imp = (TextureImporter)AssetImporter.GetAtPath(path);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spritePixelsPerUnit = 16f;
        imp.filterMode = FilterMode.Point;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }

    static Sprite MakeSquare(string name, int size, Color fill, Color border)
    {
        var px = new Color32[size * size];
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                bool edge = x == 0 || y == 0 || x == size - 1 || y == size - 1;
                px[y * size + x] = edge ? (Color32)border : (Color32)fill;
            }
        return Import(name, px, size);
    }

    static Sprite MakeCircle(string name, int size, Color fill)
    {
        var px = new Color32[size * size];
        float c = (size - 1) * 0.5f;
        float r = size * 0.5f - 0.5f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x - c, dy = y - c;
                bool inside = dx * dx + dy * dy <= r * r;
                var col = fill;
                if (!inside) col.a = 0f;
                else
                {
                    // 边缘一像素压暗，避免糊成一团
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / r;
                    if (d > 0.78f) col *= 0.78f;
                }
                px[y * size + x] = col;
            }
        return Import(name, px, size);
    }
}
