using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

[InitializeOnLoad]
public static class ThroneRoomCombatSetup
{
    const string Revision="CombatPresentationR3";
    static ThroneRoomCombatSetup()
    {
        EditorApplication.delayCall+=()=>{
            if(EditorApplication.isPlayingOrWillChangePlaymode||SessionState.GetBool(Revision,false))return;
            Apply();
        };
    }

    [MenuItem("Vampire Hunter/Polish Combat Presentation")]
    public static void Apply()
    {
        const string source="Assets/SopaDopa/URP_Medieval_Fantasy/Dynamic_parts/Meshes/Dagger_U.fbx";
        Mesh original=AssetDatabase.LoadAllAssetsAtPath(source).OfType<Mesh>().FirstOrDefault();
        if(original==null){Debug.LogError("Combat setup: imported dagger mesh missing");return;}
        Vector3 size=original.bounds.size;
        int axis=size.x>size.y?(size.x>size.z?0:2):(size.y>size.z?1:2);
        Vector3 direction=axis==0?Vector3.right:axis==1?Vector3.up:Vector3.forward;
        Quaternion rotation=Quaternion.FromToRotation(direction,Vector3.up);
        float length=size[axis];
        Vector3 grip=original.bounds.center;
        grip[axis]=original.bounds.min[axis]+length*0.2f;
        Mesh mesh=Object.Instantiate(original);
        mesh.name="Imported Hunter Dagger Normalized";
        mesh.vertices=original.vertices.Select(v=>rotation*(v-grip)*(0.72f/length)).ToArray();
        if(original.normals.Length>0)mesh.normals=original.normals.Select(n=>rotation*n).ToArray();
        mesh.RecalculateBounds();
        const string path="Assets/Resources/Combat/HunterDagger.asset";
        Mesh stored=AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if(stored==null)AssetDatabase.CreateAsset(mesh,path);
        else{EditorUtility.CopySerialized(mesh,stored);Object.DestroyImmediate(mesh);}
        const string materialPath="Assets/Resources/Combat/HunterSteel.mat";
        Material steel=AssetDatabase.LoadAssetAtPath<Material>(materialPath);
        if(steel==null){steel=new Material(Shader.Find("Standard"));AssetDatabase.CreateAsset(steel,materialPath);}
        steel.color=new Color(0.43f,0.47f,0.5f);
        steel.SetFloat("_Metallic",0.82f);steel.SetFloat("_Glossiness",0.68f);
        EditorUtility.SetDirty(steel);
        AssetDatabase.SaveAssets();
        SessionState.SetBool(Revision,true);
        Debug.Log("Combat presentation: normalized imported dagger ready; original bounds "+size);
    }
}
