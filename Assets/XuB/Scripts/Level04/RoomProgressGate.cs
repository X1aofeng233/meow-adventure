using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Room clear & Level 3 / Level 4 v1.5 Boss quota gate (M07-A_猫耳出口 + M07-B_锁定 / M07-C_通行).
/// </summary>
public class RoomProgressGate : MonoBehaviour
{
    public string roomId = "R4";
    public string requiredFragmentId = "";
    public bool useNeonCityV15Quota = false; // True on Level 4 Boss Entry Gate (Map Fragment + 6 kills w/ 1 barrel OR 8 kills!)
    public List<Level04EnemyAgent> roomEnemies = new List<Level04EnemyAgent>();
    public BoxCollider2D blockingBarrier;
    public SpriteRenderer gateBadgeRenderer;
    public TextMesh hintTextMesh;
    public bool clearProjectilesOnUnlock = false;

    private Sprite lockedSprite;
    private Sprite unlockedSprite;
    private bool wasUnlocked;

    public bool IsUnlocked { get { return wasUnlocked; } }

    private void Awake()
    {
        lockedSprite = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M07-B_锁定");
        unlockedSprite = Level04ArtLibrary.LoadSprite("00_跨关通用/03_机关与通行/M07-C_通行");
    }

    private void Update()
    {
        if (lockedSprite == null) Awake();

        int aliveCount = 0;
        for (int i = 0; i < roomEnemies.Count; i++)
        {
            if (roomEnemies[i] != null && !roomEnemies[i].IsDead) aliveCount++;
        }

        bool missingFragment = !string.IsNullOrEmpty(requiredFragmentId) && !Level04SessionState.HasFragment(requiredFragmentId);
        bool workshop = gameObject.scene.name == "Level03_CanWorkshop";
        bool unlockedNow;

        if (workshop)
        {
            unlockedNow = roomId != "R3" || (!missingFragment && WorkshopRoute.Quota(WorkshopRoute.Count, WorkshopRoute.Terrain));
        }
        else if (useNeonCityV15Quota)
        {
            unlockedNow = !missingFragment && NeonCityRoute.CheckQuota(NeonCityRoute.TotalDefeated, NeonCityRoute.BarrelDefeated);
        }
        else
        {
            unlockedNow = (aliveCount == 0) && !missingFragment;
        }

        if (unlockedNow && !wasUnlocked)
        {
            wasUnlocked = true;
            if (blockingBarrier != null) blockingBarrier.enabled = false;
            if (clearProjectilesOnUnlock) Level04EnemyProjectile.ClearAllProjectiles();
        }
        else if (!unlockedNow)
        {
            wasUnlocked = false;
            if (blockingBarrier != null) blockingBarrier.enabled = true;
        }

        if (gateBadgeRenderer != null)
        {
            gateBadgeRenderer.sprite = wasUnlocked ? unlockedSprite : lockedSprite;
        }

        if (hintTextMesh != null && workshop)
        {
            hintTextMesh.text = roomId != "R3" ? "→" : wasUnlocked ? "补给站开放" : missingFragment ? "回起重架下层取碎片" : "击败 " + WorkshopRoute.Count + " / 7   或 5 含地形 1";
            return;
        }

        if (hintTextMesh != null && useNeonCityV15Quota)
        {
            if (wasUnlocked)
            {
                hintTextMesh.text = "✓ 穹顶商店与 Boss 通道已开放 (" + NeonCityRoute.GetQuotaProgressSummary() + ")";
                hintTextMesh.color = new Color(0.35f, 1f, 0.68f, 1f);
            }
            else if (missingFragment)
            {
                hintTextMesh.text = "需先取第二个屋檐下地图碎片 | " + NeonCityRoute.GetQuotaProgressSummary();
                hintTextMesh.color = new Color(1f, 0.82f, 0.32f, 1f);
            }
            else
            {
                hintTextMesh.text = "开门条件: " + NeonCityRoute.GetQuotaProgressSummary() + "（可原路返回补怪）";
                hintTextMesh.color = new Color(1f, 0.52f, 0.52f, 1f);
            }
            return;
        }

        if (hintTextMesh != null)
        {
            if (wasUnlocked)
            {
                hintTextMesh.text = "✓ " + roomId + " 通行开放 →";
                hintTextMesh.color = new Color(0.35f, 1f, 0.62f, 1f);
            }
            else if (missingFragment)
            {
                hintTextMesh.text = "↓ 还有一片地图碎片" + (aliveCount > 0 ? "（守卫剩 " + aliveCount + "）" : "");
                hintTextMesh.color = new Color(1f, 0.78f, 0.32f, 1f);
            }
            else
            {
                hintTextMesh.text = "需击败本段守卫：剩余 " + aliveCount + " 只";
                hintTextMesh.color = new Color(1f, 0.48f, 0.48f, 1f);
            }
        }
    }
}
}
