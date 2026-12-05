using System;
using System.Runtime.InteropServices;
using System.Text;

/// <summary>
/// 《殓》Native 逻辑层桥接。
/// C 侧实现见 Native/lian.c；结构体字段顺序必须与其 LianSnapshot 严格一致。
/// </summary>
public static class LianNative
{
    const string DLL = "lian64d";

    public const int MAP_W = 46;
    public const int MAP_H = 22;
    public const int AR_W = 40;
    public const int AR_H = 16;
    public const int MAX_DOLLS = 10;
    public const int MAX_PROJ = 32;
    public const int DIALOG_MAX_LINES = 14;
    public const int DIALOG_LINE_LEN = 256;

    public const int GS_TITLE = 0;
    public const int GS_CITY = 1;
    public const int GS_DUNGEON = 2;
    public const int GS_ENDING = 3;
    public const int GS_QUIT = 4;

    public const int ST_IDLE = 0;
    public const int ST_LIGHT = 1;
    public const int ST_HEAVY = 2;
    public const int ST_DODGE = 3;
    public const int ST_PARRY = 4;
    public const int ST_STAGGER = 5;

    public const int DK_BLANK = 0;
    public const int DK_RAGE = 1;
    public const int DK_SORROW = 2;
    public const int DK_FEAR = 3;
    public const int DK_FORGET = 4;

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_Init();

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_Tick(int key, int keySpecial);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_Advance();

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_Choose(int c);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Lian_FillSnapshot(ref LianSnapshot snap);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_Srand(uint seed);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Lian_TickMs();

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Lian_SnapshotSize();

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_LoadCity(byte[] flat, int w, int h);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_LoadDungeon(int idx, byte[] flat, int w, int h);

    /// <summary>按当前 dg 索引重新加载结界地图（切场景后让玩家落到新地图的 'P' 位置）。</summary>
    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_ReloadDungeon();
    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_LoadAndEnter(int idx);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_DefaultParams(out LianParams outParams);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_SetParams(ref LianParams inParams);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern void Lian_GetParams(out LianParams outParams);

    [DllImport(DLL, CallingConvention = CallingConvention.Cdecl)]
    public static extern int Lian_ParamsSize();

    /// <summary>解码定长 UTF-8 缓冲区。</summary>
    public static string DecodeUtf8(byte[] buf, int maxLen = -1)
    {
        if (buf == null) return string.Empty;
        int len = buf.Length;
        if (maxLen >= 0 && maxLen < len) len = maxLen;
        int n = 0;
        while (n < len && buf[n] != 0) n++;
        if (n == 0) return string.Empty;
        return Encoding.UTF8.GetString(buf, 0, n);
    }

    /// <summary>解码二维字符网格中的第 row 行（宽度 w；C 侧每行还有 1 字节 '\\0' 填充）。</summary>
    public static string DecodeRow(byte[] flat, int row, int w)
    {
        int off = row * (w + 1);
        if (off < 0 || off >= flat.Length) return string.Empty;
        int n = 0;
        while (n < w && off + n < flat.Length && flat[off + n] != 0) n++;
        return n == 0 ? string.Empty : Encoding.UTF8.GetString(flat, off, n);
    }
}

/// <summary>
/// 与 lian.c 中 LianSnapshot 一一对应的托管镜像。
/// 全部使用定长数组，Marshal.PtrToStructure 可直接填充。
/// </summary>
[StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
public struct LianSnapshot
{
    public int State;
    public int Frame;
    public int TickMs;

    // player
    public int PX, PY, PFace;
    public int Hp, HpMax, Stam, StamMax, Memory;
    public int MemMax;
    public int PAct, PActT, PInvT, PSlowT, PRewinds;
    public int PassiveUsed;

    // dungeon meta
    public int DgIdx, DgIsBoss, DgCleared, DgClueTaken, DgDollCount;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)] public int[] DgClearedFlags;
    public int ClueCount, Choice, BossDead, Ending;

    // grids（二维 char 数组按行连续展开）
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.AR_H * (LianNative.AR_W + 1))]
    public byte[] Grid;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAP_H * (LianNative.MAP_W + 1))]
    public byte[] CityGrid;

    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] DgName;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = 128)] public byte[] Msg;
    public int MsgT;

    // dolls（展开为平行数组）
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollActive;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollKind;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollX;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollY;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollHp;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollHpMax;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollAi;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollT;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollAtkCd;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_DOLLS)] public int[] DollSane;

    // projectiles
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjActive;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjX;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjY;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjDx;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjDy;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjDmg;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.MAX_PROJ)] public int[] ProjSlow;

    // dialog
    public int DlgActive, DlgN, DlgI, DlgChoices;
    [MarshalAs(UnmanagedType.ByValArray, SizeConst = LianNative.DIALOG_MAX_LINES * LianNative.DIALOG_LINE_LEN)]
    public byte[] DlgLines;

    public string DgNameText => LianNative.DecodeUtf8(DgName);
    public string MsgText => LianNative.DecodeUtf8(Msg);

    public string DialogLine(int i)
    {
        if (i < 0 || i >= LianNative.DIALOG_MAX_LINES) return string.Empty;
        int off = i * LianNative.DIALOG_LINE_LEN;
        int n = 0;
        while (n < LianNative.DIALOG_LINE_LEN && DlgLines[off + n] != 0) n++;
        return n == 0 ? string.Empty : Encoding.UTF8.GetString(DlgLines, off, n);
    }
}
