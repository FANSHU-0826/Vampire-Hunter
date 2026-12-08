using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace VampireHunter.Finale
{

// Localized light and emission: a quiet invitation rather than a room-wide flash.
public class ThroneRoomAltarGlow : MonoBehaviour
{
    [Range(0f,2f)] public float intensity=0.42f;
    public float breathPeriod=4.8f;
    Light invitation;
    readonly List<Material> runeMaterials=new List<Material>();
    Material haloMaterial;
    Mesh haloMesh;
    ThroneRoomDirector director;
    float warmth=1f;
    static readonly Color Ember=new Color(0.72f,0.065f,0.035f);

    void Start()
    {
        director=FindObjectOfType<ThroneRoomDirector>();
        Transform surface=transform.Find("Altar dark work surface");
        Vector3 center=surface!=null?surface.position:transform.position+Vector3.up*0.84f;
        foreach(MeshRenderer renderer in GetComponentsInChildren<MeshRenderer>())
        {
            string label=renderer.gameObject.name;
            if(!label.Contains("blood engraving")&&!label.Contains("engraved ray"))continue;
            Material material=new Material(renderer.sharedMaterial);
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags=MaterialGlobalIlluminationFlags.RealtimeEmissive;
            renderer.sharedMaterial=material;
            runeMaterials.Add(material);
        }
        GameObject lightObject=new GameObject("Altar Invitation Light");
        lightObject.transform.SetParent(transform,false);
        lightObject.transform.position=center+Vector3.up*0.24f;
        invitation=lightObject.AddComponent<Light>();
        invitation.type=LightType.Point;invitation.color=Ember;
        invitation.range=2.15f;invitation.shadows=LightShadows.None;
        invitation.renderMode=LightRenderMode.ForcePixel;
        Shader shader=Resources.Load<Shader>("Combat/AltarWhisper");
        if(shader!=null)
        {
            GameObject halo=new GameObject("Altar Soft Ember Spill");
            halo.transform.SetParent(transform,false);halo.transform.position=center+Vector3.up*0.012f;
            halo.transform.localScale=Vector3.one;
            haloMesh=new Mesh{name="Altar glow surface"};
            haloMesh.vertices=new[]{new Vector3(-0.85f,0,-0.85f),new Vector3(-0.85f,0,0.85f),new Vector3(0.85f,0,0.85f),new Vector3(0.85f,0,-0.85f)};
            haloMesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};
            haloMesh.triangles=new[]{0,1,2,0,2,3};haloMesh.RecalculateBounds();
            halo.AddComponent<MeshFilter>().sharedMesh=haloMesh;
            MeshRenderer renderer=halo.AddComponent<MeshRenderer>();
            haloMaterial=new Material(shader);renderer.sharedMaterial=haloMaterial;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
        }
    }

    void Update()
    {
        float desired=1f;
        if(director!=null)
        {
            if(director.IsAltarInteraction)desired=director.StanceChosen?(director.AcceptedPower?1.28f:0.52f):1.16f;
            else if(director.stage==ThroneRoomDirector.ChapterStage.BossFight||director.IsEnding)desired=0.22f;
        }
        warmth=Mathf.MoveTowards(warmth,desired,Time.deltaTime*0.65f);
        float breath=0.88f+0.12f*Mathf.Sin(Time.time*Mathf.PI*2f/Mathf.Max(1f,breathPeriod));
        float glow=warmth*breath;
        if(invitation!=null)invitation.intensity=intensity*glow;
        foreach(Material material in runeMaterials)material.SetColor("_EmissionColor",Ember*(1.05f*glow));
        if(haloMaterial!=null)haloMaterial.SetColor("_Color",new Color(Ember.r,Ember.g,Ember.b,0.13f*glow));
    }

    void OnDestroy()
    {
        foreach(Material material in runeMaterials)if(material!=null)Destroy(material);
        if(haloMaterial!=null)Destroy(haloMaterial);
        if(haloMesh!=null)Destroy(haloMesh);
    }
}
}
