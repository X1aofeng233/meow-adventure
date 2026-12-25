using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Spawns from one of the 6 bushes, places a JungleBomb and spends 1.2s lighting it, then flees.
    /// Killed in 1 claw hit -> leaves Dud bomb.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class BombMinion : CombatTestDummy
    {
        public float lightDuration = 1.2f;
        public float fleeSpeed = 7.5f;
        public float despawnEdgeX = 14.5f;

        private JungleBomb myBomb;
        private float elapsed;
        private bool fleeing;
        private int fleeDir = 1;
        private TextMesh label;

        protected override void Awake()
        {
            hitsToDefeat = 1;
            fallBelowY = -8f;
            gameObject.layer = 7; // Enemy layer
            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
                if (visual == null)
                {
                    visual = gameObject.AddComponent<SpriteRenderer>();
                    Sprite art = Resources.Load<Sprite>("Level2Art/BombMinion");
                    visual.sprite = art != null ? art : Level2SpriteFactory.GetSquare();
                    visual.sortingOrder = 12;
                }
            }
            originalColor = Color.white;
            visual.color = originalColor;
            base.Awake();
            CreateLabel();
        }

        private void CreateLabel()
        {
            GameObject go = new GameObject("MinionLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.65f, 0f);
            label = go.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 22;
            label.characterSize = 0.08f;
            label.color = Color.yellow;
            label.text = "炸弹小怪";
        }

        public void Initialize(JungleBomb bomb)
        {
            myBomb = bomb;
            fleeDir = transform.position.x >= 0f ? 1 : -1;
        }

        public override void ReceiveHit(int comboStep, int hitDamage = 1)
        {
            if (IsDead) return;
            base.ReceiveHit(comboStep, hitDamage);
            if (IsDead)
            {
                if (!fleeing && myBomb != null)
                {
                    myBomb.SetDud();
                }
                Destroy(gameObject, 0.1f);
            }
        }

        protected override void Update()
        {
            base.Update();
            if (IsDead) return;

            if (!fleeing)
            {
                elapsed += Time.deltaTime;
                if (label != null) label.text = "点火 " + Mathf.Max(0f, lightDuration - elapsed).ToString("F1") + "s";
                if (elapsed >= lightDuration)
                {
                    fleeing = true;
                    if (myBomb != null) myBomb.SetLitByMinion();
                    if (label != null) label.text = "逃跑!";
                }
            }
            else
            {
                elapsed += Time.deltaTime;
                if (elapsed > lightDuration + 3f || Mathf.Abs(transform.position.x) > despawnEdgeX)
                {
                    Destroy(gameObject);
                }
            }
        }

        protected override void FixedUpdate()
        {
            if (IsDead || body == null) return;
            if (fleeing)
            {
                body.velocity = new Vector2(fleeDir * fleeSpeed, body.velocity.y);
            }
            else
            {
                body.velocity = new Vector2(0f, body.velocity.y);
            }
        }
    }
}
