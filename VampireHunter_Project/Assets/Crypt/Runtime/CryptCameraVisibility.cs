using UnityEngine;

namespace VampireHunter.Crypt
{
    // Chapter-local visibility, after camera movement, cutaways and cinematic posing.
    // Rendering changes never move actors, disable interactions or remove physical boundaries.
    [DefaultExecutionOrder(430)]
    public sealed class CryptCameraVisibility:MonoBehaviour
    {
        public CryptChapter Chapter;
        VisibilityGroup hero,entry,survivor;
        public bool HeroHidden=>hero!=null && hero.Hidden;
        public bool EntryHidden=>entry!=null && entry.Hidden;
        public bool SurvivorHidden=>survivor!=null && survivor.Hidden;

        void Start()
        {
            hero=new VisibilityGroup(Chapter.gameObject);
            entry=new VisibilityGroup(GameObject.Find("Return to library"));
            survivor=new VisibilityGroup(GameObject.Find("Survivor — original villager"));
        }
        void LateUpdate()
        {
            if(!Chapter || hero==null)return;
            // Cinematics own forceRenderingOff independently; restore only our enabled flags.
            if(DemoPresentation.Active){Restore();return;}
            var actor=Chapter.transform.position;
            float distance=Vector3.Distance(transform.position,actor+Vector3.up*1.25f);
            hero.SetHidden(distance<(HeroHidden?1.35f:1.1f));
            // Important world objects stay present. The obstruction policy owns partial
            // foreground transparency; proximity alone must never disable a prop or NPC.
            entry.SetHidden(false);
            survivor.SetHidden(false);
        }
        void Restore(){hero?.SetHidden(false);entry?.SetHidden(false);survivor?.SetHidden(false);}
        void OnDisable(){Restore();}
        void OnDestroy(){Restore();}

        sealed class VisibilityGroup
        {
            readonly Renderer[] renderers;
            readonly bool[] owned;
            public bool Hidden {get;private set;}
            public VisibilityGroup(GameObject root)
            {
                renderers=root?root.GetComponentsInChildren<Renderer>(true):new Renderer[0];
                owned=new bool[renderers.Length];
            }
            public void SetHidden(bool value)
            {
                Hidden=value;
                for(int i=0;i<renderers.Length;i++)
                {
                    var renderer=renderers[i];if(!renderer)continue;
                    if(value && renderer.enabled && renderer.gameObject.activeInHierarchy)
                    {owned[i]=true;renderer.enabled=false;}
                    else if(!value && owned[i]){renderer.enabled=true;owned[i]=false;}
                }
            }
            public bool TryBounds(out Bounds bounds)
            {
                bounds=default;bool found=false;
                for(int i=0;i<renderers.Length;i++)
                {
                    var renderer=renderers[i];
                    if(!renderer || !renderer.gameObject.activeInHierarchy || !renderer.enabled && !owned[i])continue;
                    if(!found){bounds=renderer.bounds;found=true;}else bounds.Encapsulate(renderer.bounds);
                }
                return found;
            }
        }
    }
}
