using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class DemoRegionalAudio : MonoBehaviour
{
    AudioSource ambience, score, effects;
    AudioClip footstep, damage;
    DemoHealth health;
    Vector3 last;
    float stepAt;
    bool started, prologue, audioPaused;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Attach;
        SceneManager.sceneLoaded += Attach;
        AudioListener.volume=PlayerPrefs.GetInt("DemoMuted")==0 ? 1 : 0;
    }

    static void Attach(Scene scene,LoadSceneMode mode)
    {
        bool isPrologue=CourtyardRegionLink.IsPrologue(scene.name);
        if(!isPrologue && scene.name!=CourtyardLibraryArrival.SceneName &&
            !CourtyardRegionLink.IsCourtyard(scene.name))return;
        var player=FindObjectOfType<DemoMovement>();
        if(!player)return;
        if(CourtyardRegionLink.IsCourtyard(scene.name)) {
            player.gameObject.AddComponent<DemoAudioControl>();
            return;
        }
        var bed=player.gameObject.AddComponent<DemoRegionalAudio>();
        bed.prologue=isPrologue;
        player.gameObject.AddComponent<DemoAudioControl>();
    }

    void Start()
    {
        ambience=Source("Regional atmosphere",true);
        score=Source("Regional score",true);
        effects=Source("Footsteps and strikes",false);
        ambience.clip=DemoAudioSynth.Create(prologue?"Pine wind":"Library draft",6,prologue?40:27,.93f,true);
        score.clip=DemoAudioSynth.Create(prologue?"Village drone":"Archive drone",10,prologue?49:41,.06f,true);
        footstep=DemoAudioSynth.Create(prologue?"Forest footstep":"Library footstep",.15f,prologue?63:96,.75f,false);
        damage=DemoAudioSynth.Create("Human impact",.24f,77,.69f,false);
        ambience.volume=.19f;
        score.volume=.10f;
        health=GetComponent<DemoHealth>();
        if(health)health.Damaged+=PlayerHit;
        last=transform.position;
    }

    AudioSource Source(string name,bool loop)
    {
        var child=new GameObject(name);
        child.transform.SetParent(transform,false);
        var source=child.AddComponent<AudioSource>();
        source.loop=loop;
        source.playOnAwake=false;
        return source;
    }

    void Update()
    {
        if(!started) {
            if(prologue && CinematicChapterReveal.IsPlaying)return;
            started=true;
            ambience.Play();
            score.Play();
        }
        bool pause=Time.timeScale==0;
        if(pause!=audioPaused) {
            audioPaused=pause;
            if(pause) {ambience.Pause();score.Pause();}
            else {ambience.UnPause();score.UnPause();}
        }
        if(pause)return;
        if(Time.time<stepAt || (transform.position-last).sqrMagnitude<.85f*.85f)return;
        last=transform.position;
        stepAt=Time.time+.18f;
        if(!health || !health.IsDead)effects.PlayOneShot(footstep,.22f);
    }

    void PlayerHit() => effects.PlayOneShot(damage,.44f);

    void OnDestroy()
    {
        if(health)health.Damaged-=PlayerHit;
        if(ambience)Destroy(ambience.clip);
        if(score)Destroy(score.clip);
        if(footstep)Destroy(footstep);
        if(damage)Destroy(damage);
    }
}

public sealed class DemoAudioControl : MonoBehaviour
{
    float messageUntil;
    void Update()
    {
        if(!Input.GetKeyDown(KeyCode.M))return;
        ToggleMute();
        messageUntil=Time.unscaledTime+2.2f;
    }

    internal static void ToggleMute()
    {
        AudioListener.volume=AudioListener.volume>.5f ? 0 : 1;
        PlayerPrefs.SetInt("DemoMuted",AudioListener.volume>0?0:1);
    }

    void OnGUI()
    {
        if(Time.unscaledTime>=messageUntil)return;
        var style=StoryUi.Text(19);
        if(CourtyardText.Chinese)style.font=CourtyardText.ChineseFont;
        bool muted=AudioListener.volume==0;
        GUI.Label(new Rect(Screen.width-210,75,186,32),muted ?
            CourtyardText.Get("M  Sound muted","M  已静音") : CourtyardText.Get("M  Sound on","M  声音开启"),style);
    }
}
