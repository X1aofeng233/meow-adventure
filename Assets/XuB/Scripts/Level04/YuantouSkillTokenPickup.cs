using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// v1.5 Section 7.4 & line 117 Skill Token dropped after defeating B04 圆头猫:
/// - Plays S04_圆头哈气 animated token (Token01..12) + light pillar (Beam01..08).
/// - Touching grants:
///   1. Active Skill 4「圆头哈气」
///   2. Guardian Fragment (+1 -> cumulative 8/9)
///   3. In normal form, if current energy < 35 (base cost), tops up energy to 35 so player can test Skill 4 immediately!
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class YuantouSkillTokenPickup : MonoBehaviour
{
    public SpriteRenderer tokenRenderer;
    public SpriteRenderer beamRenderer;
    public TextMesh hintLabel;

    private Sprite[] tokenFrames;
    private Sprite[] beamFrames;
    private Vector3 basePos;
    private bool collected;

    public bool IsCollected { get { return collected || Level04SessionState.HasClaimedBossReward("B04_Yuantou"); } }

    private void Awake()
    {
        basePos = transform.position;
        GetComponent<BoxCollider2D>().isTrigger = true;
        tokenFrames = NeonGlassArt.Frames("Token", 12);
        beamFrames = NeonGlassArt.Frames("Beam", 8);
    }

    private void Update()
    {
        if (collected) return;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3.8f) * 0.12f, 0f);
        if (tokenRenderer != null && tokenFrames != null && tokenFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * 10f) % tokenFrames.Length;
            if (tokenFrames[idx] != null) tokenRenderer.sprite = tokenFrames[idx];
        }
        if (beamRenderer != null && beamFrames != null && beamFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * 10f) % beamFrames.Length;
            if (beamFrames[idx] != null) beamRenderer.sprite = beamFrames[idx];
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (collected || other == null) return;
        HajimiPlayerController player = other.GetComponentInParent<HajimiPlayerController>();
        if (player == null) return;

        ClaimToken(player);
    }

    public void ClaimToken(HajimiPlayerController player)
    {
        if (collected) return;
        collected = true;
        Level04SessionState.TryGrantYuantouVictoryRewards();

        if (player != null)
        {
            PlayerExtraActions extra = player.GetComponent<PlayerExtraActions>();
            if (extra != null && !extra.IsSuper && extra.Energy < 35f)
            {
                extra.AddEnergy(35f - extra.Energy);
            }
            Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null)
            {
                hud.TriggerScreenWhiteFlash(0.20f, "拾取圆头哈气信物！已解锁 [4键 圆头哈气]，碎片 8/9！靠近圆头猫按 [E] 对话选择去向");
            }
        }

        gameObject.SetActive(false);
    }
}
}
