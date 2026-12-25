using System;
using System.Text;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// v1.5 第 03 / 05 章：五套 × 三部位 = 15 件饰品，普通 / 稀有 / 史诗 / 传说四档品质。
/// 这里是纯数据 + 纯计算（不依赖场景对象），场景脚本从这里取当前装备的加成。
///
/// 品质倍率（2026-12-23 组内讨论版）：
///   普通 1.00 / 稀有 1.40 / 史诗 1.90 / 传说 2.50 —— 只放大带 % 的属性。
///   Q03-H 额上护目镜的「K 推动距离」暂时沿用 v1.5 旧倍率 1.00 / 1.25 / 1.50 / 1.75
///   （3.000 / 3.125 / 3.250 / 3.375 格），等组里讨论完再改 PushUsesLegacyQualityCurve。
///   固定值不放大：擦击 0.5 下、三件奖励、判定次数、能量上限。
///
/// 品质在商店生成 Offer 时决定，没有升级途径。
/// </summary>
public static class EquipmentV15
{
    public const int SlotCount = 3;
    public const int SetCount = 5;
    public const int QualityCount = 4;
    public const int ItemCount = 15;

    public static readonly string[] SlotNames = { "头", "颈", "尾" };
    public static readonly string[] QualityNames = { "普通", "稀有", "史诗", "传说" };
    public static readonly string[] QualityCodes = { "普通", "稀有", "史诗", "传说" };

    // 2026-12-23 新品质曲线（线性 → 递增）
    public static readonly float[] NewQualityMult = { 1.00f, 1.40f, 1.90f, 2.50f };
    // v1.5 原文倍率（Q03-H 推动距离暂时沿用）
    public static readonly float[] LegacyQualityMult = { 1.00f, 1.25f, 1.50f, 1.75f };

    public static readonly int[] PriceByQuality = { 12, 20, 32, 48 };
    public static readonly int[] WeightByQuality = { 55, 30, 12, 3 };

    public static readonly string[] SetNames = { "夜市围巾", "森林叶语", "工坊补丁", "霓虹夜行", "喵星旅行" };
    public static readonly string[] SetRoles = { "贴身战斗", "跑酷衔接", "推动和机关", "闪避反击", "技能循环" };

    public static readonly string[][] ItemNames =
    {
        new[] { "折边布帽", "鱼骨纹短围巾", "红绳鱼牌" },
        new[] { "双叶冠", "木珠叶坠", "编藤尾环" },
        new[] { "额上护目镜", "螺帽领巾", "补丁尾套" },
        new[] { "霓虹耳夹", "方灯项圈", "双色尾环" },
        new[] { "透明半罩", "星环项圈", "彗星尾环" }
    };

    /// <summary>每件「普通品质」的百分比基数（Q05 为 −10% 的 10）。</summary>
    public static readonly float[] BasePercent =
    {
        12f, 10f, 10f,   // Q01 贴身战斗
        20f, 20f, 25f,   // Q02 跑酷衔接
        20f, 20f, 25f,   // Q03 推动和机关
        12f, 10f, 20f,   // Q04 闪避反击
        10f, 10f, 10f    // Q05 技能循环
    };

    // ---- v1.5 9.1 基准值（只用于从 % 换算成最终数值）----
    public const float BaseAttackReach = 1.6f;
    public static readonly float[] BaseJStartup = { 0.10f, 0.12f, 0.14f };
    public const float BaseJRecovery = 0.15f;
    public const float BaseGroundAccel = 40f;
    public const float BaseAirAccel = 28f;
    public const float BaseLandRecovery = 0.08f;
    public const float BasePushDistance = 2.5f;
    public const float BaseKRecovery = 0.25f;
    public const float BaseTerrainExtra = 18f;
    public const float BaseDodgeCooldown = 1.10f;
    public const float BaseDodgeDistance = 2.6f;
    public const float BaseDodgeRecovery = 0.10f;

    public static readonly string[] SkillNames = { "探爪冲刺", "老吴撼地掌", "夜枭滑翔", "圆头哈气" };
    public static readonly float[] SkillCostBase = { 20f, 30f, 25f, 35f };
    public static readonly float[] SkillCooldownBase = { 5f, 7f, 8f, 8f };

    /// <summary>Q03-H 的推动距离暂时沿用 v1.5 原倍率；其余 14 件用新倍率。</summary>
    public const bool PushUsesLegacyQualityCurve = true;
    public const int PushItemId = 6; // 工坊补丁(Q03) · 头 · 额上护目镜

    public static int ItemId(int setId, int slot) { return setId * SlotCount + slot; }
    public static int SetOf(int itemId) { return itemId / SlotCount; }
    public static int SlotOf(int itemId) { return itemId % SlotCount; }

    public static string ItemName(int itemId) { return ItemNames[SetOf(itemId)][SlotOf(itemId)]; }
    public static string ItemCode(int itemId) { return "Q0" + (SetOf(itemId) + 1) + "-" + "HNT"[SlotOf(itemId)]; }
    public static string ItemFullName(int itemId) { return ItemCode(itemId) + " " + ItemName(itemId); }

    public static float QualityScale(int itemId, int quality)
    {
        int q = Mathf.Clamp(quality, 0, QualityCount - 1);
        if (PushUsesLegacyQualityCurve && itemId == PushItemId) return LegacyQualityMult[q];
        return NewQualityMult[q];
    }

    /// <summary>该件在该品质下的「有效百分比」（如 12 × 1.40 = 16.8）。</summary>
    public static float Percent(int itemId, int quality)
    {
        if (itemId < 0 || itemId >= ItemCount || quality < 0) return 0f;
        return BasePercent[itemId] * QualityScale(itemId, quality);
    }

    // ================= 单件 → 最终数值 =================
    public static float AttackReach(int q) { return BaseAttackReach * (1f + Percent(0, q) / 100f); }
    public static float JStartup(int segment, int q) { return BaseJStartup[Mathf.Clamp(segment, 0, 2)] * (1f - Percent(1, q) / 100f); }
    public static float JRecovery(int q) { return BaseJRecovery * (1f - Percent(2, q) / 100f); }
    public static float GroundAccel(int q) { return BaseGroundAccel * (1f + Percent(3, q) / 100f); }
    public static float AirAccel(int q) { return BaseAirAccel * (1f + Percent(4, q) / 100f); }
    public static float LandRecovery(int q) { return BaseLandRecovery * (1f - Percent(5, q) / 100f); }
    public static float PushDistance(int q) { return BasePushDistance * (1f + Percent(PushItemId, q) / 100f); }
    public static float KRecovery(int q) { return BaseKRecovery * (1f - Percent(7, q) / 100f); }
    public static float TerrainExtraEnergy(int q) { return BaseTerrainExtra * (1f + Percent(8, q) / 100f); }
    public static int TerrainEnergyTotal(int q) { return HalfUp(6f + TerrainExtraEnergy(q)); }
    public static float DodgeCooldown(int q) { return BaseDodgeCooldown * (1f - Percent(9, q) / 100f); }
    public static float DodgeDistance(int q) { return BaseDodgeDistance * (1f + Percent(10, q) / 100f); }
    public static float DodgeRecovery(int q) { return BaseDodgeRecovery * (1f - Percent(11, q) / 100f); }

    public static int SkillCost(int skillIndex, int q)
    {
        float v = SkillCostBase[skillIndex] * (1f - Percent(12, q) / 100f);
        return Mathf.CeilToInt(v - 0.0001f); // 向上取整
    }

    public static float SkillCooldown(int skillIndex, int q)
    {
        float v = SkillCooldownBase[skillIndex] * (1f - Percent(13, q) / 100f);
        return Round2(v); // 保留两位小数
    }

    /// <summary>对某个基础回能值应用 Q05-T 能量收益，四舍五入到整数。</summary>
    public static int EnergyAfterGain(int baseValue, int q)
    {
        return HalfUp(baseValue * (1f + Percent(14, q) / 100f));
    }

    public static int HalfUp(float v) { return (int)Math.Floor(v + 0.5f + 0.00001f); }
    public static float Round2(float v) { return (float)Math.Floor(v * 100f + 0.5f + 0.00001f) / 100f; }

    // ================= 当前穿戴 → 汇总加成 =================

    /// <summary>sets/quals 各 3 项：下标是部位 头0/颈1/尾2；空位 = -1。</summary>
    public static bool IsFullSet(int[] sets, int[] quals, int setId)
    {
        if (sets == null || quals == null) return false;
        for (int i = 0; i < SlotCount; i++)
            if (sets[i] != setId || quals[i] < 0) return false;
        return true;
    }

    private static float StatePercent(int[] sets, int[] quals, int itemId)
    {
        if (sets == null || quals == null) return 0f;
        int slot = SlotOf(itemId);
        if (sets[slot] != SetOf(itemId) || quals[slot] < 0) return 0f;
        return Percent(itemId, quals[slot]);
    }

    public static EquipTotalsV15 Compute(int[] sets, int[] quals)
    {
        EquipTotalsV15 t = new EquipTotalsV15();
        if (sets == null || quals == null || sets.Length < 3 || quals.Length < 3) return t;

        t.attackReachPct = StatePercent(sets, quals, 0);
        t.jStartupPct = StatePercent(sets, quals, 1);
        t.jRecoveryPct = StatePercent(sets, quals, 2);
        t.groundAccelPct = StatePercent(sets, quals, 3);
        t.airAccelPct = StatePercent(sets, quals, 4);
        t.landRecoveryPct = StatePercent(sets, quals, 5);
        t.pushDistancePct = StatePercent(sets, quals, 6);
        t.kRecoveryPct = StatePercent(sets, quals, 7);
        t.terrainEnergyPct = StatePercent(sets, quals, 8);
        t.dodgeCooldownPct = StatePercent(sets, quals, 9);
        t.dodgeDistancePct = StatePercent(sets, quals, 10);
        t.dodgeRecoveryPct = StatePercent(sets, quals, 11);
        t.skillCostPct = StatePercent(sets, quals, 12);
        t.skillCooldownPct = StatePercent(sets, quals, 13);
        t.energyGainPct = StatePercent(sets, quals, 14);

        t.setQ01 = IsFullSet(sets, quals, 0);
        t.setQ02 = IsFullSet(sets, quals, 1);
        t.setQ03 = IsFullSet(sets, quals, 2);
        t.setQ04 = IsFullSet(sets, quals, 3);
        t.setQ05 = IsFullSet(sets, quals, 4);

        // Q04-T 的擦击 0.5 下（固定），Q04 三件后 → 1 下（固定，不随品质）
        bool tailQ04 = sets[2] == 3 && quals[2] >= 0;
        t.dodgeScratchHits = tailQ04 ? (t.setQ04 ? 1f : 0.5f) : 0f;
        // Q05 三件：超级猫咪 15 → 20 s
        t.superDuration = t.setQ05 ? 20f : 15f;
        // Q03 三件：地形杀每只多 1 鱼干币
        t.terrainCoinBonus = t.setQ03 ? 1 : 0;
        // Q02 三件：二段跳后安全落地，跑速 +12% 持续 1.5 s（固定，不随品质）
        t.setQ02RunSpeedPct = t.setQ02 ? 12f : 0f;
        t.setQ02RunSpeedSeconds = t.setQ02 ? 1.5f : 0f;

        return t;
    }

    /// <summary>运行时把 Level04SessionState 的当前装备换算成汇总加成。</summary>
    public static EquipTotalsV15 Current()
    {
        return Compute(Level04SessionState.EquipSetsV15, Level04SessionState.EquipQualitiesV15);
    }

    // ================= 商店：生成 / 刷新 / 购买 =================

    /// <summary>该槽的品质下限：空槽 0（普通），已穿品质即下限。</summary>
    public static int QualityFloor(int slot, int[] quals)
    {
        if (quals == null || slot < 0 || slot >= SlotCount) return 0;
        return quals[slot] >= 0 ? quals[slot] : 0;
    }

    /// <summary>按当前槽位下限，从 55/30/12/3 的剩余权重重抽一个品质。</summary>
    public static int RollQuality(int minQuality)
    {
        int lo = Mathf.Clamp(minQuality, 0, QualityCount - 1);
        int total = 0;
        for (int q = lo; q < QualityCount; q++) total += WeightByQuality[q];
        int r = UnityEngine.Random.Range(0, total);
        for (int q = lo; q < QualityCount; q++)
        {
            if (r < WeightByQuality[q]) return q;
            r -= WeightByQuality[q];
        }
        return QualityCount - 1;
    }

    /// <summary>普通货架：三件独立抽套装和品质。品质受槽位下限限制；
    /// 与当前穿戴同款同品质时只重抽套装（品质不变）。</summary>
    public static EquipOfferV15 RollOffer(int slot, int[] sets, int[] quals)
    {
        int quality = RollQuality(QualityFloor(slot, quals));
        int set = UnityEngine.Random.Range(0, SetCount);
        if (sets != null && quals != null)
        {
            int guard = 0;
            while (sets[slot] == set && quals[slot] == quality && guard++ < 64)
                set = UnityEngine.Random.Range(0, SetCount);
        }
        return new EquipOfferV15 { set = set, quality = quality, sold = false };
    }

    /// <summary>定向选购：套装指定，品质固定为该部位下限。</summary>
    public static EquipOfferV15 MakeDirectedOffer(int slot, int chosenSet, int[] quals)
    {
        return new EquipOfferV15 { set = chosenSet, quality = QualityFloor(slot, quals), sold = false };
    }

    /// <summary>第一次打开商店时补齐三格库存（重进不重置）。</summary>
    public static void EnsureShopInitialized(EquipShopStateV15 shop, int[] sets, int[] quals)
    {
        if (shop == null) return;
        if (shop.offers == null) shop.offers = new EquipOfferV15[SlotCount];
        if (shop.initialized) return;
        for (int slot = 0; slot < SlotCount; slot++) shop.offers[slot] = RollOffer(slot, sets, quals);
        shop.refreshCount = 0;
        shop.directUsed = false;
        shop.initialized = true;
    }

    public static int RefreshCost(int refreshCount)
    {
        if (refreshCount == 0) return 4;
        if (refreshCount == 1) return 8;
        return 0;
    }

    public static int PriceOf(EquipOfferV15 offer)
    {
        if (offer == null) return 0;
        return PriceByQuality[Mathf.Clamp(offer.quality, 0, QualityCount - 1)];
    }

    /// <summary>付费刷新：每店最多 2 次，依次 4 → 8；重抽三格（含售空格）。</summary>
    public static bool TryRefreshShop(EquipShopStateV15 shop, int[] sets, int[] quals, ref int coins, out string message)
    {
        message = "";
        if (shop == null) { message = "商店尚未就绪"; return false; }
        if (shop.refreshCount >= 2) { message = "本店刷新次数已用完（最多 2 次）"; return false; }
        int cost = RefreshCost(shop.refreshCount);
        if (coins < cost) { message = "鱼干币不足，刷新需要 " + cost + " 币"; return false; }
        coins -= cost;
        for (int slot = 0; slot < SlotCount; slot++) shop.offers[slot] = RollOffer(slot, sets, quals);
        shop.refreshCount++;
        message = "刷新成功：-" + cost + " 币（本店已刷新 " + shop.refreshCount + "/2 次）";
        return true;
    }

    /// <summary>买下当前 offer 并立即换装（旧件消失，无背包、无出售）。</summary>
    public static bool TryBuyOffer(EquipOfferV15 offer, int slot, int[] sets, int[] quals, ref int coins, out string message)
    {
        message = "";
        if (offer == null || offer.sold) { message = "该货位已售空，请刷新或换购"; return false; }
        int price = PriceOf(offer);
        if (coins < price) { message = "鱼干币不足（还差 " + (price - coins) + " 币）"; return false; }
        coins -= price;
        sets[slot] = offer.set;
        quals[slot] = offer.quality;
        offer.sold = true;
        message = "购买并换装：" + ItemFullName(ItemId(offer.set, slot)) + "（" + QualityNames[offer.quality] + "），-" + price + " 币";
        return true;
    }

    /// <summary>定向购买：确认才消耗当店 1 次定向；品质=该槽下限，按该品质收费。</summary>
    public static bool TryBuyDirected(int slot, int chosenSet, EquipShopStateV15 shop, int[] sets, int[] quals, ref int coins, out string message)
    {
        message = "";
        if (shop == null || shop.initialized == false) { message = "商店尚未就绪"; return false; }
        if (shop.directUsed) { message = "本店定向选购已用过（每店 1 次）"; return false; }
        if (shop.offers[slot] == null || shop.offers[slot].sold) { message = "该货位已售空，不能定向"; return false; }
        int floor = QualityFloor(slot, quals);
        if (sets[slot] == chosenSet && quals[slot] == floor) { message = "已穿同款同品质，不能定向重买"; return false; }

        EquipOfferV15 preview = MakeDirectedOffer(slot, chosenSet, quals);
        int price = PriceOf(preview);
        if (coins < price) { message = "鱼干币不足（定向需要 " + price + " 币）"; return false; }

        coins -= price;
        shop.offers[slot] = new EquipOfferV15 { set = chosenSet, quality = floor, sold = true };
        shop.directUsed = true;
        sets[slot] = chosenSet;
        quals[slot] = floor;
        message = "定向购买：" + ItemFullName(ItemId(chosenSet, slot)) + "（" + QualityNames[floor] + "），-" + price + " 币";
        return true;
    }

    // ================= 文案 =================
    public static string PctText(float p)
    {
        if (Mathf.Abs(p - Mathf.Round(p)) < 0.005f) return Mathf.Round(p).ToString("0");
        return p.ToString("0.##");
    }

    public static string EffectSummary(int itemId, int quality)
    {
        if (itemId < 0 || itemId >= ItemCount || quality < 0) return "（空）";
        float p = Percent(itemId, quality);
        switch (itemId)
        {
            case 0: return "普攻触及距离 +" + PctText(p) + "% → " + AttackReach(quality).ToString("0.###") + " u";
            case 1: return "每段 J 起手 −" + PctText(p) + "% → 首击 " + JStartup(0, quality).ToString("0.####") + " s";
            case 2: return "每段 J 收招 −" + PctText(p) + "% → " + JRecovery(quality).ToString("0.####") + " s";
            case 3: return "地面加速度 +" + PctText(p) + "% → " + GroundAccel(quality).ToString("0.#") + " 格/s²";
            case 4: return "空中水平加速度 +" + PctText(p) + "% → " + AirAccel(quality).ToString("0.#") + " 格/s²";
            case 5: return "落地恢复 −" + PctText(p) + "% → " + LandRecovery(quality).ToString("0.###") + " s";
            case 6: return "K 推动距离 +" + PctText(p) + "% → " + PushDistance(quality).ToString("0.###") + " 格（沿用旧倍率）";
            case 7: return "K 恢复 −" + PctText(p) + "% → " + KRecovery(quality).ToString("0.###") + " s";
            case 8: return "地形杀额外能量 +" + PctText(p) + "% → " + TerrainExtraEnergy(quality).ToString("0.###") + "；合计约 " + TerrainEnergyTotal(quality);
            case 9: return "闪避冷却 −" + PctText(p) + "% → " + DodgeCooldown(quality).ToString("0.###") + " s";
            case 10: return "闪避距离 +" + PctText(p) + "% → " + DodgeDistance(quality).ToString("0.###") + " 格";
            case 11: return "闪避恢复 −" + PctText(p) + "% → " + DodgeRecovery(quality).ToString("0.###") + " s；擦击 0.5 下（固定）";
            case 12: return "普通形态主动技能耗能 −" + PctText(p) + "%";
            case 13: return "主动技能基础冷却 −" + PctText(p) + "%";
            case 14: return "普通形态能量收益 +" + PctText(p) + "%";
        }
        return "";
    }

    public static string SetBonusSummary(int setId)
    {
        switch (setId)
        {
            case 0: return "夜市围巾 3 件：第三段双爪后再追抓 1 次 → 整套 5 次判定 = 4 下伤害（固定，不变品质）";
            case 1: return "森林叶语 3 件：二段跳后安全落地 → 跑速 +12%，持续 1.5 s（固定）";
            case 2: return "工坊补丁 3 件：地形每击败 1 只，多 1 鱼干币（一桶两只多 2 枚）";
            case 3: return "霓虹夜行 3 件：擦击 0.5 → 1 下（每次闪避每目标至多 1 次）";
            case 4: return "喵星旅行 3 件：超级猫咪 15 → 20 秒（只在进入时重置冷却一次）";
        }
        return "";
    }

    /// <summary>一个可读的「当前装备」字符串（给 HUD 和调试用）。</summary>
    public static string DescribeLoadout(int[] sets, int[] quals)
    {
        StringBuilder sb = new StringBuilder();
        for (int slot = 0; slot < SlotCount; slot++)
        {
            if (sets == null || quals == null || sets[slot] < 0 || quals[slot] < 0) { sb.Append("无"); }
            else sb.Append(SetNames[sets[slot]]).Append("·").Append(QualityNames[quals[slot]]).Append("(").Append(ItemNames[sets[slot]][slot]).Append(")");
            if (slot < SlotCount - 1) sb.Append(" | ");
        }
        return sb.ToString();
    }

    /// <summary>测试/调试：生成全部 15 件 × 4 品质的最终数值表。</summary>
    public static string DumpValues()
    {
        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < ItemCount; i++)
        {
            sb.Append(ItemFullName(i)).Append('\n');
            for (int q = 0; q < QualityCount; q++)
            {
                sb.Append("  ").Append(QualityNames[q]).Append(" (").Append(NewQualityMult[q].ToString("0.00")).Append("×): ")
                  .Append(Percent(i, q).ToString("0.###")).Append("%  ").Append(EffectSummary(i, q)).Append('\n');
            }
        }
        return sb.ToString();
    }
}

/// <summary>当前穿戴的汇总加成（已按品质放大后的「有效百分比」）。</summary>
public struct EquipTotalsV15
{
    public float attackReachPct, jStartupPct, jRecoveryPct;
    public float groundAccelPct, airAccelPct, landRecoveryPct;
    public float pushDistancePct, kRecoveryPct, terrainEnergyPct;
    public float dodgeCooldownPct, dodgeDistancePct, dodgeRecoveryPct;
    public float skillCostPct, skillCooldownPct, energyGainPct;

    public bool setQ01, setQ02, setQ03, setQ04, setQ05;
    public float dodgeScratchHits;     // 0 / 0.5 / 1.0（固定）
    public float superDuration;        // 15 或 20 秒
    public int terrainCoinBonus;       // Q03 套：0 或 1
    public float setQ02RunSpeedPct;    // 12
    public float setQ02RunSpeedSeconds; // 1.5

    // ---- 便捷换算 ----
    public float AttackReachScale { get { return 1f + attackReachPct / 100f; } }
    public float DodgeCooldownScale { get { return Mathf.Max(0.1f, 1f - dodgeCooldownPct / 100f); } }
    public float DodgeDistanceScale { get { return 1f + dodgeDistancePct / 100f; } }
    public float PushDistanceScale { get { return 1f + pushDistancePct / 100f; } }
    public float EnergyGainScale { get { return 1f + energyGainPct / 100f; } }
    public float SkillCostScale { get { return Mathf.Max(0.1f, 1f - skillCostPct / 100f); } }
    public float SkillCooldownScale { get { return Mathf.Max(0.1f, 1f - skillCooldownPct / 100f); } }
}

[Serializable]
public class EquipOfferV15
{
    public int set = -1;
    public int quality = 0;
    public bool sold = false;

    public EquipOfferV15 Clone() { return new EquipOfferV15 { set = set, quality = quality, sold = sold }; }
}

[Serializable]
public class EquipShopStateV15
{
    public EquipOfferV15[] offers = new EquipOfferV15[3];
    public int refreshCount = 0;
    public bool directUsed = false;
    public bool initialized = false;

    public EquipShopStateV15 Clone()
    {
        EquipShopStateV15 c = new EquipShopStateV15();
        c.offers = new EquipOfferV15[3];
        for (int i = 0; i < 3; i++) c.offers[i] = offers != null && i < offers.Length && offers[i] != null ? offers[i].Clone() : null;
        c.refreshCount = refreshCount;
        c.directUsed = directUsed;
        c.initialized = initialized;
        return c;
    }
}
}
