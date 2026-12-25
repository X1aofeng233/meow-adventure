using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Catnip healing supply pickup (P04 = +1 heart, P06 = +3 hearts, Boss P08 = full 9 hearts per v1.5 line 333).
/// Full-HP Hajimi leaves the pickup untouched in the room ("满血留在房间，不能储存").
/// </summary>
[RequireComponent(typeof(BoxCollider2D))]
public class CatnipSupplyPickup : MonoBehaviour
{
    public int healHearts = 1;
    public bool isBossFullBundleP08 = false;
    public SpriteRenderer iconRenderer;
    public TextMesh labelMesh;
    private bool consumed;
    private Vector3 basePos;

    private void Awake()
    {
        basePos = transform.position;
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void Update()
    {
        if (consumed) return;
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 4f) * 0.08f, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (consumed || other == null) return;
        HajimiPlayerController player = other.GetComponentInParent<HajimiPlayerController>();
        if (player == null) return;

        PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
        if (hp != null && hp.CurrentLives >= 9)
        {
            Level04PlayerHUDAndSkills fullHud = player.GetComponent<Level04PlayerHUDAndSkills>();
            if (fullHud != null) fullHud.ShowToast("当前生命已满 9/9，猫薄荷留在原地备用");
            return;
        }

        consumed = true;
        if (iconRenderer != null) iconRenderer.enabled = false;
        if (labelMesh != null) labelMesh.gameObject.SetActive(false);

        int amount = isBossFullBundleP08 ? 9 : Mathf.Max(1, healHearts);
        Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
        if (hud != null)
        {
            hud.HealPlayerHearts(amount, isBossFullBundleP08 ? "拾取 P08 大束猫薄荷：生命回满 9/9！" : ("拾取猫薄荷补给：恢复生命 +" + amount));
        }
    }
}
}
