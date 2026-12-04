using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 全部占位美术的唯一出口：运行时程序化生成贴图与 Sprite，不依赖任何美术资源。
/// 后续要换正式美术时，只需替换本类返回的 Sprite。
/// </summary>
public static class PlaceholderArt
{
    static Sprite _white;
    static Sprite _square;
    static Sprite _circle;
    static Sprite _diamond;
    static readonly Dictionary<Color, Sprite> _solidCache = new Dictionary<Color, Sprite>();

    /// <summary>1 世界单位 = 16 像素。</summary>
    public const float PPU = 16f;

    public static Sprite White
    {
        get
        {
            if (_white == null) _white = MakeTex(4, 4, Color.white, PPU);
            return _white;
        }
    }

    public static Sprite Square
    {
        get
        {
            if (_square == null) _square = MakeBordered(16, 16, Color.white, new Color(0f, 0f, 0f, 0.55f), 1, PPU);
            return _square;
        }
    }

    public static Sprite Circle
    {
        get
        {
            if (_circle == null) _circle = MakeCircle(12, PPU);
            return _circle;
        }
    }

    public static Sprite Diamond
    {
        get
        {
            if (_diamond == null) _diamond = MakeDiamond(12, PPU);
            return _diamond;
        }
    }

    /// <summary>纯色圆角方块（UI 用）。</summary>
    public static Sprite Solid(Color c)
    {
        if (_solidCache.TryGetValue(c, out var s) && s != null) return s;
        s = MakeTex(8, 8, c, PPU);
        _solidCache[c] = s;
        return s;
    }

    public static Sprite MakeTex(int w, int h, Color c, float ppu)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
        var px = new Color32[w * h];
        var c32 = (Color32)c;
        for (int i = 0; i < px.Length; i++) px[i] = c32;
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    public static Sprite MakeBordered(int w, int h, Color fill, Color border, int t, float ppu)
    {
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
        var px = new Color32[w * h];
        var f = (Color32)fill;
        var b = (Color32)border;
        for (int y = 0; y < h; y++)
        {
            for (int x = 0; x < w; x++)
            {
                bool edge = x < t || y < t || x >= w - t || y >= h - t;
                px[y * w + x] = edge ? b : f;
            }
        }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    public static Sprite MakeCircle(int size, float ppu)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
        var px = new Color32[size * size];
        float r = size * 0.5f;
        var white = (Color32)Color.white;
        var clear = new Color32(255, 255, 255, 0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = x + 0.5f - r, dy = y + 0.5f - r;
                px[y * size + x] = (dx * dx + dy * dy) <= r * r ? white : clear;
            }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    public static Sprite MakeDiamond(int size, float ppu)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false)
        {
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
            hideFlags = HideFlags.DontSave,
        };
        var px = new Color32[size * size];
        float r = size * 0.5f;
        var white = (Color32)Color.white;
        var clear = new Color32(255, 255, 255, 0);
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Abs(x + 0.5f - r), dy = Mathf.Abs(y + 0.5f - r);
                px[y * size + x] = (dx + dy) <= r ? white : clear;
            }
        tex.SetPixels32(px);
        tex.Apply(false, false);
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), ppu, 0, SpriteMeshType.FullRect);
    }

    // ---------- 调色板 ----------
    public static readonly Color Bg = new Color32(0x0A, 0x0A, 0x10, 0xFF);
    public static readonly Color FloorCity = new Color32(0x1C, 0x1C, 0x26, 0xFF);
    public static readonly Color WallCity = new Color32(0x3E, 0x2C, 0x2C, 0xFF);
    public static readonly Color Bridge = new Color32(0x28, 0x3A, 0x4C, 0xFF);
    public static readonly Color Gate = new Color32(0x6A, 0x5A, 0x2A, 0xFF);
    public static readonly Color GateDone = new Color32(0x2A, 0x2A, 0x2A, 0xFF);
    public static readonly Color FloorDg = new Color32(0x16, 0x12, 0x1C, 0xFF);
    public static readonly Color WallDg = new Color32(0x2E, 0x22, 0x36, 0xFF);
    public static readonly Color Exit = new Color32(0x7F, 0xFF, 0x9F, 0xFF);
    public static readonly Color Clue = new Color32(0xFF, 0xE0, 0x8A, 0xFF);
    public static readonly Color Npc = new Color32(0xFF, 0xB8, 0x6B, 0xFF);

    public static readonly Color Player = new Color32(0x8F, 0xFF, 0xFF, 0xFF);
    public static readonly Color Blank = new Color32(0xC8, 0xC8, 0xC8, 0xFF);
    public static readonly Color Rage = new Color32(0xFF, 0x5A, 0x5A, 0xFF);
    public static readonly Color Sorrow = new Color32(0x5A, 0x9B, 0xFF, 0xFF);
    public static readonly Color Fear = new Color32(0xB4, 0x6B, 0xFF, 0xFF);
    public static readonly Color Forget = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
    public static readonly Color Sane = new Color32(0x9E, 0xD8, 0xC8, 0xFF);
    public static readonly Color Proj = Color.white;

    public static Color DollColor(int kind)
    {
        switch (kind)
        {
            case LianNative.DK_RAGE: return Rage;
            case LianNative.DK_SORROW: return Sorrow;
            case LianNative.DK_FEAR: return Fear;
            case LianNative.DK_FORGET: return Forget;
            default: return Blank;
        }
    }

    public static string DollName(int kind)
    {
        switch (kind)
        {
            case LianNative.DK_RAGE: return "怒";
            case LianNative.DK_SORROW: return "哀";
            case LianNative.DK_FEAR: return "惧";
            case LianNative.DK_FORGET: return "遗忘";
            default: return "空白";
        }
    }
}
