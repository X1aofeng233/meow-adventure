using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// R4 Lower Vault 九命碎片 automatic pickup:
/// - Idempotent per session via unique fragmentId (L04 05: re-entering vault never double-increments).
/// - Triggers 0.2s white screen flash feedback on pickup per 第四关设计.pdf page 5.
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class VaultFragmentPickup : MonoBehaviour
{
    public string fragmentId = "L04_R4_VaultFragment";
    public SpriteRenderer iconRenderer;
    public TextMesh labelMesh;
    private Vector3 basePos;

    private void Awake()
    {
        basePos = transform.position;
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Start()
    {
        RefreshVisualState();
    }

    private void Update()
    {
        if (Level04SessionState.HasFragment(fragmentId)) return;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3.5f) * 0.12f, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null) return;
        HajimiPlayerController player = other.GetComponentInParent<HajimiPlayerController>();
        if (player == null) return;

        if (Level04SessionState.TryCollectFragment(fragmentId))
        {
            PlayerExtraActions extra = player.GetComponent<PlayerExtraActions>();
            if (extra != null && !extra.IsSuper) extra.AddEnergy(12f); // v1.5 line 295: 拾取地图碎片 +12 能量
            Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (hud != null) hud.TriggerScreenWhiteFlash(0.20f, "拾取九命碎片 (+12能量)！当前收集：" + Level04SessionState.CurrentFragmentCount + " / 9");
            Debug.Log("[Level04] Map fragment collected! Total=" + Level04SessionState.CurrentFragmentCount + "/9");
        }
        RefreshVisualState();
    }

    public void RefreshVisualState()
    {
        bool collected = Level04SessionState.HasFragment(fragmentId);
        if (iconRenderer != null)
        {
            iconRenderer.color = collected ? new Color(0.55f, 0.75f, 0.9f, 0.42f) : Color.white;
        }
        if (labelMesh != null)
        {
            labelMesh.text = collected ? "九命碎片（已拾取）" : "◆ 九命碎片（踩入拾取）";
        }
    }
}
}
