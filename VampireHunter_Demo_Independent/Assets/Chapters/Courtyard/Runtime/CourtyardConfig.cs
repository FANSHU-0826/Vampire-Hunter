using UnityEngine;
[CreateAssetMenu(menuName="Vampire Hunter/Courtyard Dimensions")]
public sealed class CourtyardConfig : ScriptableObject
{
    [Min(48)] public float width = 64;
    [Min(68)] public float depth = 72;
    [Range(9,12)] public float wallHeight = 10;
    [Range(3,5)] public float pathWidth = 4;
    [Min(3)] public float fountainRadius = 4;
    public Vector3 entrance = new Vector3(0,0,-29);
    public Vector3 barracks = new Vector3(-17,0,-14);
    public Vector3 fountain = new Vector3(0,0,4);
    public Vector3 evidence = new Vector3(-16,0,17);
    public Vector3 library = new Vector3(0,0,32);
}
