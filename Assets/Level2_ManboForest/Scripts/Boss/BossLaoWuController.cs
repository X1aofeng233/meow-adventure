using System.Collections;
using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Level 2 Boss: LaoWu Cat (B02) — Full Dual-Phase Combat Controller.
    /// Inherits CombatTestDummy so HajimiPlayer v1.1 attacks hit natively.
    /// - 780 HP total; Phase 2 transition at 390 HP (no sudden damage/speed spikes).
    /// - Phase 1: Two-Hit Claw Slash, Ground Shockwave, Leaf Stealth Bush Teleport.
    /// - Phase 2: Canopy Stealth -> Vine Swing x2 (Low/Mid/High) -> Canopy Dive Slam (+ Dud Bomb counter).
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class BossLaoWuController : CombatTestDummy, IDamageable
    {
        [Header("Boss Stats")]
        public int maxHP = 780;
        public int phase2Threshold = 390;
        public int damagePerNormalHit = 12;
        public int damagePerSuperHit = 18;
        public float moveSpeed = 3.2f;

        [Header("Arena References")]
        public Transform[] bushSpawnPoints;
        public float canopyY = 11.0f;
        public float arenaHalfWidth = 12.6f;

        private int currentHP;
        private int phase = 1;
        private int phase2CycleIndex;
        private int hpLostSinceLeafStealth;
        private int meleeRoundsSinceWave;
        private float crossFloorTimer;
        private float acrossChasmTimer;
        private bool isInvincible;
        private bool isHiddenInCanopy;
        private bool isStunned;
        private bool isPhase2Transitioning;
        private bool defeatedTriggered;
        private int facing = -1;

        private HajimiPlayerController player;
        private PlayerTestHealth playerHealth;
        private PlayerExtraActions playerExtra;
        private TextMesh statusText;
        private GameObject currentTelegraph;

        public bool IsTargetableByBomb { get { return !isInvincible && !isHiddenInCanopy && !IsDead; } }
        public override bool IsDead { get { return initialized && currentHP <= 0; } }

        protected override void Awake()
        {
            hitsToDefeat = maxHP;
            fallBelowY = -10f;
            gameObject.layer = 7; // Enemy
            gameObject.tag = "Boss";
            if (visual == null)
            {
                visual = GetComponentInChildren<SpriteRenderer>();
                if (visual == null)
                {
                    visual = gameObject.AddComponent<SpriteRenderer>();
                    Sprite art = Resources.Load<Sprite>("Level2Art/BossLaoWu");
                    visual.sprite = art != null ? art : Level2SpriteFactory.GetSquare();
                    visual.sortingOrder = 12;
                }
            }
            originalColor = Color.white;
            visual.color = originalColor;
            base.Awake();
            currentHP = maxHP;
            CreateStatusLabel();
        }

        private void CreateStatusLabel()
        {
            GameObject go = new GameObject("BossStatusLabel");
            go.transform.SetParent(transform, false);
            go.transform.localPosition = new Vector3(0f, 1.1f, 0f);
            statusText = go.AddComponent<TextMesh>();
            statusText.anchor = TextAnchor.MiddleCenter;
            statusText.alignment = TextAlignment.Center;
            statusText.fontSize = 26;
            statusText.characterSize = 0.085f;
            statusText.color = Color.white;
            statusText.text = "老吴猫 (P1)";
        }

        protected override void Start()
        {
            base.Start();
            player = FindObjectOfType<HajimiPlayerController>();
            playerHealth = FindObjectOfType<PlayerTestHealth>();
            playerExtra = FindObjectOfType<PlayerExtraActions>();
            GameEvents.RaiseBossHPChanged(currentHP, maxHP, phase);
            StartCoroutine(BossMainLoop());
        }

        public override void ReceiveHit(int comboStep, int hitDamage = 1)
        {
            if (IsDead || isInvincible || isHiddenInCanopy) return;
            bool isSuper = playerExtra != null && playerExtra.IsSuper;
            int dmg = isSuper ? damagePerSuperHit : damagePerNormalHit;
            // Reward punishing a missed dive without increasing incoming damage.
            if (isStunned && phase==2) dmg = Mathf.RoundToInt(dmg * 1.25f);
            TakeDamage(dmg, Vector2.zero, false, false);
        }

        // PitTestZone calls this on every CombatTestDummy. Boss HP is managed
        // by this controller; the base test reset would disable our collider.
        public override void DefeatByEnvironment()
        {
            if (IsDead || isHiddenInCanopy) return;
            body.position = new Vector2(transform.position.x < 0 ? -2.4f : 2.4f,.85f);
            body.velocity = Vector2.zero;
        }

        public override void Push(int direction, float speed, float upSpeed, PlayerExtraActions source)
        {
            // Boss resists normal K pushback
            if (IsDead || isInvincible || isHiddenInCanopy) return;
            flashUntil = Time.time + 0.08f;
        }

        public void TakeBombHit(int bombDamage, bool fromDiveSlam)
        {
            if (IsDead) return;
            TakeDamage(bombDamage, Vector2.zero, false, true);
            if (!IsDead && (phase == 2 || fromDiveSlam))
            {
                StartCoroutine(ApplyStunRoutine(fromDiveSlam ? 2.2f : 2.0f, fromDiveSlam ? "砸中哑火弹! 眩晕2.2s" : "被炸落! 摔晕2.0s"));
            }
        }

        public void TakeDamage(int damage, Vector2 knockback, bool isTerrainKill = false, bool isBomb = false)
        {
            if (IsDead) return;
            if (!isBomb && (isInvincible || isHiddenInCanopy)) return;

            currentHP = Mathf.Max(0, currentHP - damage);
            remainingHits = currentHP;
            hpLostSinceLeafStealth += damage;
            flashUntil = Time.time + 0.14f;
            GameEvents.RaiseBossHPChanged(currentHP, maxHP, phase);

            if (currentHP <= 0)
            {
                HandleBossDefeated();
            }
            else if (phase == 1 && currentHP <= phase2Threshold && !isPhase2Transitioning)
            {
                phase = 2;
                isPhase2Transitioning = true;
                GameEvents.RaiseBossHPChanged(currentHP, maxHP, phase);
            }
        }

        private void HandleBossDefeated()
        {
            if (defeatedTriggered) return;
            defeatedTriggered = true;
            StopAllCoroutines();
            ClearTelegraph();
            isInvincible = true;
            isHiddenInCanopy = false;
            if (visual != null)
            {
                visual.enabled = true;
                visual.color = new Color(0.55f, 0.92f, 0.65f, 1f);
            }
            if (body != null)
            {
                body.bodyType = RigidbodyType2D.Dynamic;
                body.gravityScale = 3f;
                body.velocity = Vector2.zero;
            }
            SetStatus("老吴猫恢复清醒！已解除敌对");
            GameEvents.RaiseLevelCleared("Level2_BossArena");
        }

        protected override void Update()
        {
            if (IsDead) return;
            if (transform.position.y < -2f && !isHiddenInCanopy)
            {
                body.position = new Vector2(facing > 0 ? -5.5f : 5.5f, .9f);
                body.velocity = Vector2.zero;
            }
            if (visual != null && !isHiddenInCanopy)
            {
                if (isStunned) visual.color = new Color(1f, 0.92f, 0.35f, 1f);
                else visual.color = Time.time < flashUntil ? Color.red : originalColor;
            }
            if (player != null && phase == 1)
            {
                float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
                crossFloorTimer = dy > 1.3f ? crossFloorTimer + Time.deltaTime : 0f;
                bool oppositeSide = (player.transform.position.x * transform.position.x) < -2.25f;
                acrossChasmTimer = oppositeSide ? acrossChasmTimer + Time.deltaTime : 0f;
            }
        }

        protected override void FixedUpdate()
        {
            // Movement controlled directly by Boss coroutines
        }

        private IEnumerator BossMainLoop()
        {
            yield return new WaitForSeconds(0.8f);

            while (!IsDead)
            {
                if (isStunned)
                {
                    yield return null;
                    continue;
                }

                if (phase == 1)
                {
                    yield return RunPhase1Step();
                }
                else
                {
                    if (isPhase2Transitioning)
                    {
                        yield return RunPhase2Transition();
                        isPhase2Transitioning = false;
                    }
                    yield return RunPhase2Cycle();
                }
            }
        }

        private IEnumerator RunPhase1Step()
        {
            if (player == null) { yield return null; yield break; }

            // Check Leaf Stealth trigger (130 HP lost or player across chasm 4s)
            if (hpLostSinceLeafStealth >= 130 || acrossChasmTimer >= 4.0f)
            {
                hpLostSinceLeafStealth = 0;
                acrossChasmTimer = 0f;
                yield return DoLeafStealthTeleport();
                yield break;
            }

            // Check Ground Shockwave trigger (2 melee rounds or cross-floor > 3.5s)
            if (meleeRoundsSinceWave >= 2 || crossFloorTimer >= 3.5f)
            {
                meleeRoundsSinceWave = 0;
                crossFloorTimer = 0f;
                yield return DoGroundShockwave();
                yield break;
            }

            float dx = player.transform.position.x - transform.position.x;
            float dy = Mathf.Abs(player.transform.position.y - transform.position.y);
            facing = dx >= 0f ? 1 : -1;
            if (visual != null) visual.flipX = facing < 0;

            if (Mathf.Abs(dx) <= 3.5f && dy <= 1.3f)
            {
                meleeRoundsSinceWave++;
                yield return DoTwoHitClawSlash();
            }
            else
            {
                // Approach player while respecting central chasm [-1.5, +1.5]
                SetStatus("老吴猫 (追击)");
                float nextX = transform.position.x + facing * moveSpeed * Time.deltaTime;
                bool nearChasmEdge = (transform.position.y < 1.2f) && Mathf.Abs(nextX) < 2.1f;
                if (!nearChasmEdge && Mathf.Abs(nextX) < arenaHalfWidth)
                {
                    body.velocity = new Vector2(facing * moveSpeed, body.velocity.y);
                }
                else
                {
                    body.velocity = new Vector2(0f, body.velocity.y);
                }
                yield return null;
            }
        }

        private IEnumerator DoTwoHitClawSlash()
        {
            GetComponent<LaoWuArt>()?.Play("Claw", 1.65f);
            body.velocity = new Vector2(0f, body.velocity.y);
            // Hit 1: Horizontal Slash (0.9s telegraph, 3.8U x 1.1U)
            SetStatus("巨掌横斩蓄力!");
            Vector2 hit1Center = (Vector2)transform.position + new Vector2(facing * 1.9f, -0.1f);
            ShowTelegraph(hit1Center, new Vector2(3.8f, 1.1f), new Color(1f, 0.35f, 0.2f, 0.4f));
            yield return new WaitForSeconds(0.9f);
            ClearTelegraph();
            if (IsDead || isPhase2Transitioning) yield break;

            DamagePlayerInBox(hit1Center, new Vector2(3.8f, 1.1f));
            SpawnFlashBox(hit1Center, new Vector2(3.8f, 1.1f), new Color(1f, 0.2f, 0.1f, 0.75f), 0.15f);

            // Gap 0.45s -> Hit 2: Vertical Chop (1.8U x 3.6U, covers double jump)
            SetStatus("竖砍二连!");
            Vector2 hit2Center = (Vector2)transform.position + new Vector2(facing * 1.2f, 1.2f);
            ShowTelegraph(hit2Center, new Vector2(1.8f, 3.6f), new Color(1f, 0.2f, 0.6f, 0.4f));
            yield return new WaitForSeconds(0.45f);
            ClearTelegraph();
            if (IsDead || isPhase2Transitioning) yield break;

            DamagePlayerInBox(hit2Center, new Vector2(1.8f, 3.6f));
            SpawnFlashBox(hit2Center, new Vector2(1.8f, 3.6f), new Color(1f, 0.15f, 0.5f, 0.75f), 0.16f);

            // Recovery 1.1s
            SetStatus("收招硬直");
            yield return new WaitForSeconds(1.1f);
        }

        private IEnumerator DoGroundShockwave()
        {
            GetComponent<LaoWuArt>()?.Play("Wave", 1.4f);
            body.velocity = new Vector2(0f, body.velocity.y);
            if (player != null) facing = player.transform.position.x >= transform.position.x ? 1 : -1;
            SetStatus("震地气浪蓄力!");

            // Ground warning line 1.0s
            Vector2 warnCenter = new Vector2(transform.position.x + facing * 6f, transform.position.y + 0.3f);
            ShowTelegraph(warnCenter, new Vector2(12f, 1.6f), new Color(1f, 0.65f, 0.1f, 0.3f));
            yield return new WaitForSeconds(1.0f);
            ClearTelegraph();
            if (IsDead || isPhase2Transitioning) yield break;

            // Launch traveling wave (height 1.6U, speed 8.5U/s)
            GameObject wave = new GameObject("BossShockwave");
            wave.transform.position = new Vector3(transform.position.x + facing * 0.8f, transform.position.y + 0.35f, 0f);
            wave.transform.localScale = new Vector3(1.1f, 1.6f, 1f);
            SpriteRenderer sr = wave.AddComponent<SpriteRenderer>();
            sr.sprite = Level2SpriteFactory.GetSquare();
            sr.color = new Color(1f, 0.55f, 0.1f, 0.85f);
            sr.sortingOrder = 16;
            StartCoroutine(MoveShockwave(wave, facing, 8.5f, 1.6f));

            SetStatus("气浪收招");
            yield return new WaitForSeconds(0.9f);
        }

        private IEnumerator MoveShockwave(GameObject wave, int dir, float speed, float height)
        {
            float life = 3.2f;
            while (wave != null && life > 0f && !IsDead)
            {
                if (isPhase2Transitioning)
                {
                    Destroy(wave);
                    yield break;
                }
                wave.transform.position += new Vector3(dir * speed * Time.deltaTime, 0f, 0f);
                DamagePlayerInBox(wave.transform.position, new Vector2(1.0f, height));
                if (Mathf.Abs(wave.transform.position.x) > arenaHalfWidth + 1f) break;
                life -= Time.deltaTime;
                yield return null;
            }
            if (wave != null) Destroy(wave);
        }

        private IEnumerator DoLeafStealthTeleport()
        {
            SetStatus("落叶秘术·隐身!");
            isInvincible = true;
            body.velocity = Vector2.zero;
            if (visual != null) visual.enabled = false;
            yield return new WaitForSeconds(1.2f);
            if (IsDead) yield break;

            // Pick bush closest to player
            Transform chosen = null;
            if (bushSpawnPoints != null && bushSpawnPoints.Length > 0)
            {
                float bestDist = float.MaxValue;
                foreach (Transform b in bushSpawnPoints)
                {
                    if (b == null) continue;
                    float d = player != null ? Vector2.Distance(b.position, player.transform.position) : 0f;
                    if (d < bestDist) { bestDist = d; chosen = b; }
                }
            }

            Vector3 targetPos = chosen != null ? chosen.position + new Vector3(0f, 0.85f, 0f) : new Vector3(5.5f, 0.85f, 0f);
            ShowTelegraph(targetPos, new Vector2(1.6f, 1.6f), new Color(0.2f, 0.9f, 0.35f, 0.55f));
            yield return new WaitForSeconds(0.9f);
            ClearTelegraph();
            if (IsDead) yield break;

            transform.position = targetPos;
            body.position = targetPos;
            body.velocity = Vector2.zero;
            if (visual != null) visual.enabled = true;
            isInvincible = false;
            SetStatus("草丛跃出!");
            yield return new WaitForSeconds(0.35f);
        }

        private IEnumerator RunPhase2Transition()
        {
            SetStatus("二阶段：飞入顶部树冠!");
            isInvincible = true;
            body.bodyType = RigidbodyType2D.Kinematic;
            isHiddenInCanopy = true;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            if (visual != null) visual.enabled = false;
            transform.position = new Vector3(0f, canopyY, 0f);
            yield return new WaitForSeconds(1.2f);
            isInvincible = false;
        }

        private IEnumerator RunPhase2Cycle()
        {
            float[] tiers = { 1.0f, 3.6f, 5.8f };
            int tier1 = Random.Range(0, tiers.Length);
            int tier2 = (tier1 + Random.Range(1, tiers.Length)) % tiers.Length;
            int dir1 = Random.value > 0.5f ? 1 : -1;

            bool twoSwings = (phase2CycleIndex % 2) == 1;
            phase2CycleIndex++;

            // 1. Vine Swing #1
            yield return DoVineSwing(dir1, tiers[tier1]);
            if (IsDead) yield break;
            yield return new WaitForSeconds(0.55f);

            // Alternating pattern: 1-swing -> dive, then 2-swings -> dive
            if (twoSwings)
            {
                yield return DoVineSwing(-dir1, tiers[tier2]);
                if (IsDead) yield break;
                yield return new WaitForSeconds(0.55f);
            }

            // Canopy Dive Slam
            yield return DoCanopyDiveSlam();
        }

        private IEnumerator DoVineSwing(int dir, float yHeight)
        {
            if (isStunned) yield break;
            float startX = -dir * (arenaHalfWidth - 0.3f);
            float endX = dir * (arenaHalfWidth - 0.3f);

            // Edge warning 0.95s
            ShowTelegraph(new Vector2(0f, yHeight), new Vector2(arenaHalfWidth * 2f, 1.1f), new Color(0.95f, 0.5f, 0.1f, 0.25f));
            yield return new WaitForSeconds(0.95f);
            ClearTelegraph();
            if (IsDead) yield break;

            isHiddenInCanopy = false;
            body.bodyType = RigidbodyType2D.Kinematic;
            if (visual != null) { visual.enabled = true; visual.flipX = dir < 0; }
            body.gravityScale = 0f;
            transform.position = new Vector3(startX, yHeight, 0f);
            SetStatus("泰山荡藤蔓!");
            GetComponent<LaoWuArt>()?.Play("Swing", 2.65f);

            float speed = 9.5f;
            while (!IsDead && !isStunned)
            {
                transform.position += new Vector3(dir * speed * Time.deltaTime, 0f, 0f);
                DamagePlayerInBox(transform.position, new Vector2(1.4f, 1.3f));

                if ((dir > 0 && transform.position.x >= endX) || (dir < 0 && transform.position.x <= endX))
                    break;
                yield return null;
            }

            if (isStunned)
            {
                // Wait until stun completes, then return to canopy
                while (isStunned && !IsDead) yield return null;
            }

            ReturnToCanopy();
        }

        private IEnumerator DoCanopyDiveSlam()
        {
            if (isStunned) yield break;
            float lockedX = player != null ? Mathf.Clamp(player.transform.position.x, -arenaHalfWidth + 1.2f, arenaHalfWidth - 1.2f) : 0f;

            // 1.0s vertical light pillar warning (tracks player X for 0.5s, locks X for 0.5s)
            float lockedY = 0f;
            float t = 0f;
            while (t < 1.0f && !IsDead)
            {
                if (t < 0.5f && player != null)
                {
                    lockedY = player.transform.position.y;
                    lockedX = Mathf.Clamp(player.transform.position.x, -arenaHalfWidth + 1.2f, arenaHalfWidth - 1.2f);
                }
                ShowTelegraph(new Vector2(lockedX, 5.5f), new Vector2(2.2f, 11.0f),
                    t < 0.5f ? new Color(0.3f, 0.85f, 1f, 0.25f) : new Color(1f, 0.25f, 0.25f, 0.4f));
                t += Time.deltaTime;
                yield return null;
            }
            ClearTelegraph();
            if (IsDead) yield break;

            isHiddenInCanopy = false;
            if (visual != null) visual.enabled = true;
            body.gravityScale = 0f;
            transform.position = new Vector3(lockedX, canopyY - 0.5f, 0f);
            SetStatus("飞贼式藤蔓坠击!");
            GetComponent<LaoWuArt>()?.Play("Dive", 0.76f);

            // Slam vertically down until hitting first Ground collider or floor y=0.85
            // Ignore one-way branches above the locked player. The impact must
            // leave a reachable opening on the layer the player saw targeted.
            float targetY = 0.85f;
            RaycastHit2D hit = Physics2D.Raycast(new Vector2(lockedX, lockedY + .12f), Vector2.down, 12f, 1 << 6);
            if (hit.collider != null) targetY = hit.point.y + 0.85f;
            else if (Mathf.Abs(lockedX)<2.25f) lockedX = lockedX<0?-2.25f:2.25f;

            bool hitPlayer = false;
            while (transform.position.y > targetY && !IsDead)
            {
                float nextY = Mathf.MoveTowards(transform.position.y, targetY, 22f * Time.deltaTime);
                transform.position = new Vector3(lockedX, nextY, 0f);
                if (DamagePlayerInBox(transform.position, new Vector2(2.2f, 1.5f))) hitPlayer = true;
                yield return null;
            }

            // Landing shockwave left/right 1.5U
            SpawnFlashBox(new Vector2(lockedX, targetY - 0.35f), new Vector2(5.2f, 0.9f), new Color(0.95f, 0.35f, 0.95f, 0.7f), 0.2f);
            if (DamagePlayerInBox(new Vector2(lockedX, targetY - 0.35f), new Vector2(5.2f, 0.9f))) hitPlayer = true;

            // Check if slammed onto a Dud Bomb!
            JungleBomb[] bombs = FindObjectsOfType<JungleBomb>();
            bool hitDudBomb = false;
            foreach (JungleBomb b in bombs)
            {
                if (b != null && (b.IsDud || b.IsPlayerArmed) && Vector2.Distance(b.transform.position, transform.position) <= 1.9f)
                {
                    hitDudBomb = true;
                    b.DetonateOnBoss(this, true);
                    break;
                }
            }

            if (hitDudBomb)
            {
                while (isStunned && !IsDead) yield return null;
            }
            else if (!hitPlayer)
            {
                // Missed player -> Boss self-stuns 2.5s for generous punish window!
                yield return ApplyStunRoutine(2.5f, "扑空摔晕 2.5s！反击伤害 +25%");
            }
            else
            {
                SetStatus("坠击命中!");
                yield return new WaitForSeconds(0.8f);
            }

            if (!IsDead) ReturnToCanopy();
        }

        private IEnumerator ApplyStunRoutine(float seconds, string msg)
        {
            body.bodyType = RigidbodyType2D.Dynamic;
            isStunned = true;
            GetComponent<LaoWuArt>()?.Play("Stun", seconds);
            SetStatus(msg);
            body.gravityScale = 3f;
            body.velocity = Vector2.zero;
            yield return new WaitForSeconds(seconds);
            isStunned = false;
        }

        private void ReturnToCanopy()
        {
            body.bodyType = RigidbodyType2D.Kinematic;
            isHiddenInCanopy = true;
            if (visual != null) visual.enabled = false;
            body.gravityScale = 0f;
            body.velocity = Vector2.zero;
            transform.position = new Vector3(0f, canopyY, 0f);
            SetStatus("树冠潜行中...");
        }

        private bool DamagePlayerInBox(Vector2 center, Vector2 size)
        {
            if (playerHealth == null || playerHealth.IsDead) return false;
            Vector2 p = playerHealth.transform.position;
            if (Mathf.Abs(p.x - center.x) <= size.x * 0.5f + 0.3f && Mathf.Abs(p.y - center.y) <= size.y * 0.5f + 0.3f)
            {
                return playerHealth.TryTakeDamage(center);
            }
            return false;
        }

        private void ShowTelegraph(Vector2 center, Vector2 size, Color color)
        {
            if (currentTelegraph == null)
            {
                currentTelegraph = new GameObject("BossTelegraph");
                SpriteRenderer sr = currentTelegraph.AddComponent<SpriteRenderer>();
                sr.sprite = Level2SpriteFactory.GetSquare();
                sr.sortingOrder = 15;
            }
            currentTelegraph.transform.position = new Vector3(center.x, center.y, 0f);
            currentTelegraph.transform.localScale = new Vector3(size.x, size.y, 1f);
            currentTelegraph.GetComponent<SpriteRenderer>().color = color;
        }

        private void ClearTelegraph()
        {
            if (currentTelegraph != null)
            {
                Destroy(currentTelegraph);
                currentTelegraph = null;
            }
        }

        private void SpawnFlashBox(Vector2 center, Vector2 size, Color color, float duration)
        {
            GameObject go = new GameObject("BossAttackFlash");
            go.transform.position = new Vector3(center.x, center.y, 0f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = Level2SpriteFactory.GetSquare();
            sr.color = color;
            sr.sortingOrder = 18;
            Destroy(go, duration);
        }

        private void SetStatus(string text)
        {
            if (statusText != null) statusText.text = text;
        }
    }
}
