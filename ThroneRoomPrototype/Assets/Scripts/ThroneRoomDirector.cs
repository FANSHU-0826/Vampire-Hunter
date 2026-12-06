using UnityEngine;

public partial class ThroneRoomDirector : MonoBehaviour
{
    public enum ChapterStage { Preparation, FinalDialogue, BossFight, Ending, Defeated }

    public ChapterStage stage = ChapterStage.Preparation;
    public ThroneRoomPlayer player;
    public ThroneRoomBoss boss;
    public Transform preparationAltar;
    public ThroneRoomEntryGate entryGate;

    [Header("Standalone route setup")]
    [Range(0, 3)] public int fragmentsCollected = 3;
    [Range(0f, 100f)] public float startingCorruption = 22f;
    [Range(0f, 100f)] public float fallenThreshold = 80f;
    public bool preBossPermanentFallen;

    public bool FinalArenaLocked { get; private set; }
    public bool AcceptedPower { get; private set; }
    public bool StanceChosen { get; private set; }
    public bool IsEnding => stage == ChapterStage.Ending;
    public float EffectiveCorruption => Mathf.Clamp(startingCorruption + pendingCorruption, 0f, 100f);

    float pendingCorruption;
    float messageTimer;
    bool lockConfirmationOpen;
    bool returningToCombat;
    float duelFade;
    int interactionOpenedFrame=-1,lastAdvanceFrame=-1;
    ThroneRoomCamera chapterCamera;
    public bool IsAltarInteraction => lockConfirmationOpen || stage==ChapterStage.FinalDialogue || returningToCombat;
    public bool InteractionLocksPlayer => stage == ChapterStage.Defeated
        || IsEnding || IsOpeningDialogue || IsAltarInteraction || IsAwakeningCinematic
        || Time.frameCount == interactionOpenedFrame || (chapterCamera != null && chapterCamera.IsTransitioning);
    int loreCluesRead;
    string message = "The mentor waits beneath the throne.";
    string endingTitle = "";

    void Start()
    {
        if (player == null) player = FindObjectOfType<ThroneRoomPlayer>();
        if (boss == null) boss = FindObjectOfType<ThroneRoomBoss>();
        if (player != null) player.director = this;
        if (boss != null)
        {
            boss.director = this;
            boss.player = player;
            boss.enabled = true;
        }
        if(preparationAltar!=null && preparationAltar.GetComponent<ThroneRoomAltarGlow>()==null)
            preparationAltar.gameObject.AddComponent<ThroneRoomAltarGlow>();
        chapterCamera=Camera.main!=null?Camera.main.GetComponent<ThroneRoomCamera>():null;
        duelKey = CreateDuelLight("Arena Key Light", new Vector3(-3.8f, 4.6f, -3.3f),
            new Vector3(0f, 1.2f, 1.8f), new Color(1f, 0.76f, 0.56f), 86f);
        duelRim = CreateDuelLight("Arena Rim Light", new Vector3(4.9f, 3.5f, 4.2f),
            new Vector3(0f, 1.35f, -1f), new Color(0.52f, 0.71f, 1f), 96f);
        atmosphere = ThroneRoomAtmosphere.Create(transform);
        if (preBossPermanentFallen || startingCorruption >= fallenThreshold) startingCorruption = 100f;
        if (entryGate != null) entryGate.SetClosed(false, immediate: true);
        if (stage == ChapterStage.Preparation) BeginPreparation();
    }

    float retryAvailableAt;
    Light duelKey, duelRim;
    ThroneRoomAtmosphere atmosphere;
    float duelLightBlend;

    Light CreateDuelLight(string name, Vector3 position, Vector3 target, Color color, float angle)
    {
        var lamp = new GameObject(name).AddComponent<Light>();
        lamp.transform.SetParent(transform, false);
        lamp.transform.SetPositionAndRotation(position, Quaternion.LookRotation(target - position));
        lamp.type = LightType.Spot;
        lamp.range = 16f;
        lamp.spotAngle = angle;
        lamp.color = color;
        lamp.intensity = 0f;
        lamp.enabled = false;
        return lamp;
    }

    void UpdateDuelLighting()
    {
        float target = stage == ChapterStage.BossFight || stage == ChapterStage.Defeated ? 1f : 0f;
        duelLightBlend = Mathf.MoveTowards(duelLightBlend, target, Time.unscaledDeltaTime * 1.8f);
        duelKey.intensity = 1.75f * duelLightBlend;
        duelRim.intensity = 2.1f * duelLightBlend;
        duelKey.enabled = duelRim.enabled = duelLightBlend > 0f;
    }

    void Update()
    {
        if (openingDialoguePending && stage != ChapterStage.Preparation) EndOpeningDialogue();
        UpdateDuelLighting();
        if (atmosphere != null)
            atmosphere.UpdatePhase(stage == ChapterStage.BossFight || stage == ChapterStage.Defeated,
                boss != null && boss.CurrentPhase == ThroneRoomBoss.Phase.BloodAwakening
                    && (!IsAwakeningCinematic || awakening.HasErupted));
        if (stage == ChapterStage.Ending)
        {
            if (endingCinematicQueued) StartEndingCinematic();
            return;
        }
        if (stage == ChapterStage.Defeated)
        {
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)) RetryDuel();
            return;
        }
        messageTimer -= Time.deltaTime;

        if(returningToCombat || Time.frameCount==interactionOpenedFrame)return;
        if(chapterCamera!=null && chapterCamera.IsTransitioning)return;
        if (IsOpeningDialogue || stage == ChapterStage.FinalDialogue)
        {
            UpdateMentorDialogue();
            return;
        }
        if(stage==ChapterStage.Preparation)
        {
            if (!lockConfirmationOpen && !FinalArenaLocked && entryGate != null && player != null)
                entryGate.OpenOnApproach(player.transform.position);
            if(lockConfirmationOpen && Input.GetKeyDown(KeyCode.Escape))CancelAltarInspection();
            else if(lockConfirmationOpen && Input.GetKeyDown(KeyCode.E))TryBeginFinale(player);
        }
    }

    public void CancelAltarInspection()
    {
        if(stage!=ChapterStage.Preparation||!lockConfirmationOpen)return;
        lockConfirmationOpen=false;
        finaleSaveError = null;
        if(chapterCamera!=null)chapterCamera.ExitAltarView();
        ShowMessage("The return route remains open. You can still prepare.");
    }

    System.Collections.IEnumerator ReturnToCombat(bool showPact = false)
    {
        returningToCombat=true;
        yield return FadeDuel(duelFade, 1f, 0.35f);
        stage = ChapterStage.BossFight;
        boss.GetComponent<ThroneRoomPresentation>().StandInArena();
        player.FaceMentor(boss.transform);
        if (showPact)
        {
            player.GetComponent<ThroneRoomPresentation>().BeginBloodPactTransfer();
            if (chapterCamera != null) chapterCamera.ShowBloodPact();
            yield return null;
            yield return FadeDuel(1f, 0f, 0.28f);
            yield return new WaitForSecondsRealtime(2.02f);
            yield return FadeDuel(0f, 1f, 0.23f);
        }
        if (chapterCamera != null) chapterCamera.ShowStandoff(boss.transform);
        yield return null;
        yield return FadeDuel(1f, 0f, 0.55f);
        yield return new WaitForSecondsRealtime(1.2f);
        if (chapterCamera != null)
        {
            chapterCamera.EndStandoff();
            while (chapterCamera.IsTransitioning) yield return null;
        }
        returningToCombat = false;
        if (player.blood < ThroneRoomPlayer.BloodDashCost)
            player.GainBlood(ThroneRoomPlayer.BloodDashCost - player.blood);
        if(boss!=null)boss.BeginCombat();
        ShowDuelOpening();
    }

    void ShowDuelOpening()
    {
        var line = AcceptedPower
            ? FallenBeforeDialogue
                ? ("You know what the blood can take. Now see what it can give.", "Duel/AcceptFallen")
                : ("You understand now. Let me show you what our strength can do.", "Duel/Accept")
            : FallenBeforeDialogue
                ? ("Still holding to that vow? You know what the blood has taken.", "Duel/RefuseFallen")
                : ("Then prove your old vows can survive this power.", "Duel/Refuse");
        ShowSpokenMessage(line.Item1, Elias, line.Item2);
    }

    System.Collections.IEnumerator FadeDuel(float from, float to, float duration)
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < duration)
        {
            duelFade = Mathf.SmoothStep(from, to, (Time.unscaledTime - start) / duration);
            yield return null;
        }
        duelFade = to;
    }

    public void TryBeginFinale(ThroneRoomPlayer caller)
    {
        if (caller == null || stage != ChapterStage.Preparation || IsOpeningDialogue || returningToCombat
            || Time.frameCount == interactionOpenedFrame || Time.frameCount == lastAdvanceFrame) return;
        if(chapterCamera!=null && chapterCamera.IsTransitioning)return;
        lastAdvanceFrame=Time.frameCount;

        if (preparationAltar == null || Vector3.Distance(caller.transform.position, preparationAltar.position) > 3.4f)
        {
            ShowMessage("Move close to the preparation altar to inspect it.");
            return;
        }

        if (!lockConfirmationOpen)
        {
            StopChapterVoice();
            lockConfirmationOpen = true;
            interactionOpenedFrame=Time.frameCount;
            caller.SuspendForAltar();
            if(chapterCamera!=null)chapterCamera.EnterAltarView(preparationAltar);
            return;
        }

        if (!SaveFinale(CaptureFinale(FinaleStance.Undecided))) return;
        FinalArenaLocked = true;
        if (entryGate != null) entryGate.SetClosed(true);
        lockConfirmationOpen = false;
        stage = ChapterStage.FinalDialogue;
        dialogueLine = 0;
        interactionOpenedFrame = Time.frameCount;
        FrameFinalDialogue();
    }

    public bool TryInspectNearbyLore(ThroneRoomPlayer caller)
    {
        if (stage != ChapterStage.Preparation || caller == null || InteractionLocksPlayer) return false;
        ThroneRoomLoreMarker nearest = null;
        float nearestDistance = float.MaxValue;
        ThroneRoomLoreMarker[] markers = FindObjectsOfType<ThroneRoomLoreMarker>();
        foreach (ThroneRoomLoreMarker marker in markers)
        {
            if (marker == null || !marker.CanReadFrom(caller.transform)) continue;
            float distance = Vector3.Distance(caller.transform.position, marker.transform.position);
            if (distance < nearestDistance)
            {
                nearest = marker;
                nearestDistance = distance;
            }
        }
        if (nearest == null) return false;

        if (!nearest.HasBeenRead)
        {
            nearest.MarkRead();
            loreCluesRead++;
            ShowSpokenMessage(nearest.text, nearest.title, "Lore/" + nearest.markerId);
        }
        else
        {
            ShowMessage("You have already studied: " + nearest.title + ".");
        }
        return true;
    }

    public void AddPendingCorruption(float amount)
    {
        if (FallenBeforeDialogue) return;
        pendingCorruption = Mathf.Clamp(pendingCorruption + amount, 0f, 100f - startingCorruption);
        if (EffectiveCorruption >= fallenThreshold)
            ShowMessage("Corruption critical. Another blood act may make the change permanent.");
    }

    public void ShowMessage(string text, string speaker = null)
    {
        message = text;
        messageSpeaker = speaker;
        messageTimer = Mathf.Clamp(1.2f + text.Length / 19f, 4.5f, 12f);
    }

    public void HandlePlayerDefeated(ThroneRoomPlayer defeatedPlayer)
    {
        if (stage != ChapterStage.BossFight || defeatedPlayer != player) return;
        StopChapterVoice();
        stage = ChapterStage.Defeated;
        retryAvailableAt = Time.unscaledTime + 0.7f;
        pendingCorruption = 0f;
        defeatedPlayer.StopAllCoroutines();
        if (boss != null) boss.EndCombatOnDefeat();
        foreach (var bolt in FindObjectsOfType<ThroneRoomSilverBolt>()) Destroy(bolt.gameObject);
    }

    void RetryDuel()
    {
        if (stage != ChapterStage.Defeated || Time.unscaledTime < retryAvailableAt) return;
        player.ResetForRetry();
        boss.ResetForRetry();
        player.FaceMentor(boss.transform);
        stage = ChapterStage.BossFight;
        ShowDuelOpening();
    }

    public void ResolveVictory()
    {
        if (stage != ChapterStage.BossFight || !StanceChosen || boss == null || boss.IsAlive) return;
        StopChapterVoice();
        bool fallenAfterCommit = FallenBeforeDialogue || EffectiveCorruption >= fallenThreshold;
        FinaleEnding ending = FinaleEnding.TooLate;
        if (!FallenBeforeDialogue && AcceptedPower) ending = FinaleEnding.Inheritance;
        else if (!fallenAfterCommit && fragmentsCollected == 3) ending = FinaleEnding.Humanity;
        pendingVictory = CaptureFinale(AcceptedPower ? FinaleStance.Accept : FinaleStance.Reject, ending, fallenAfterCommit);
        stage = ChapterStage.Ending;
        player.StopAllCoroutines();
        foreach (var bolt in FindObjectsOfType<ThroneRoomSilverBolt>()) Destroy(bolt.gameObject);
        SaveVictory();
    }

    bool showControls;

    void OnGUI()
    {
        if (IsAwakeningCinematic)
        {
            DrawAwakeningCinematic();
            return;
        }
        if (returningToCombat || arrivalSequence != null)
        {
            var screen = new Rect(0f, 0f, Screen.width, Screen.height);
            Fill(screen, new Color(0f, 0f, 0f, duelFade));
            if (arrivalSequence != null) DrawFinalPartTitle(screen);
            return;
        }
        if (IsOpeningDialogue || stage == ChapterStage.FinalDialogue)
        {
            DrawMentorDialogue();
            return;
        }
        if (lockConfirmationOpen)
        {
            DrawAltarConfirmation();
            return;
        }
        if (stage == ChapterStage.Ending)
        {
            DrawFinaleEnding();
            return;
        }
        if (Event.current.type == EventType.KeyDown && Event.current.keyCode == KeyCode.H) showControls = !showControls;
        Matrix4x4 oldMatrix = GUI.matrix;
        float scale = Mathf.Min(Screen.width / 1600f, Screen.height / 900f);
        GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
        float width = Screen.width / scale, height = Screen.height / scale;
        bool duel = stage == ChapterStage.BossFight && boss != null;
        GUIStyle small = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true, normal = { textColor = new Color(0.78f, 0.8f, 0.83f) } };
        if (stage == ChapterStage.Defeated)
        {
            Panel(new Rect(0, 0, width, height), 0.72f);
            GUI.matrix = oldMatrix;
            bool lostInBloodPhase = boss != null && boss.CurrentPhase == ThroneRoomBoss.Phase.BloodAwakening;
            Rect actions = lostInBloodPhase
                ? DrawCaption("Defeated", "Dash across the red line with Q, then get close and attack with J.", Screen.height * 0.26f, 1)
                : DrawCaption(null, "Defeated", Screen.height * 0.38f, 1);
            GUI.enabled = Time.unscaledTime >= retryAvailableAt;
            float buttonWidth = Mathf.Min(actions.width, CaptionButtonWidth);
            if (DrawCaptionButton(new Rect(actions.center.x - buttonWidth * 0.5f, actions.y, buttonWidth, CaptionButtonHeight),
                "Enter  ·  Retry duel")) RetryDuel();
            GUI.enabled = true;
            return;
        }
        if (duel) DrawDuelHud(width, height, scale);
        if (!duel && player != null)
        {
            Panel(new Rect(24, 24, 252, 114), 0.63f);
            CompactMeter(new Rect(38, 36, 220, 16), player.health, player.maxHealth, new Color(0.55f, 0.12f, 0.14f));
            GUI.Label(new Rect(40, 56, 112, 22), "HP  " + player.health + "/" + player.maxHealth, small);
            CompactMeter(new Rect(38, 82, 220, 9), player.blood, player.maxBlood, new Color(0.31f, 0.38f, 0.57f));
            GUI.Label(new Rect(40, 96, 215, 22), "BP " + player.blood + "   ·   Corruption " + Mathf.CeilToInt(EffectiveCorruption) + "/" + fallenThreshold, small);
        }
        if (stage == ChapterStage.Preparation)
            GUI.Label(new Rect(width - 330, 28, 305, 52), "Final preparation\nCure fragments  " + fragmentsCollected + "/3  ·  Return route open", small);
        GUI.Label(new Rect(width - 145, height - 34, 125, 22), "H  ·  Controls", small);
        if (showControls && !InteractionLocksPlayer)
        {
            Panel(new Rect(24, height - 154, 500, 114), 0.88f);
            GUI.Label(new Rect(42, height - 143, 466, 94), "WASD · Move / Strafe     J · Melee / Chain     F · Deflect\nK · Silver Bolt     Space · Dodge     Shift · Jump / J in air\nTab · Lock     RMB drag · Camera     Wheel · Zoom\nQ / R · Blood skills     E · Interact", small);
        }
        GUI.matrix = oldMatrix;
        if (duel) DrawCombatPrompts(scale);
        else if (stage == ChapterStage.Preparation && player != null && preparationAltar != null
            && Vector3.Distance(player.transform.position, preparationAltar.position) < 3.4f)
            DrawAltarHint();

        DrawChapterMessage(duel, scale);
    }

    void ChooseStance(bool accepted)
    {
        if (StanceChosen || !IsAwaitingStance || Time.frameCount == interactionOpenedFrame) return;
        if (!SaveFinale(CaptureFinale(accepted ? FinaleStance.Accept : FinaleStance.Reject))) return;
        StopChapterVoice();
        AcceptedPower = accepted;
        StanceChosen = true;
        StartCoroutine(ReturnToCombat(accepted));
    }

    static void Panel(Rect rect, float alpha)
    {
        Color previous = GUI.color;
        GUI.color = new Color(0.035f, 0.039f, 0.047f, alpha);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = previous;
    }

    static void CompactMeter(Rect rect, float value, float maximum, Color fill)
    {
        Panel(rect, 0.9f);
        Color previous = GUI.color;
        GUI.color = fill;
        GUI.DrawTexture(new Rect(rect.x + 1, rect.y + 1, (rect.width - 2) * Mathf.Clamp01(value / Mathf.Max(1f, maximum)), rect.height - 2), Texture2D.whiteTexture);
        GUI.color = previous;
    }

}
