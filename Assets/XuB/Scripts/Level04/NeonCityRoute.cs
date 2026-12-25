using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Tracks Level 4 (霓虹喵城) v1.5 fixed exploration enemy quota & barrel/terrain kills (Section 6.2 & Page 12/27):
/// - Fixed exploration enemies: 14 total (E16x4, E17x3, E18x3, E19x3, E20x1).
/// - Boss room unlock condition:
///   Primary: Map Fragment collected AND TotalDefeated >= 6 (with BarrelDefeated >= 1)
///   Fallback (when both barrels missed): Map Fragment collected AND TotalDefeated >= 8
/// </summary>
[DefaultExecutionOrder(-140)]
public class NeonCityRoute : MonoBehaviour
{
    public const string MapFragmentId = "L04_EaveFragment";

    private static readonly HashSet<int> DefeatedIds = new HashSet<int>();
    public static int TotalDefeated { get { return DefeatedIds.Count; } }
    public static int BarrelDefeated { get; private set; }
    public static int TerrainDefeated { get; private set; }

    public static void ResetQuota()
    {
        DefeatedIds.Clear();
        BarrelDefeated = 0;
        TerrainDefeated = 0;
    }

    public static bool CheckQuota(int totalKills, int barrelKills)
    {
        return (totalKills >= 6 && barrelKills >= 1) || (totalKills >= 8);
    }

    public static bool IsBossGateUnlocked()
    {
        return Level04SessionState.HasFragment(MapFragmentId) && CheckQuota(TotalDefeated, BarrelDefeated);
    }

    public static void RecordExplorationDefeat(Level04EnemyAgent enemy, bool isTerrainKill, bool isBarrelKill)
    {
        if (enemy == null || enemy.isArenaSummon || enemy.roomId == "B04" || enemy.roomId == "B03") return;
        if (!DefeatedIds.Add(enemy.GetInstanceID())) return;
        if (isTerrainKill || isBarrelKill) TerrainDefeated++;
        if (isBarrelKill) BarrelDefeated++;
    }

    public static string GetQuotaProgressSummary()
    {
        bool hasFrag = Level04SessionState.HasFragment(MapFragmentId);
        string fragPart = hasFrag ? "屋檐碎片✓" : "屋檐碎片0/1";
        if (CheckQuota(TotalDefeated, BarrelDefeated))
        {
            return fragPart + " | 配额已达标(" + TotalDefeated + "杀/桶杀" + BarrelDefeated + ")";
        }
        if (BarrelDefeated >= 1)
        {
            return fragPart + " | 击败 " + TotalDefeated + "/6 (吊桶杀✓)";
        }
        return fragPart + " | 击败 " + TotalDefeated + "/6(需1桶杀) 或 " + TotalDefeated + "/8";
    }

    private void Awake()
    {
        ResetQuota();
    }
}
}
