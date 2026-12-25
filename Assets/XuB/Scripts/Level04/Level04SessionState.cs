using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Cross-scene runtime state for Level 3 -> Level 4 (霓虹喵城 -> 穹顶商店 -> B04 圆头猫 -> v1.5 双结局分支).
/// Tracks both TotalCollectedFragments (8/9) and HeldFragmentCount (0 after Ending 1 Entrust, 8 after Ending 2 Share per v1.5 line 427/524).
/// </summary>
public static class Level04SessionState
{
    // Enter Level 4 with 6/9 -> Second Eave Map Fragment 7/9 -> B04 Guardian Token 8/9
    public static int BaseFragmentsFromPrevLevels = 6;
    public const int TotalGameFragments = 9;

    public static int FishCoins = 45;
    public static int SavedLives = 9;
    public static float SavedEnergy = 50f;
    public static bool PipesEnabled = true;

    // Equipment slots (Q04-H, Q04-N, Q04-T) —— 旧版三个固定饰品，仅保留给旧存档字段；
    // v1.5 的 15 件 × 4 品质装备见下方 EquipSetsV15 / EquipQualitiesV15。
    public static bool HasNeonEarClip;
    public static bool HasSquareCollar;
    public static bool HasDualTailRing;
    public static int RemainingNeckShields;

    // ===== v1.5 装备（EquipmentV15.cs）：下标 = 部位 头0 / 颈1 / 尾2，空位 = -1 =====
    public static int[] EquipSetsV15 = { -1, -1, -1 };
    public static int[] EquipQualitiesV15 = { -1, -1, -1 };
    public static EquipShopStateV15 ShopV15 = new EquipShopStateV15();

    // Active skills (1..4)
    public static bool UnlockedClawDash = true;
    public static bool UnlockedGroundSlam = true;
    public static bool UnlockedOwlGlide = true;
    public static bool UnlockedYuantouHiss = false;

    // v1.5 Dual Ending state flags (Section 7.4, line 427 & 524)
    public static bool EntrustEndingFinalized = false; // Ending 1: collected 8/9, currently held = 0!
    public static bool SharedWormholeOpened = false;   // Ending 2: persuaded Yuantou, M08 wormhole open!
    public static bool Level5EntrySaved = false;       // Written upon entering M08 wormhole!

    private static readonly HashSet<string> CollectedFragmentIds = new HashSet<string>();
    private static readonly HashSet<string> ClaimedBossRewardIds = new HashSet<string>();

    private struct BossEntrySnapshot
    {
        public bool Valid;
        public int FishCoins;
        public int Lives;
        public float Energy;
        public bool EarClip;
        public bool Collar;
        public bool TailRing;
        public List<string> Fragments;
        public int[] EquipSets;
        public int[] EquipQualities;
        public EquipShopStateV15 Shop;
    }

    private static BossEntrySnapshot bossSnapshot;
    public static bool BoughtAnythingInDomeShop;
    public static string EndingOutcomeMessage = "";

    public static void StartWorkshop()
    {
        ResetFullLevel04Run();
        BaseFragmentsFromPrevLevels = 4;
        UnlockedOwlGlide = false;
    }

    public static bool Feather()
    {
        if (!ClaimedBossRewardIds.Add("B03")) return false;
        CollectedFragmentIds.Add("B03");
        UnlockedOwlGlide = true;
        return true;
    }

    /// <summary>Total fragments collected during this run (reaches 8/9 after claiming Yuantou token).</summary>
    public static int CurrentFragmentCount
    {
        get { return Mathf.Min(TotalGameFragments, BaseFragmentsFromPrevLevels + CollectedFragmentIds.Count); }
    }

    /// <summary>Currently held fragments: becomes 0 when Ending 1 (交托) hands over all 8 fragments to Yuantou Cat!</summary>
    public static int HeldFragmentCount
    {
        get { return EntrustEndingFinalized ? 0 : CurrentFragmentCount; }
    }

    public static bool HasFragment(string fragmentId)
    {
        return CollectedFragmentIds.Contains(fragmentId);
    }

    public static bool TryCollectFragment(string fragmentId)
    {
        if (string.IsNullOrEmpty(fragmentId)) return false;
        return CollectedFragmentIds.Add(fragmentId);
    }

    public static bool HasClaimedBossReward(string bossId)
    {
        return ClaimedBossRewardIds.Contains(bossId);
    }

    /// <summary>
    /// Idempotent B04 Skill Token reward grant (unlocks Key 4 圆头哈气 + Guardian Fragment -> 8/9).
    /// </summary>
    public static bool TryGrantYuantouVictoryRewards()
    {
        if (!ClaimedBossRewardIds.Add("B04_Yuantou")) return false;
        CollectedFragmentIds.Add("L04_B04_BossFragment");
        UnlockedYuantouHiss = true;
        return true;
    }

    public static void FinalizeEntrustEnding()
    {
        EntrustEndingFinalized = true;
        SharedWormholeOpened = false;
        Level5EntrySaved = false;
        EndingOutcomeMessage = "【结局一 · 交托达成】本局收集 " + CurrentFragmentCount + "/9 · 当前持有 0（已交由圆头猫守护，本局完结）";
    }

    public static void OpenSharedWormholeForLevel5()
    {
        EntrustEndingFinalized = false;
        SharedWormholeOpened = true;
        EndingOutcomeMessage = "【劝说成功 · 星潮虫洞已开启】当前持有 " + HeldFragmentCount + "/9 碎片，前往右侧 M08 星潮虫洞按 [E] 进入第五关！";
    }

    public static void RecordLevel5WormholeEntry(int lives, float energy)
    {
        SavedLives = Mathf.Clamp(lives, 1, 9);
        SavedEnergy = Mathf.Clamp(energy, 0f, 100f);
        Level5EntrySaved = true;
        EndingOutcomeMessage = "【第五关入口存档已写入】持有 " + HeldFragmentCount + "/9 碎片 + 四项主动技能（冲刺/撼地掌/夜枭滑翔/圆头哈气）！";
    }

    public static void SavePreBossSnapshot(int currentLives, float currentEnergy)
    {
        bossSnapshot = new BossEntrySnapshot
        {
            Valid = true,
            FishCoins = FishCoins,
            Lives = Mathf.Clamp(currentLives, 1, 9),
            Energy = currentEnergy,
            EarClip = HasNeonEarClip,
            Collar = HasSquareCollar,
            TailRing = HasDualTailRing,
            Fragments = new List<string>(CollectedFragmentIds),
            EquipSets = (int[])EquipSetsV15.Clone(),
            EquipQualities = (int[])EquipQualitiesV15.Clone(),
            Shop = ShopV15 != null ? ShopV15.Clone() : new EquipShopStateV15()
        };
        SavedLives = bossSnapshot.Lives;
        SavedEnergy = bossSnapshot.Energy;
        RemainingNeckShields = HasSquareCollar ? 2 : 0;
    }

    public static void RestorePreBossSnapshot()
    {
        if (!bossSnapshot.Valid) return;
        FishCoins = bossSnapshot.FishCoins;
        SavedLives = bossSnapshot.Lives;
        SavedEnergy = bossSnapshot.Energy;
        HasNeonEarClip = bossSnapshot.EarClip;
        HasSquareCollar = bossSnapshot.Collar;
        HasDualTailRing = bossSnapshot.TailRing;
        RemainingNeckShields = HasSquareCollar ? 2 : 0;
        for (int i = 0; i < 3; i++)
        {
            EquipSetsV15[i] = bossSnapshot.EquipSets != null ? bossSnapshot.EquipSets[i] : -1;
            EquipQualitiesV15[i] = bossSnapshot.EquipQualities != null ? bossSnapshot.EquipQualities[i] : -1;
        }
        ShopV15 = bossSnapshot.Shop != null ? bossSnapshot.Shop.Clone() : new EquipShopStateV15();
        UnlockedYuantouHiss = false;
        EntrustEndingFinalized = false;
        SharedWormholeOpened = false;
        Level5EntrySaved = false;
        EndingOutcomeMessage = "";
        ClaimedBossRewardIds.Remove("B04_Yuantou");
        CollectedFragmentIds.Clear();
        foreach (string id in bossSnapshot.Fragments) CollectedFragmentIds.Add(id);
    }

    public static void ResetFullLevel04Run()
    {
        BaseFragmentsFromPrevLevels = 6;
        UnlockedOwlGlide = true;
        FishCoins = 45;
        SavedLives = 9;
        SavedEnergy = 50f;
        PipesEnabled = true;
        HasNeonEarClip = false;
        HasSquareCollar = false;
        HasDualTailRing = false;
        RemainingNeckShields = 0;
        for (int i = 0; i < 3; i++) { EquipSetsV15[i] = -1; EquipQualitiesV15[i] = -1; }
        ShopV15 = new EquipShopStateV15();
        UnlockedYuantouHiss = false;
        BoughtAnythingInDomeShop = false;
        EntrustEndingFinalized = false;
        SharedWormholeOpened = false;
        Level5EntrySaved = false;
        EndingOutcomeMessage = "";
        CollectedFragmentIds.Clear();
        ClaimedBossRewardIds.Clear();
        NeonCityRoute.ResetQuota();
        bossSnapshot = default;
    }
}
}
