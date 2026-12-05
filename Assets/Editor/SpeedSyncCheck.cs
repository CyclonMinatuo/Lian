using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// 把场景里 PlayerView 的移速写回 LianParams.asset，保证 GameLoop 下发的值正确。
// 校验：资产应与场景一致。
public static class SpeedSyncCheck
{
    [MenuItem("Lian/16. 校验并修复移速同步")]
    public static void Run()
    {
        var asset = AssetDatabase.LoadAssetAtPath<LianParamsAsset>("Assets/Config/LianParams.asset");
        if (asset == null) { Debug.LogError("[Speed] 找不到 LianParams.asset"); return; }

        EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        PlayerView pv = Object.FindObjectOfType<PlayerView>();
        if (pv == null) { Debug.LogError("[Speed] 场景里没有 PlayerView"); return; }

        int sceneEvery = Mathf.Max(1, pv.moveEvery);
        int sceneSteps = Mathf.Max(1, pv.moveSteps);

        Debug.Log("[Speed] 场景 moveEvery=" + pv.moveEvery + " moveSteps=" + pv.moveSteps
                  + " | 资产 moveEvery=" + asset.values.moveEvery + " moveSteps=" + asset.values.moveSteps);

        if (asset.values.moveEvery != sceneEvery || asset.values.moveSteps != sceneSteps)
        {
            asset.values.moveEvery = sceneEvery;
            asset.values.moveSteps = sceneSteps;
            asset.revision++;
            EditorUtility.SetDirty(asset);
            AssetDatabase.SaveAssets();
            Debug.Log("[Speed] 已把场景值写回资产：" + sceneEvery + "/" + sceneSteps);
        }
        else
        {
            Debug.Log("[Speed] 一致 OK");
        }

        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
