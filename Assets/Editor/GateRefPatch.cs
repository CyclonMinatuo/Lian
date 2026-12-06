using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Lian
{
    /// <summary>只给 Boot 场景里的 GameBootstrap 补入口瓦片引用，不动任何地图数据。</summary>
    public static class GateRefPatch
    {
        const string TileDir = "Assets/Art/Tiles";
        const string BootScene = "Assets/Scenes/Boot.unity";

        [MenuItem("Lian/19. 补入口瓦片引用")]
        public static void Run()
        {
            var scene = EditorSceneManager.OpenScene(BootScene);
            var boot = Object.FindObjectOfType<GameBootstrap>();
            if (boot == null)
            {
                Debug.LogError("[GateRef] Boot 场景里没找到 GameBootstrap");
                Done();
                return;
            }

            boot.gateTiles = new LevelTile[6];
            boot.clearedGates = new LevelTile[6];

            int g = 0, c = 0;
            for (int i = 1; i <= 6; i++)
            {
                var orig = AssetDatabase.LoadAssetAtPath<LevelTile>(TileDir + "/Tile_Gate" + i + ".asset");
                var clr = AssetDatabase.LoadAssetAtPath<LevelTile>(TileDir + "/Tile_Gate" + i + "C.asset");
                boot.gateTiles[i - 1] = orig;
                boot.clearedGates[i - 1] = clr;
                if (orig != null) g++;
                if (clr != null) c++;
                if (orig == null) Debug.LogWarning("[GateRef] 缺 Tile_Gate" + i + ".asset");
                if (clr == null) Debug.LogWarning("[GateRef] 缺 Tile_Gate" + i + "C.asset（先跑 Lian ▸ 17 应用传送门美术）");
            }

            EditorUtility.SetDirty(boot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log("[GateRef] gateTiles=" + g + "/6  clearedGates=" + c + "/6  已保存 Boot.unity");
            Done();
        }

        static void Done()
        {
            if (Application.isBatchMode) EditorApplication.Exit(0);
        }
    }
}
