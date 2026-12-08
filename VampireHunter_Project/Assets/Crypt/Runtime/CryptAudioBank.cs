using System;
using UnityEngine;
namespace VampireHunter.Crypt
{
    // Local chapter bank. Existing repository movement clips take priority over new downloads.
    public sealed class CryptAudioBank:ScriptableObject
    {
        [Serializable] public sealed class Entry
        {
            public string id;
            public AudioClip[] clips;
            public float gain=1;
        }
        public AudioClip[] repositorySteps;
        public AudioClip repositoryLanding,ambience,fire;
        public Entry[] cues;
        public Entry Find(string id)=>Array.Find(cues,x=>x.id==id);
    }
}
