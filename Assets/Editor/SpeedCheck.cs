using UnityEditor;
using UnityEngine;

/// <summary>验证 PlayerView 的移速字段能写回 LianParams.asset（不依赖 Play 模式）。</summary>
public static class SpeedCheck
{
    const string AssetPath = "Assets/Config/LianParams.asset";

    [MenuItem("Lian/9. 验证移速同步")]
    public static void Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<LianParamsAsset>(AssetPath);
        if (asset == null) { Debug.LogError("[Speed] 找不到 " + AssetPath); Finish(1); return; }

        var go = new GameObject("SpeedCheckProbe");
        var pv = go.AddComponent<PlayerView>();      // 会触发 Awake
        pv.paramsAsset = asset;
        pv.moveEvery = 3;
        pv.moveSteps = 2;

        int revBefore = asset.revision;
        pv.SendMessage("Update");                    // 手动触发一次同步

        bool ok = asset.values.moveEvery == 3 && asset.values.moveSteps == 2 && asset.revision > revBefore;
        Debug.Log("[Speed] asset 同步结果 moveEvery=" + asset.values.moveEvery
                  + " moveSteps=" + asset.values.moveSteps
                  + " revision " + revBefore + " -> " + asset.revision
                  + "  => " + (ok ? "OK" : "FAIL"));

        // 再验一层：下发到 C 层后读回来是否一致
        var p = asset.values;
        LianNative.Lian_SetParams(ref p);
        LianParams back = default(LianParams);
        LianNative.Lian_GetParams(out back);
        bool nativeOk = back.moveEvery == 3 && back.moveSteps == 2;
        Debug.Log("[Speed] native 读回 moveEvery=" + back.moveEvery
                  + " moveSteps=" + back.moveSteps + "  => " + (nativeOk ? "OK" : "FAIL"));
        ok = ok && nativeOk;

        Object.DestroyImmediate(go);

        // 顺带把资产和 C 层改回原版速度，避免测试值留在运行状态里
        asset.values.moveEvery = 1;
        asset.values.moveSteps = 1;
        EditorUtility.SetDirty(asset);
        AssetDatabase.SaveAssets();
        var reset = asset.values;
        LianNative.Lian_SetParams(ref reset);
        Finish(ok ? 0 : 1);
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
