using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Jungle Bomb for Boss LaoWu arena:
    /// - Lit by minion: explodes in 2.5s (radius 1.8U, damages player only).
    /// - Dud (minion killed in 1.2s): safe until player hits with J (launches 4.5U, 1.5s fuse after landing)
    ///   or pushes with K (slides 3.0U along platform / drops off ledge).
    /// - Player-triggered bomb hitting Boss deals 90 fixed damage + stuns airborne Boss 2.0s + 20 Cat Energy.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CircleCollider2D))]
    public class JungleBomb : CombatTestDummy, IDamageable
    {
        public enum BombState
        {
            BeingLit,
            LitByMinion,
            Dud,
            PlayerArmed
        }

        [Header("Bomb Settings")]
        public float explosionRadius = 1.8f;
        public float minionFuseSeconds = 2.5f;
        public float playerLandedFuseSeconds = 1.5f;
        public float launchDistanceJ = 4.5f;
        public float pushDistanceK = 3.0f;
        public int bossDamage = 90;
        public float bossHitEnergyReward = 20f;

        [SerializeField] private BombState state = BombState.BeingLit;
        private float fuseTimer;
        private bool landedAfterPlayerHit;
        private bool exploded;
        private TextMesh label;

        public BombState State { get { return state; } }
        public bool IsDud { get { return state == BombState.Dud; } }
        public bool IsPlayerArmed { get { return state == BombState.PlayerArmed; } }

        protected override void Awake()
        {
            hitsToDefeat = 999;
            fallBelowY = -8f;
            pushSlowdown = 10f;
            gameObject.layer = 7; // Enemy layer so Hajimi J/K hits it natively
            gameObject.tag = "Bomb";

            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
                if (visual == null)
                {
                    visual = gameObject.AddComponent<SpriteRenderer>();
                    Sprite art = Resources.Load<Sprite>("Level2Art/JungleBomb");
                    visual.sprite = art != null ? art : Level2SpriteFactory.GetCircle();
                    visual.sortingOrder = 11;
                }
            }
            base.Awake();
            CreateLabel();
            UpdateAppearance();
        }

        private void CreateLabel()
        {
            GameObject go = new GameObject("BombLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 0.55f, 0f);
            label = go.AddComponent<TextMesh>();
            label.anchor = TextAnchor.MiddleCenter;
            label.alignment = TextAlignment.Center;
            label.fontSize = 24;
            label.characterSize = 0.08f;
            label.color = Color.white;
        }

        public void SetLitByMinion()
        {
            if (exploded) return;
            state = BombState.LitByMinion;
            fuseTimer = minionFuseSeconds;
            UpdateAppearance();
        }

        public void SetDud()
        {
            if (exploded) return;
            state = BombState.Dud;
            fuseTimer = 0f;
            UpdateAppearance();
        }

        public override void ReceiveHit(int comboStep, int hitDamage = 1)
        {
            if (exploded || state != BombState.Dud) return;
            HajimiPlayerController player = FindObjectOfType<HajimiPlayerController>();
            int dir = player != null ? player.Facing : 1;
            LaunchByPlayerJ(dir);
        }

        public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
        {
            if (exploded || state != BombState.Dud) return;
            state = BombState.PlayerArmed;
            landedAfterPlayerHit = false;
            fuseTimer = playerLandedFuseSeconds;
            lastPusher = source;
            if (body != null)
            {
                // Slide ~3.0U along platform with pushSlowdown=10: v^2/(2*a)=3 => v≈7.75
                body.velocity = new Vector2(direction * Mathf.Sqrt(2f * pushSlowdown * pushDistanceK), 1.2f);
            }
            UpdateAppearance();
        }

        private void LaunchByPlayerJ(int direction)
        {
            state = BombState.PlayerArmed;
            landedAfterPlayerHit = false;
            fuseTimer = playerLandedFuseSeconds;
            if (body != null)
            {
                // Arc launch ~4.5U horizontally
                body.velocity = new Vector2(direction * 8.2f, 5.2f);
            }
            UpdateAppearance();
        }

        public void TakeDamage(int damage, Vector2 knockback, bool isTerrainKill = false, bool isBomb = false)
        {
            if (state == BombState.Dud)
            {
                LaunchByPlayerJ(knockback.x >= 0f ? 1 : -1);
            }
        }

        public void DetonateOnBoss(BossLaoWuController boss, bool fromDiveSlam = false)
        {
            if (exploded) return;
            exploded = true;
            if (boss != null && !boss.IsDead)
            {
                boss.TakeBombHit(bossDamage, fromDiveSlam);
                PlayerExtraActions extra = FindObjectOfType<PlayerExtraActions>();
                if (extra != null) extra.AddEnergy(bossHitEnergyReward);
            }
            SpawnExplosionVisual(new Color(1f, 0.55f, 0.1f, 0.75f));
            Destroy(gameObject);
        }

        protected override void Update()
        {
            if (exploded) return;
            if (transform.position.y < fallBelowY)
            {
                Destroy(gameObject);
                return;
            }

            if (state == BombState.LitByMinion)
            {
                fuseTimer -= Time.deltaTime;
                if (label != null) label.text = "引信 " + Mathf.Max(0f, fuseTimer).ToString("F1") + "s";
                if (visual != null)
                {
                    float blink = Mathf.PingPong(Time.time * 12f, 1f);
                    visual.color = Color.Lerp(new Color(0.9f, 0.25f, 0.15f), Color.yellow, blink);
                }
                if (fuseTimer <= 0f) Explode(false);
            }
            else if (state == BombState.PlayerArmed)
            {
                // Check direct hit on Boss while flying/sliding
                BossLaoWuController boss = FindObjectOfType<BossLaoWuController>();
                if (boss != null && !boss.IsDead && boss.IsTargetableByBomb)
                {
                    if (Vector2.Distance(transform.position, boss.transform.position) <= explosionRadius * 0.9f)
                    {
                        DetonateOnBoss(boss, false);
                        return;
                    }
                }

                if (!landedAfterPlayerHit && body != null && Mathf.Abs(body.velocity.y) < 0.08f)
                {
                    landedAfterPlayerHit = true;
                }

                if (landedAfterPlayerHit)
                {
                    fuseTimer -= Time.deltaTime;
                    if (label != null) label.text = "爆 " + Mathf.Max(0f, fuseTimer).ToString("F1") + "s";
                }
                else if (label != null)
                {
                    label.text = "飞行中!";
                }

                if (visual != null)
                {
                    float blink = Mathf.PingPong(Time.time * 14f, 1f);
                    visual.color = Color.Lerp(new Color(0.25f, 0.85f, 1f), Color.white, blink);
                }

                if (fuseTimer <= 0f) Explode(true);
            }
            else if (state == BombState.Dud)
            {
                if (label != null) label.text = "哑火(J打/K推)";
            }
            else if (state == BombState.BeingLit)
            {
                if (label != null) label.text = "点燃中...";
            }
        }

        private void Explode(bool canDamageBoss)
        {
            if (exploded) return;
            exploded = true;

            if (canDamageBoss)
            {
                BossLaoWuController boss = FindObjectOfType<BossLaoWuController>();
                if (boss != null && !boss.IsDead && boss.IsTargetableByBomb
                    && Vector2.Distance(transform.position, boss.transform.position) <= explosionRadius + 0.5f)
                {
                    boss.TakeBombHit(bossDamage, false);
                    PlayerExtraActions extra = FindObjectOfType<PlayerExtraActions>();
                    if (extra != null) extra.AddEnergy(bossHitEnergyReward);
                }
            }
            else
            {
                // Minion-lit bomb damages ONLY player (no friendly fire to Boss/minions)
                PlayerTestHealth player = FindObjectOfType<PlayerTestHealth>();
                if (player != null && !player.IsDead
                    && Vector2.Distance(transform.position, player.transform.position) <= explosionRadius)
                {
                    player.TryTakeDamage(transform.position);
                }
            }

            SpawnExplosionVisual(canDamageBoss ? new Color(1f, 0.6f, 0.1f, 0.75f) : new Color(1f, 0.2f, 0.2f, 0.75f));
            Destroy(gameObject);
        }

        private void SpawnExplosionVisual(Color c)
        {
            GameObject fx = new GameObject("BombExplosionFX");
            fx.transform.position = transform.position;
            fx.transform.localScale = Vector3.one * (explosionRadius * 2f);
            SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
            sr.sprite = Level2SpriteFactory.GetCircle();
            sr.color = c;
            sr.sortingOrder = 25;
            Destroy(fx, 0.25f);
        }

        private void UpdateAppearance()
        {
            if (visual == null) return;
            switch (state)
            {
                case BombState.BeingLit: visual.color = new Color(1f, 0.85f, 0.65f, 1f); break;
                case BombState.LitByMinion: visual.color = new Color(1f, 0.45f, 0.35f, 1f); break;
                case BombState.Dud: visual.color = Color.white; break;
                case BombState.PlayerArmed: visual.color = new Color(0.55f, 0.95f, 1f, 1f); break;
            }
        }
    }
}
