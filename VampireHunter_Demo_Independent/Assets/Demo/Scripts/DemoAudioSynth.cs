using UnityEngine;

public static class DemoAudioSynth
{
    public static AudioClip Create(string name, float seconds, float pitch, float noise, bool loop)
    {
        const int rate = 16000;
        int count = Mathf.RoundToInt(rate*seconds);
        var samples = new float[count];
        var random = new System.Random(name.Length*811);
        float filtered = 0;
        for (int i=0;i<count;i++) {
            float t = (float)i/rate;
            float u = t/seconds;
            float sine = Mathf.Sin(2*Mathf.PI*pitch*t);
            filtered = Mathf.Lerp(filtered, (float)(random.NextDouble()*2-1),loop ? .024f : .17f);
            float tone = .5f*sine + .21f*Mathf.Sin(2*Mathf.PI*pitch*1.5f*t) +
                .12f*Mathf.Sin(2*Mathf.PI*pitch*2*t);
            float envelope = loop ? Mathf.Pow(Mathf.Sin(Mathf.PI*u),.4f) : Mathf.Min(1,t/.019f)*Mathf.Exp(-4.1f*u)*(1-u);
            samples[i] = (tone*(1-noise) + filtered*noise*2) * envelope*.57f;
        }
        var clip = AudioClip.Create(name,count,1,rate,false);
        clip.SetData(samples,0);
        return clip;
    }

}
