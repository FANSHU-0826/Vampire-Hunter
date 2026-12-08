using UnityEngine;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(500)]
    public sealed class CryptCameraFeedback : MonoBehaviour
    {
        float until,strength;
        public void Kick(float amount,float duration){strength=Mathf.Max(strength,amount);until=Mathf.Max(until,Time.time+duration);}
        void LateUpdate()
        {
            if(Time.time>=until){strength=0;return;}
            transform.position+=new Vector3(Mathf.Sin(Time.time*71),Mathf.Cos(Time.time*53),0)*strength*Mathf.Clamp01((until-Time.time)*8);
        }
    }
}
