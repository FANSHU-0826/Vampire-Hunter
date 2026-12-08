using UnityEngine;
using VampireCombatTest;

namespace VampireHunter.Crypt
{
    [DefaultExecutionOrder(-30)]
    public sealed class CryptCombatReceiver:MonoBehaviour,ICombatReceiver
    {
        public CryptElite elite;
        CombatFighter proxy;
        void Awake(){proxy=GetComponent<CombatFighter>();proxy.externalReceiver=this;}
        void OnDisable(){if(proxy)proxy.health=0;}
        void Update(){proxy.health=GetComponent<DemoEnemy>().Health;}
        public bool Receive(CombatFighter attacker,float damage,bool heavy,bool unblockable)
        {
            if(!elite.chapter.progress.InCombat)return false;
            int hp=GetComponent<DemoEnemy>().Health;elite.ReceiveBasicHit(Mathf.CeilToInt(damage));
            proxy.health=GetComponent<DemoEnemy>().Health;
            bool damaged=proxy.health<hp;
            if(damaged)attacker.arena.Feedback(elite.transform.position+Vector3.up,false);
            return damaged;
        }
        public void Stagger(bool parry){if(parry)elite.Parried();}
    }
}
