using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

/// <summary>
/// 进第一层结界后在玩家旁边放一个「遗忘」BOSS 预览对象，截一张图看实际尺寸与观感。
/// 菜单：Lian ▸ 12. BOSS 预览截图
/// 只截不存场景，用完销毁临时对象。
/// </summary>
public static class BossShot
{
    [MenuItem("Lian/12. BOSS 预览截图")]
    public static void Run()
    {
        var bootScene = EditorSceneManager.OpenScene("Assets/Scenes/Boot.unity");
        EditorSceneManager.OpenScene("Assets/Scenes/Game.unity", OpenSceneMode.Additive);

        var boot = Object.FindObjectOfType<GameBootstrap>();
        if (boot == null)
        {
            Debug.LogError("[BossShot] 找不到 GameBootstrap");
            Finish(1);
            return;
        }
        boot.Init();
        var loop = boot.Loop;
        if (loop == null)
        {
            Debug.LogError("[BossShot] GameLoop null");
            Finish(1);
            return;
        }
        loop.Init();
        if (!loop.Ready)
        {
            Debug.LogError("[BossShot] GameLoop 未就绪: " + loop.InitError);
            Finish(1);
            return;
        }
        loop.Paused = true;

        // 进城市 → 走到 1 号点位 → 进入结界
        loop.DebugStep('j', 0);
        loop.DebugStep(0, 77); loop.DebugStep(0, 77);
        loop.DebugStep(0, 77); loop.DebugStep(0, 77);
        loop.DebugStep(0, 80);
        loop.DebugStep('e', 0);
        loop.DebugAdvance();
        loop.DebugAdvance();
        Debug.Log("[BossShot] state=" + loop.Snap.State + " dg=" + loop.Snap.DgIdx);
        boot.Tick(0.016f);

        // 预览对象
        var sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Sprites/Enemies/boss_forget_0.png");
        var host = GameObject.Find("Entities");
        var go = new GameObject("BossPreview");
        if (host != null) go.transform.SetParent(host.transform, false);
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.sortingOrder = 14;
        sr.color = Color.white;

        // 放在玩家右侧 3 格
        var p = loop.Snap;
        float px = p.PX + 3f + 0.5f;
        float py = (16 - 1 - p.PY) + 0.5f;
        go.transform.position = new Vector3(px, py, 0f);

        if (sprite == null)
            Debug.LogError("[BossShot] 找不到 boss_forget_0.png");

        CaptureTool.Shot(boot, loop, "06_boss");
        Object.DestroyImmediate(go);

        EditorSceneManager.CloseScene(bootScene, true);
        Finish(0);
    }

    static void Finish(int code)
    {
        if (Application.isBatchMode) EditorApplication.Exit(code);
    }
}
