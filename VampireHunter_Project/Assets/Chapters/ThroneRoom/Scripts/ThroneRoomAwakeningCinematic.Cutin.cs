using UnityEngine;

namespace VampireHunter.Finale
{

sealed partial class ThroneRoomAwakeningCinematic
{
    const float PortraitStart = 1.40f;
    const float FirstLineStart = 1.64f;
    const float SecondLineStart = 3.43f;
    const float TitleStart = 5.21f;
    const string FirstLine = "I taught you the sword.";
    const string SecondLine = "The blood taught me more.";

    readonly AudioClip[] voiceLines = new AudioClip[2];
    AudioSource voice;
    Material portraitMaterial;
    int nextLine;

    public string Subtitle
    {
        get
        {
            if (elapsed < FirstLineStart || elapsed >= TitleStart) return null;
            return elapsed < SecondLineStart ? FirstLine : SecondLine;
        }
    }

    public float TitleOpacity => Ramp(TitleStart, TitleStart + 0.17f) * (1f - Ramp(Impact - 0.14f, Impact + 0.06f));
    public float PortraitStrength => Ramp(PortraitStart, PortraitStart + 0.19f) * (1f - Ramp(Reveal - 0.17f, Reveal + 0.10f));

    public Material PortraitMaterial
    {
        get
        {
            if (portraitMaterial == null) return null;
            portraitMaterial.SetFloat("_Strength", PortraitStrength);
            portraitMaterial.SetFloat("_Beat", Mathf.Exp(-15f * Mathf.Abs(elapsed - (PortraitStart + 0.10f))));
            portraitMaterial.SetFloat("_ShotTime", elapsed);
            return portraitMaterial;
        }
    }

    void FramePortrait(Transform actor)
    {
        float move = Ramp(PortraitStart, TitleStart);
        Vector3 face = mentor.EndingMouth;
        Vector3 from = face - actor.right * Mathf.Lerp(0.67f, 0.55f, move)
            + actor.forward * Mathf.Lerp(1.23f, 1.07f, move) + Vector3.up * Mathf.Lerp(0.12f, 0.09f, move);
        Vector3 aim = face + Vector3.up * 0.092f - actor.right * 0.065f;
        cameraRig.FrameAwakening(from, aim, Mathf.Lerp(36f, 34f, move));
    }

    void BuildCutInVoice()
    {
        Shader shader = Resources.Load<Shader>("Combat/AwakeningPortrait");
        if (shader != null) portraitMaterial = new Material(shader);
        voiceLines[0] = Resources.Load<AudioClip>("Combat/EliasAwakening/Blade");
        voiceLines[1] = Resources.Load<AudioClip>("Combat/EliasAwakening/Blood");
        voice = ThroneRoomVoice.MakeSource(set.transform, "Awakening dialogue");
    }

    void UpdateCutInVoice()
    {
        float duck = Ramp(FirstLineStart - 0.16f, FirstLineStart) * (1f - Ramp(TitleStart, Reveal));
        audioSource.volume = 1f - 0.62f * duck;
        if (nextLine >= voiceLines.Length) return;
        float cue = nextLine == 0 ? FirstLineStart : SecondLineStart;
        if (elapsed < cue) return;

        ThroneRoomVoice.Play(voice, voiceLines[nextLine++], elapsed - cue);
    }
}
}
