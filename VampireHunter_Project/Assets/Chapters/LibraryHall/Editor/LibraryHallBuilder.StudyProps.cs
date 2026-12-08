using UnityEditor;
using UnityEngine;

public static partial class LibraryHallBuilder
{
    const string StudyPropsRoot = "Assets/Chapters/LibraryHall/ThirdParty/StudyProps20261207";

    static void PlaceStudyProps(Transform hall, Transform maze)
    {
        var root = Group("Study props", maze);
        // Both entrance tables only: the layout-map desk and the stone credenza.
        Place("CandleStand", new Vector3(20.2f, .955f, 4.7f), 0f);
        Place("Globe", new Vector3(21.9f, .955f, 4.7f), 180f);
        Place("HourGlass", new Vector3(21.0f, .955f, 4.35f), 180f);
        Place("Scale", new Vector3(5.0f, 1.0f, 3.1f), 0f);
        Place("LockedBook", new Vector3(5.0f, 1.0f, 3.7f), 0f);
        Place("CandleHolder", new Vector3(6.0f, 1.0f, 3.4f), 0f);

        void Place(string name, Vector3 position, float yaw)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(
                StudyPropsRoot + "/Prefabs/" + name + ".prefab");
            if (!prefab)
            {
                Debug.LogWarning("Missing study prop prefab " + name + "; run Vampire Demo/Import study props.");
                return;
            }
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root);
            instance.name = name;
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0, yaw, 0);
            instance.transform.localScale = Vector3.one;
        }
    }
}
