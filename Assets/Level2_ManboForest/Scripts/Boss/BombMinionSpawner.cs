using UnityEngine;

namespace Level2ManboForest
{
    public class BombMinionSpawner : MonoBehaviour
    {
        public Transform[] bushSpawnPoints;
        public float spawnInterval = 12f;
        public float firstSpawnDelay = 4f;
        public int maxActiveBombs = 2;

        private float timer;
        private BossLaoWuController boss;

        private void Start()
        {
            timer = firstSpawnDelay;
            boss = FindObjectOfType<BossLaoWuController>();
        }

        private void Update()
        {
            if (bushSpawnPoints == null || bushSpawnPoints.Length == 0) return;
            if (boss != null && boss.IsDead) return;

            timer -= Time.deltaTime;
            if (timer > 0f) return;

            JungleBomb[] activeBombs = FindObjectsOfType<JungleBomb>();
            if (activeBombs.Length >= maxActiveBombs)
            {
                timer = 2f;
                return;
            }

            timer = spawnInterval;
            SpawnMinionAndBomb();
        }

        private void SpawnMinionAndBomb()
        {
            Transform bush = bushSpawnPoints[Random.Range(0, bushSpawnPoints.Length)];
            Vector3 pos = bush.position + new Vector3(0f, 0.45f, 0f);

            // Create JungleBomb
            GameObject bombGo = new GameObject("JungleBomb");
            bombGo.transform.position = pos + new Vector3(0f, 0.05f, 0f);
            bombGo.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            bombGo.layer = 7;
            Rigidbody2D bRb = bombGo.AddComponent<Rigidbody2D>();
            bRb.gravityScale = 2.5f;
            bRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            CircleCollider2D bCol = bombGo.AddComponent<CircleCollider2D>();
            bCol.radius = 0.45f;
            JungleBomb bomb = bombGo.AddComponent<JungleBomb>();

            // Create BombMinion
            GameObject minionGo = new GameObject("BombMinion");
            minionGo.transform.position = pos + new Vector3(pos.x >= 0f ? 0.55f : -0.55f, 0.1f, 0f);
            minionGo.transform.localScale = new Vector3(0.7f, 0.7f, 1f);
            minionGo.layer = 7;
            Rigidbody2D mRb = minionGo.AddComponent<Rigidbody2D>();
            mRb.gravityScale = 2.5f;
            mRb.constraints = RigidbodyConstraints2D.FreezeRotation;
            BoxCollider2D mCol = minionGo.AddComponent<BoxCollider2D>();
            mCol.size = new Vector2(0.85f, 0.9f);
            BombMinion minion = minionGo.AddComponent<BombMinion>();
            minion.Initialize(bomb);
        }
    }
}
