using System;
using System.IO;
using UnityEngine;
// Isolated Human demo adapter. Never reads/writes the formal game's save slot.
[Serializable]
public sealed class CourtyardSave
{
    public int schemaVersion = 1;
    public int hp = 100;
    public bool cleared, evidence, inscription;
    public string checkpoint = "room01.entrance";
    public string destination = "Courtyard";
    public string returnScene="Courtyard_Presentation";
    public bool libraryMap, libraryDiary, libraryUnlocked, libraryComplete;
    public bool holyWaterUnlocked, holyWaterPracticed;
    public bool prologueComplete, courtyardConclusion, courtyardIntroSeen;
    public string[] fieldNotes=new string[0];
    public static string Slot = "courtyard-room01-delivery";
    public static string PathName => Path.Combine(Application.persistentDataPath, Slot + ".json");
    public static CourtyardSave Read()
    {
        foreach (var path in new[]{PathName,PathName+".bak"})
        {
            if (!File.Exists(path)) continue;
            try {
                var data = JsonUtility.FromJson<CourtyardSave>(File.ReadAllText(path));
                if (data != null && data.schemaVersion == 1 && data.hp > 0 && data.hp <= 100 && (!data.evidence || data.cleared) && (!data.inscription || data.evidence)) return data;
            } catch (Exception ex) { Debug.LogWarning("Courtyard save fallback: " + ex.Message); }
        }
        return new CourtyardSave();
    }
    public void Write()
    {
        var temp = PathName+".tmp";
        using (var stream = new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
        using (var writer = new StreamWriter(stream)) { writer.Write(JsonUtility.ToJson(this,true)); writer.Flush(); stream.Flush(true); }
        if (File.Exists(PathName)) File.Replace(temp,PathName,PathName+".bak");
        else File.Move(temp,PathName);
    }
}
