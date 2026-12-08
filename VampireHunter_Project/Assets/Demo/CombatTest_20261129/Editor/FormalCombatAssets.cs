using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace VampireCombatTest.Editor
{
    public static class FormalCombatAssets
    {
        const string Root = "Assets/Demo/CombatTest_20261129";

        [MenuItem("Vampire Demo/Combat Test/Build Formal Combat Prefabs")]
        public static void Build()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var scene = SceneManager.GetSceneByPath(CombatTestBuilder.ScenePath);
            bool opened = !scene.isLoaded;
            if (opened) scene = EditorSceneManager.OpenScene(CombatTestBuilder.ScenePath, OpenSceneMode.Additive);
            try
            {
                var arena = scene.GetRootGameObjects().SelectMany(root => root.GetComponentsInChildren<CombatArena>()).Single();
                if (!AssetDatabase.IsValidFolder(Root + "/Resources"))
                    AssetDatabase.CreateFolder(Root, "Resources");
                if (!AssetDatabase.IsValidFolder(Root + "/Resources/FormalCombat"))
                    AssetDatabase.CreateFolder(Root + "/Resources", "FormalCombat");
                Save(arena.hero, "Hunter");
                Save(arena.enemies.First(enemy => enemy.kind == 0 && !enemy.beast), "Zombie");
                Save(arena.enemies.Single(enemy => enemy.beast), "BloodBeast");
                AssetDatabase.SaveAssets();
                Debug.Log("FORMAL COMBAT PREFABS READY");
            }
            finally
            {
                if (opened) EditorSceneManager.CloseScene(scene, true);
            }
        }

        static void Save(CombatFighter source, string name)
        {
            var clone = Object.Instantiate(source.gameObject);
            try
            {
                clone.name = name;
                clone.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
                var fighter = clone.GetComponent<CombatFighter>();
                fighter.arena = null;
                fighter.target = null;
                fighter.intro = "";
                if (!PrefabUtility.SaveAsPrefabAsset(clone, Root + "/Resources/FormalCombat/" + name + ".prefab"))
                    throw new InvalidOperationException("Could not save formal combat actor " + name);
            }
            finally { Object.DestroyImmediate(clone); }
        }
    }
}
