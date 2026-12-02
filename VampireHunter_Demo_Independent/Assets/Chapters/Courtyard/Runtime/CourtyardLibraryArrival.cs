using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.AI;

public sealed class CourtyardLibraryArrival : MonoBehaviour
{
    public const string SceneName = "LibraryHall_Presentation_Detail";
    public enum Station { Map, Diary, Reset, Drive, Crypt, Seal }
    [SerializeField] bool architecturalPreview;
    public CourtyardLibraryConnection connection;
    readonly Transform[] anchors = new Transform[6];
    Vector3 entrance;
    DemoHealth health;
    DemoMovement movement;
    LibraryHallPuzzle puzzle;
    CourtyardSave progress;
    bool reading;
    float readFrame;
    string page, copy;
    Font defaultFont;
    static string T(string en,string zh)=>CourtyardText.Get(en,zh);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Register()
    {
        SceneManager.sceneLoaded -= Prepare;
        SceneManager.sceneLoaded += Prepare;
    }

    static void Prepare(Scene scene, LoadSceneMode mode)
    {
        if (scene.name != SceneName) return;
        var player = FindObjectOfType<DemoMovement>();
        if (player && !player.GetComponent<CourtyardLibraryArrival>())
            player.gameObject.AddComponent<CourtyardLibraryArrival>();
    }

    void Start()
    {
        entrance = transform.position;
        health = GetComponent<DemoHealth>();
        movement = GetComponent<DemoMovement>();
        puzzle = FindObjectOfType<LibraryHallPuzzle>();
        progress = connection ? connection.RunProgress :
            architecturalPreview ? new CourtyardSave() : CourtyardSave.Read();
        if(progress.destination==SceneName)health.RestoreHealth(progress.hp);
        if (!architecturalPreview) FieldNotesJournal.Ensure().RestoreRecords(progress.fieldNotes);
        defaultFont=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        var names=new[] {"B_LayoutMap","C_DiaryI","J_ResetLever","G_ArchiveDrive","I_CryptDoor","S_BloodSeal"};
        for(int i=0;i<names.Length;i++) {
            var item=GameObject.Find(names[i]);
            if(item)anchors[i]=item.transform;
        }
        if(!anchors[(int)Station.Seal]) {
            var seal=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            seal.name=names[(int)Station.Seal];
            Vector3 sealPosition = new Vector3(architecturalPreview ? 40.18f : 39f, 1.7f, 22.4f);
            seal.transform.rotation = Quaternion.Euler(0, 0, 90);
            if (connection && connection.IsContinuous)
            {
                seal.transform.SetParent(connection.continuousHall, false);
                seal.transform.localPosition = sealPosition;
            }
            else seal.transform.position = sealPosition;
            seal.transform.localScale=new Vector3(1.08f,.08f,1.08f);
            Destroy(seal.GetComponent<Collider>());
            var renderer=seal.GetComponent<Renderer>();
            var shader=Shader.Find("Universal Render Pipeline/Lit");
            if(shader) {
                var material=new Material(shader);
                material.color=new Color(.22f,.028f,.037f);
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor",new Color(.31f,.019f,.028f));
                renderer.material=material;
            }
            anchors[(int)Station.Seal]=seal.transform;
        }
        if(!puzzle)return;
        puzzle.requireArchiveDrive=true;
        foreach(var moving in new[] {puzzle.r1.transform,puzzle.r2.transform,puzzle.r3.transform,puzzle.doorLeft,puzzle.doorRight}) {
            foreach(var collider in moving.GetComponentsInChildren<BoxCollider>()) {
                var obstacle=collider.gameObject.AddComponent<NavMeshObstacle>();
                obstacle.shape=NavMeshObstacleShape.Box;
                obstacle.center=collider.center;
                obstacle.size=collider.size;
                obstacle.carving=true;
                obstacle.carvingMoveThreshold=.05f;
                obstacle.carvingTimeToStationary=.15f;
            }
        }
        if (architecturalPreview && !connection) {
            var navigation = FindObjectOfType<Unity.AI.Navigation.NavMeshSurface>();
            var agent = GetComponent<NavMeshAgent>();
            agent.enabled = false;
            navigation.BuildNavMesh();
            if (NavMesh.SamplePosition(entrance, out var floor, 1f, agent.areaMask))
                transform.position = floor.position;
            agent.enabled = true;
            if (!agent.isOnNavMesh)
                Debug.LogError("Cathedral library preview: the entrance is outside the rebuilt NavMesh.");
        }
        if(progress.libraryUnlocked) {
            foreach(var shelf in new[] {puzzle.r1,puzzle.r2,puzzle.r3})
                if(!shelf.isOpen)shelf.Toggle();
            puzzle.Unlock();
        }
    }

    void Update()
    {
        if(progress==null || DemoPauseMenu.BlocksInput || FieldNotesJournal.BlocksInput || !CanUseHall())return;
        if(reading) {
            if(Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.Escape)) ClosePage();
            return;
        }
        if(!connection && NearEntrance() && Input.GetKeyDown(KeyCode.Escape)) {ReturnToCourtyard();return;}
        if(Time.frameCount<=readFrame || !Input.GetKeyDown(KeyCode.E))return;
        int nearby=Nearby();
        if(nearby>=0)Inspect((Station)nearby);
        else if (!connection && NearEntrance() && progress.returnScene == CourtyardRegionLink.OrbitCourtyardScene)
            ReturnToCourtyard();
    }

    bool CanUseHall() => !connection || !connection.IsContinuous || connection.ContainsHallPosition(transform.position);

    int Nearby()
    {
        int result=-1;
        float best=3.4f*3.4f;
        for(int i=0;i<anchors.Length;i++) {
            if(!anchors[i])continue;
            var delta=anchors[i].position-transform.position;
            delta.y=0;
            if(delta.sqrMagnitude>=best)continue;
            best=delta.sqrMagnitude;
            result=i;
        }
        return result;
    }

    public Transform Anchor(Station station)=>anchors[(int)station];
    public bool Inspect(Station station)
    {
        switch(station) {
            case Station.Map:
                progress.libraryMap=true;
                FieldNotesJournal.Ensure().Record("room02.map");
                Show(T("Elias's layout","埃利亚斯的布局图"),T(
                    "Three shelves turn on brass pivots. Turn all three to clear the archive passage, then engage the drive. The reset lever beside the western shelves returns them to their starting positions.",
                    "三座书架绕黄铜轴转动。将三座全部转开，清出档案室通路，再启动传动装置。西侧书架旁的拉杆可让它们复位。"));
                break;
            case Station.Diary:
                progress.libraryDiary=true;
                FieldNotesJournal.Ensure().Record("room02.diary");
                Show(T("Elias's diary","埃利亚斯的日记"),T(
                    "I came to destroy the source beneath this castle. Then I saw what its blood does to an open wound. If a hunter could control it, how many lives might we spare?",
                    "我本是来摧毁城堡下的血之源，却亲眼看见它如何封合伤口。倘若猎人能够约束这股力量，又能救下多少人？"));
                break;
            case Station.Reset:
                if(!puzzle || progress.libraryUnlocked)return false;
                foreach(var shelf in new[] {puzzle.r1,puzzle.r2,puzzle.r3})
                    if(shelf && shelf.isOpen && !shelf.IsAnimating)shelf.Toggle();
                Show(T("Reset lever","复位拉杆"),T("The shelves return to their starting bays.","书架回到各自的起始位置。"));
                return true;
            case Station.Drive:
                if(!puzzle || !progress.libraryMap || !progress.libraryDiary || (!progress.libraryUnlocked && !puzzle.ShelvesInPosition)) {
                    Show(T("Archive drive","传动装置"),T("Read the layout and diary, then turn all three shelves before engaging the drive.",
                        "先查阅布局图和日记，再转动三座书架，最后启动传动装置。"));
                    return false;
                }
                progress.libraryUnlocked=true;
                puzzle.Unlock();
                Show(T("Archive drive","传动装置"),T("The mechanism opens the crypt passage to the north.","机关打开了北端通往墓穴的通道。"));
                break;
            case Station.Crypt:
                if(!progress.libraryUnlocked) {
                    Show(T("Crypt passage","墓穴通道"),T("The archive drive still holds this gate closed.","档案室的传动装置仍锁着这扇门。"));
                    return false;
                }
                progress.libraryComplete=true;
                FieldNotesJournal.Ensure().Record("room02.crypt");
                Show(T("Library investigation complete","图书馆调查完成"),T("Elias's diary points below the castle. The crypt passage is open.",
                    "埃利亚斯的日记指向城堡地下。墓穴通道已开启。"));
                break;
            case Station.Seal:
                Show(T("Blood seal","血印"),T("The impression matches the mark on the back of the layout. It needs the power of blood.",
                    "印痕与布局图背面的标记吻合。这道门需要血之力量。"));
                return false;
        }
        Save();
        return true;
    }

    void Show(string heading,string text)
    {
        page=heading;
        copy=text;
        reading=true;
        movement.TakeManualControl();
        movement.enabled=false;
        var clicker=GetComponent<LibraryShelfClicker>();
        if(clicker)clicker.enabled=false;
    }

    public void ClosePage()
    {
        reading=false;
        movement.enabled=true;
        var clicker=GetComponent<LibraryShelfClicker>();
        if(clicker)clicker.enabled=true;
        readFrame=Time.frameCount;
    }

    bool NearEntrance() => (transform.position - entrance).sqrMagnitude < 16;

    void Save()
    {
        progress.hp=Mathf.Max(1,health.Health);
        progress.fieldNotes=FieldNotesJournal.Ensure().ExportRecords();
        if (!architecturalPreview && (!connection || connection.CanWriteRun)) progress.Write();
    }

    public bool ReturnToCourtyard()
    {
        if (architecturalPreview || connection) return false;
        string courtyard = progress.returnScene == CourtyardRegionLink.OrbitCourtyardScene
            ? CourtyardRegionLink.OrbitCourtyardScene : CourtyardRegionLink.DeliveryScene;
        if(!Application.CanStreamedLevelBeLoaded(courtyard))return false;
        progress.destination=courtyard;
        Save();
        enabled=false;
        movement.TakeManualControl();
        SceneManager.LoadSceneAsync(courtyard);
        return true;
    }

    void OnGUI()
    {
        if(progress==null || FieldNotesJournal.BlocksInput || !CanUseHall())return;
        var style=StoryUi.Text(Screen.width<1000?17:22,false,true);
        style.font=CourtyardText.Chinese ? CourtyardText.ChineseFont : defaultFont;
        var r=new Rect(24,24,Mathf.Min(Screen.width-48,680),88);
        StoryUi.Panel(r);
        string goal=!progress.libraryMap || !progress.libraryDiary ? T("Find the layout and Elias's diary.","寻找布局图和埃利亚斯的日记。") :
            !progress.libraryUnlocked ? T("Turn the three shelves and engage the archive drive.","转动三座书架，启动档案室的传动装置。") :
            T("Reach the crypt passage.","前往墓穴通道。");
        GUI.Label(new Rect(41,36,r.width-34,66),T("II   The Library","第二章   图书馆")+"\n"+goal,style);
        if(reading) {
            float width=Mathf.Min(Screen.width-48,760);
            var panel=new Rect((Screen.width-width)*.5f,(Screen.height-304)*.5f,width,304);
            StoryUi.Panel(panel);
            GUI.Label(new Rect(panel.x+28,panel.y+26,width-56,36),page,style);
            GUI.Label(new Rect(panel.x+28,panel.y+78,width-56,162),copy,style);
            GUI.Label(new Rect(panel.x+28,panel.y+246,width-56,36),T("Enter / Esc  Close","回车／Esc  关闭"),style);
            return;
        }
        int nearby=Nearby();
        string key=nearby>=0 ? T("E  Inspect","E  调查") : "";
        if (!architecturalPreview && NearEntrance())
            key += progress.returnScene == CourtyardRegionLink.OrbitCourtyardScene && nearby < 0
                ? T("E — Return to the courtyard", "E — 返回庭院")
                : T("     Esc  Return to the courtyard", "     Esc  返回庭院");
        GUI.Label(new Rect(28,Screen.height-46,Mathf.Min(Screen.width-56,680),34),key,style);
    }
}
