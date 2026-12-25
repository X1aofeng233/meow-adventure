using UnityEngine;
using UnityEngine.SceneManagement;

namespace Level2ManboForest
{
    [RequireComponent(typeof(BoxCollider2D))]
    public class ExitDoorController : MonoBehaviour
    {
        public int requiredKills = 4;
        public bool HasFragment { get; private set; }
        public int Kills => totalEnemies - remainingEnemies;
        public void CollectFragment()
        {
            HasFragment = true;
            RecountEnemies();
            RefreshVisual();
        }
        public string nextSceneName = "Level2_BossArena";
        public SpriteRenderer doorVisual;
        public Color lockedColor = new Color(0.55f, 0.25f, 0.25f, 1f);
        public Color unlockedColor = new Color(0.45f, 0.95f, 0.55f, 1f);

        private bool isUnlocked;
        private bool playerInRange;
        private int totalEnemies;
        private int remainingEnemies;

        public bool IsUnlocked { get { return isUnlocked; } }
        public int RemainingEnemies { get { return remainingEnemies; } }
        public int TotalEnemies { get { return totalEnemies; } }

        private void OnEnable()
        {
            XuEnemyAgent.Defeated += OnEnemyDefeated;
        }

        private void OnDisable()
        {
            XuEnemyAgent.Defeated -= OnEnemyDefeated;
        }

        private void Start()
        {
            RecountEnemies();
            RefreshVisual();
        }

        private void OnEnemyDefeated(XuEnemyAgent enemy, bool isEnvKill, int coins)
        {
            RecountEnemies();
            GameEvents.RaiseEnemyKilled(enemy != null ? enemy.displayName : "Enemy", isEnvKill);
            RefreshVisual();
        }

        public void RecountEnemies()
        {
            XuEnemyAgent[] all = FindObjectsOfType<XuEnemyAgent>();
            totalEnemies = Mathf.Max(totalEnemies, all.Length);
            int alive = 0;

            for (int i = 0; i < all.Length; i++)
            {
                if (!all[i].IsDead)
                {
                    alive++;
                }
            }
            remainingEnemies = alive;
            isUnlocked = HasFragment && Kills >= requiredKills;
        }

        private void RefreshVisual()
        {
            if (doorVisual == null) doorVisual = GetComponentInChildren<SpriteRenderer>();
            if (doorVisual != null)
            {
                doorVisual.color = isUnlocked ? unlockedColor : lockedColor;
            }
        }

        private void Update()
        {
            if (Time.timeScale <= 0) return;
            if (playerInRange && isUnlocked && Input.GetKeyDown(KeyCode.E))
            {
                GameEvents.RaiseLevelCleared("Level2_CombatRoom");
                SceneManager.LoadScene(nextSceneName);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<HajimiPlayerController>() != null)
                playerInRange = true;
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<HajimiPlayerController>() != null)
                playerInRange = false;
        }

        public bool PlayerInRange { get { return playerInRange; } }
    }
}
