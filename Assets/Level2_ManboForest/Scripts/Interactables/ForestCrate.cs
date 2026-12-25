using UnityEngine;

namespace Level2ManboForest
{
    public sealed class ForestCrate : CombatTestDummy
    {
        bool falling;
        float elapsed;
        public override void ReceiveHit(int comboStep, int hitDamage = 1) { }
        public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
        {
            if (falling || direction < 1) return;
            Debug.Log("[Forest] Crate pushed");
            falling = true;
            colliders[0].enabled = false;
        }

        protected override void FixedUpdate()
        {
            if (!falling) return;
            elapsed += Time.fixedDeltaTime;
            float t = Mathf.Max(0,elapsed-.25f);
            transform.position = startPosition + new Vector3(Mathf.Min(2.45f,elapsed*5.4f),-14.715f*t*t,0);
            if (t <= 0) return;
            Vector2 center = transform.position;
            foreach (var c in Physics2D.OverlapBoxAll(center,Vector2.one,0,1<<7))
            {
                var enemy = c.GetComponentInParent<XuEnemyAgent>();
                if (!enemy || enemy.isEliteFenced || enemy.IsDead) continue;
                enemy.DefeatByFallingBarrel();
                Debug.Log("[Forest] Crate hit " + enemy.name);
                Destroy(gameObject);
                return;
            }
            if (Physics2D.OverlapBox(center,Vector2.one*.98f,0,1<<6) || center.y < -1)
                Destroy(gameObject);
        }
    }
}
