using UnityEngine;

namespace Meow05
{
    // Only the controller's real melee overlap can open a clasp or damage the cat.
    public sealed class SignalTarget : CombatTestDummy
    {
        public StarFinale fight;
        public bool isClasp;
        public override void ResetForTest()
        {
            if(fight&&fight.RestoringHealth)return;
            base.ResetForTest();
        }
        public override void ReceiveHit(int comboStep,int hitDamage=1)
        {
            if(comboStep>0 && fight && enabled)fight.Strike(this,hitDamage);
        }
        public override void Push(int direction,float speed,float upSpeed,PlayerExtraActions source){}
        protected override void Update(){} // The encounter controls animation and visibility.
    }
}
