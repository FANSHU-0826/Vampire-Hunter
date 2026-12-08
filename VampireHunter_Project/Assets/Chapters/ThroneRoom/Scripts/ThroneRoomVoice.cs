using UnityEngine;

namespace VampireHunter.Finale
{

static class ThroneRoomVoice
{
    internal static AudioSource MakeSource(Transform parent, string name)
    {
        var source = new GameObject(name).AddComponent<AudioSource>();
        source.transform.SetParent(parent, false);
        source.playOnAwake = false;
        source.spatialBlend = 0f;
        source.priority = 32;
        return source;
    }

    internal static AudioClip Load(string cue) => Resources.Load<AudioClip>("Voice/" + cue);

    internal static void Play(AudioSource source, AudioClip clip, float offset = 0f)
    {
        source.Stop();
        source.clip = clip;
        if (clip == null || offset >= clip.length) return;
        source.time = Mathf.Max(0f, offset);
        source.Play();
    }
}
}
