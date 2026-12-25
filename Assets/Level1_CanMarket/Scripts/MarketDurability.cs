using UnityEngine;

namespace Level1CanMarket
{
    // XuEnemyAgent.Awake applies workshop defaults. Restore the market table after Awake.
    public class MarketDurability : MonoBehaviour
    {
        public int hits;
        public bool trainingEnemy;
        void Start()
        {
            var agent=GetComponent<XuEnemyAgent>();
            agent.hitsToDefeat=hits;
            agent.ResetForTest();
            if(name=="E01_PushTarget")
            {
                // Prevent friction from leaving the training target balanced on the lip.
                GetComponent<Rigidbody2D>().sharedMaterial = new PhysicsMaterial2D("MarketTraining"){friction=0};
                agent.pushSlowdown=9;
            }
        }
    }
}
