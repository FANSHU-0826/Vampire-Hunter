using UnityEngine;

public partial class ThroneRoomDirector
{
    AudioSource chapterVoice;
    string voicedMessage, voicedSpeaker;

    void PlayChapterLine(string cue)
    {
        voicedMessage = voicedSpeaker = null;
        if (chapterVoice == null) chapterVoice = ThroneRoomVoice.MakeSource(transform, "Chapter dialogue");
        ThroneRoomVoice.Play(chapterVoice, ThroneRoomVoice.Load(cue));
    }

    void SpeakCurrentDialogue()
    {
        PlayChapterLine(CurrentDialogueLine.cue);
    }

    void ShowSpokenMessage(string text, string speaker, string cue)
    {
        ShowMessage(text, speaker);
        PlayChapterLine(cue);
        if (chapterVoice.clip == null) return;
        voicedMessage = text;
        voicedSpeaker = speaker;
        messageTimer = Mathf.Max(messageTimer, chapterVoice.clip.length + 0.2f);
    }

    void StopChapterVoice()
    {
        if (chapterVoice != null) chapterVoice.Stop();
        voicedMessage = voicedSpeaker = null;
    }

    void DrawChapterMessage(bool duel, float scale)
    {
        if (duel && DeflectPromptVisible) return;
        float bottom = duel ? Mathf.Max(CaptionInset, 70f * scale) : CaptionInset;
        if (voicedMessage != null && chapterVoice != null && chapterVoice.isPlaying)
            DrawCaption(voicedSpeaker, voicedMessage, bottom);
        else if (messageTimer > 0f)
            DrawCaption(messageSpeaker, message, bottom);
    }
}
