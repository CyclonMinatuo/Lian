using System.Runtime.InteropServices;
using UnityEditor;
using UnityEngine;

/// <summary>
/// batchmode 自检：验证 DLL 加载、结构体布局、基本逻辑推进。
/// Unity.exe -batchmode -quit -projectPath O:/Unity/Lian -executeMethod NativeCheck.Run -logFile O:/Unity/Lian-check.log
/// </summary>
public static class NativeCheck
{
    public static void Run()
    {
        int code = 0;
        try
        {
            int nativeSize = LianNative.Lian_SnapshotSize();
            int managedSize = Marshal.SizeOf<LianSnapshot>();
            Debug.Log($"[LianCheck] snapshot native={nativeSize} managed={managedSize} match={(nativeSize == managedSize)}");
            if (nativeSize != managedSize) code = 2;

            int nativeParams = LianNative.Lian_ParamsSize();
            int managedParams = Marshal.SizeOf<LianParams>();
            Debug.Log($"[LianCheck] params native={nativeParams} managed={managedParams} match={(nativeParams == managedParams)}");
            if (nativeParams != managedParams) code = 6;

            LianNative.Lian_Init();
            var snap = new LianSnapshot();
            LianNative.Lian_FillSnapshot(ref snap);
            Debug.Log($"[LianCheck] init state={snap.State} frame={snap.Frame} pos=({snap.PX},{snap.PY}) hp={snap.Hp}/{snap.HpMax} mem={snap.Memory}");
            if (snap.State != LianNative.GS_TITLE) { Debug.LogError("[LianCheck] expected TITLE"); code = 3; }

            LianNative.Lian_Tick('j', 0);
            LianNative.Lian_FillSnapshot(ref snap);
            Debug.Log($"[LianCheck] after J state={snap.State} pos=({snap.PX},{snap.PY}) msgLen={snap.MsgText.Length}");
            if (snap.State != LianNative.GS_CITY) { Debug.LogError("[LianCheck] expected CITY"); code = 4; }

            // 地图行解码验证
            string row5 = LianNative.DecodeRow(snap.CityGrid, 5, LianNative.MAP_W + 1);
            Debug.Log($"[LianCheck] city row5 = [{row5}] len={row5.Length}");

            LianNative.Lian_Tick(0, 77);
            LianNative.Lian_FillSnapshot(ref snap);
            Debug.Log($"[LianCheck] move right -> pos=({snap.PX},{snap.PY})");

            // 参数系统验证：改 hpMax / lightDmg 后重新初始化，看快照是否跟随
            var p = LianParams.Default();
            p.hpMax = 200;
            p.stamMax = 150;
            p.memMax = 80;
            p.lightDmg = 99;
            LianNative.Lian_SetParams(ref p);
            LianNative.Lian_Init();
            LianNative.Lian_FillSnapshot(ref snap);
            Debug.Log($"[LianCheck] params applied -> hpMax={snap.HpMax} stamMax={snap.StamMax} mem={snap.Memory}");
            if (snap.HpMax != 200 || snap.StamMax != 150 || snap.Memory != 80)
            {
                Debug.LogError("[LianCheck] params not applied");
                code = 5;
            }

            // 还原默认参数，避免影响后续
            LianNative.Lian_DefaultParams(out p);
            LianNative.Lian_SetParams(ref p);
            LianNative.Lian_Init();
            LianNative.Lian_FillSnapshot(ref snap);

            // 模拟进入结界：直接调用 load 不可行，改用踩点位验证后续再做
            Debug.Log("[LianCheck] OK");
        }
        catch (System.Exception e)
        {
            Debug.LogError("[LianCheck] FAILED: " + e);
            code = 1;
        }

        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
