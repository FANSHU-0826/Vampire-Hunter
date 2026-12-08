using UnityEngine;

namespace VampireHunter.Finale
{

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
        if (voicedMessage != null && chapterVoice != null && chapterVoice.isPlaying)
        {
            float bottom = Mathf.Max(CaptionInset, 102f * scale);
            DrawCaption(voicedSpeaker, voicedMessage, bottom);
        }
        else if (messageTimer > 0f && !string.IsNullOrEmpty(message))
        {
            if (!string.IsNullOrEmpty(messageSpeaker))
                DrawCaption(messageSpeaker, message, Mathf.Max(CaptionInset, 102f * scale));
            else
                DrawPrompt(message, Screen.width * 0.5f, Screen.height - Mathf.Max(94f * scale, 78f), Ivory);
        }
    }
}
}
