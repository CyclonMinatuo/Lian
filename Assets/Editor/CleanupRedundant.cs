using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 清理 Boot.unity 里对旧修长立绘（Player_Front/Back/Left/Right）的引用，
/// 避免删图后场景里留下一堆 missing。菜单：Lian ▸ 9. 清理旧立绘引用
/// </summary>
public static class CleanupRedundant
{
    [MenuItem("Lian/9. 清理旧立绘引用")]
    public static void Run()
    {
        var scene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");

        var pv = Object.FindObjectOfType<PlayerView>();
        if (pv != null)
        {
            pv.facingSprites = new Sprite[0];
            var idle = AssetDatabase.LoadAssetAtPath<Sprite>(
                "Assets/Art/Sprites/Actions/idle_0.png");
            if (pv.body == null) pv.body = pv.GetComponent<SpriteRenderer>();
            if (pv.body != null && idle != null) pv.body.sprite = idle;
            Debug.Log("[Cleanup] PlayerView.facingSprites 已清空，body.sprite = idle_0");
        }
        else
        {
            Debug.LogWarning("[Cleanup] 找不到 PlayerView");
        }

        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        Debug.Log("[Cleanup] Boot.unity 已保存");

        if (Application.isBatchMode) EditorApplication.Exit(0);
    }
}
