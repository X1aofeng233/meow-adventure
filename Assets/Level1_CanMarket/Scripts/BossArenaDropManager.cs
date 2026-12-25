using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Level2ManboForest;

namespace Level1CanMarket
{
    /// <summary>
    /// Level 1 Boss Arena extra mechanics:
    /// 1. Periodically drops glowing Cat Energy pickups onto random vertical platforms (+15 energy + popup text).
    /// 2. Manages Phase 1 (2 ranged minions) and Phase 2 (2 fresh ranged minions) on the upper awnings.
    /// </summary>
    public class BossArenaDropManager : MonoBehaviour
    {
        [Header("Random Energy Drops")]
        public Vector3[] platformDropPoints;
        public float dropInterval = 7.0f;
        public float firstDropDelay = 3.5f;
        public int maxActivePickups = 2;
        public float energyReward = 15f;

        [Header("Phase Ranged Minions")]
        public GameObject[] phase1Minions;
        public GameObject[] phase2Minions;

        private bool phase2Triggered;
        private bool bossCleared;
        private float dropTimer;
        private readonly List<GameObject> activePickups = new List<GameObject>();

        private void OnEnable()
        {
            GameEvents.OnBossHPChanged += OnBossHPChanged;
            GameEvents.OnLevelCleared += OnLevelCleared;
        }

        private void OnDisable()
        {
            GameEvents.OnBossHPChanged -= OnBossHPChanged;
            GameEvents.OnLevelCleared -= OnLevelCleared;
        }

        private void Start()
        {
            dropTimer = firstDropDelay;
            if (phase1Minions != null)
            {
                foreach (GameObject m in phase1Minions)
                    if (m != null) m.SetActive(true);
            }
            if (phase2Minions != null)
            {
                foreach (GameObject m in phase2Minions)
                    if (m != null) m.SetActive(false);
            }
        }

        private void OnBossHPChanged(int cur, int max, int phase)
        {
            if (phase == 2 && !phase2Triggered && !bossCleared)
            {
                phase2Triggered = true;
                if (phase2Minions != null)
                {
                    foreach (GameObject m in phase2Minions)
                        if (m != null) StartCoroutine(DropInMinionRoutine(m));
                }
                Level1DemoUI.ShowToastStatic("第二阶段！2 只远程小兵从天而降！");
            }
        }

        private IEnumerator DropInMinionRoutine(GameObject minion)
        {
            Vector3 landPos = minion.transform.position;
            Vector3 startPos = landPos + new Vector3(0f, 5.2f, 0f);
            minion.transform.position = startPos;
            minion.SetActive(true);

            XuEnemyAgent agent = minion.GetComponent<XuEnemyAgent>();
            Rigidbody2D rb = minion.GetComponent<Rigidbody2D>();
            if (agent != null) agent.enabled = false;
            if (rb != null)
            {
                rb.velocity = Vector2.zero;
                rb.simulated = false;
            }

            float duration = 0.55f;
            float t = 0f;
            while (t < duration && minion != null && !bossCleared)
            {
                t += Time.deltaTime;
                float u = Mathf.Clamp01(t / duration);
                // Ease-in gravity feel
                float ease = u * u;
                minion.transform.position = Vector3.Lerp(startPos, landPos, ease);
                yield return null;
            }

            if (minion == null || bossCleared) yield break;
            minion.transform.position = landPos;
            if (rb != null)
            {
                rb.position = landPos;
                rb.velocity = Vector2.zero;
                rb.simulated = true;
            }
            if (agent != null) agent.enabled = true;
        }

        private void OnLevelCleared(string roomName)
        {
            if (roomName != "Level1_BossArena") return;
            bossCleared = true;
            ClearMinions(phase1Minions);
            ClearMinions(phase2Minions);
            foreach (GameObject p in activePickups)
                if (p != null) Destroy(p);
            activePickups.Clear();
        }

        private void ClearMinions(GameObject[] list)
        {
            if (list == null) return;
            foreach (GameObject m in list)
            {
                if (m == null || !m.activeInHierarchy) continue;
                XuEnemyAgent agent = m.GetComponent<XuEnemyAgent>();
                if (agent != null && !agent.IsDead) agent.DefeatByEnvironment();
                else m.SetActive(false);
            }
        }

        private void Update()
        {
            if (bossCleared || platformDropPoints == null || platformDropPoints.Length == 0) return;

            activePickups.RemoveAll(p => p == null);
            if (activePickups.Count >= maxActivePickups) return;

            dropTimer -= Time.deltaTime;
            if (dropTimer <= 0f)
            {
                dropTimer = dropInterval;
                SpawnEnergyDrop();
            }
        }

        private void SpawnEnergyDrop()
        {
            Vector3 target = platformDropPoints[Random.Range(0, platformDropPoints.Length)];
            GameObject go = new GameObject("CatEnergyDrop");
            go.transform.position = new Vector3(target.x, target.y + 4.5f, 0f);
            go.transform.localScale = new Vector3(0.55f, 0.55f, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            Sprite art = Resources.Load<Sprite>("Level1Art/GoldenPaw");
            sr.sprite = art != null ? art : Level2SpriteFactory.GetCircle();
            sr.color = new Color(0.35f, 1f, 0.72f, 1f);
            sr.sortingOrder = 15;

            BossEnergyPickup pickup = go.AddComponent<BossEnergyPickup>();
            pickup.landY = target.y + 0.45f;
            pickup.energyAmount = energyReward;
            activePickups.Add(go);
        }
    }

    public class BossEnergyPickup : MonoBehaviour
    {
        public float landY = 2.0f;
        public float energyAmount = 15f;
        public float fallSpeed = 5.5f;

        private bool landed;
        private float life = 16f;
        private TextMesh tagLabel;
        private SpriteRenderer sr;

        private void Awake()
        {
            sr = GetComponent<SpriteRenderer>();
            GameObject lbl = new GameObject("Label");
            lbl.transform.SetParent(transform, false);
            lbl.transform.localPosition = new Vector3(0f, 0.75f, 0f);
            tagLabel = lbl.AddComponent<TextMesh>();
            tagLabel.anchor = TextAnchor.MiddleCenter;
            tagLabel.alignment = TextAlignment.Center;
            tagLabel.fontSize = 20;
            tagLabel.characterSize = 0.085f;
            tagLabel.color = new Color(0.55f, 1f, 0.80f, 1f);
            tagLabel.text = "+" + Mathf.RoundToInt(energyAmount) + "能量";
        }

        private void Update()
        {
            life -= Time.deltaTime;
            if (life <= 0f)
            {
                Destroy(gameObject);
                return;
            }

            if (!landed)
            {
                float ny = Mathf.MoveTowards(transform.position.y, landY, fallSpeed * Time.deltaTime);
                transform.position = new Vector3(transform.position.x, ny, 0f);
                if (ny <= landY + 0.01f) landed = true;
            }
            else
            {
                float bob = Mathf.Sin(Time.time * 4.5f) * 0.08f;
                transform.position = new Vector3(transform.position.x, landY + bob, 0f);
            }

            if (sr != null)
            {
                float glow = 0.8f + Mathf.PingPong(Time.time * 2.5f, 0.2f);
                sr.color = new Color(0.35f * glow, 1f, 0.75f * glow, 1f);
            }

            // Check player pickup
            PlayerExtraActions player = FindObjectOfType<PlayerExtraActions>();
            if (player != null && Vector2.Distance(player.transform.position, transform.position) < 0.95f)
            {
                player.AddEnergy(energyAmount);
                string msg = "获得 +" + Mathf.RoundToInt(energyAmount) + " 猫咪能量！";
                Level1DemoUI.ShowToastStatic(msg);
                SpawnFloatingText(transform.position + Vector3.up * 0.4f, msg);
                Destroy(gameObject);
            }
        }

        private static void SpawnFloatingText(Vector3 pos, string text)
        {
            GameObject go = new GameObject("FloatingEnergyText");
            go.transform.position = pos;
            TextMesh tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.fontSize = 26;
            tm.characterSize = 0.09f;
            tm.color = new Color(0.45f, 1f, 0.65f, 1f);
            go.AddComponent<FloatingPopupBehaviour>();
        }
    }

    public class FloatingPopupBehaviour : MonoBehaviour
    {
        private float t;
        private void Update()
        {
            t += Time.deltaTime;
            transform.position += Vector3.up * (1.2f * Time.deltaTime);
            if (t >= 1.2f) Destroy(gameObject);
        }
    }
}
