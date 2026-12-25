using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// R5 Dome Station Shop counter interactable (M11-A/B).
/// </summary>
public class DomeShopInteractable : MonoBehaviour, ILevel04Interactable
{
    public RoomProgressGate prerequisiteGate;
    public Vector2 interactOffset = new Vector2(0f, 0.5f);
    public float radius = 1.6f;

    public Vector2 InteractionPoint { get { return (Vector2)transform.position + interactOffset; } }
    public float InteractionRadius { get { return radius; } }
    public string PromptText { get { return "[E] 穹顶装备商店（比较头饰 / 颈饰 / 尾饰）"; } }
    public bool CanInteractNow { get { return prerequisiteGate == null || prerequisiteGate.IsUnlocked; } }

    private void OnEnable() { Level04InteractionManager.Register(this); }
    private void OnDisable() { Level04InteractionManager.Unregister(this); }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        Level04EnemyProjectile.ClearAllProjectiles();
        Level04PlayerHUDAndSkills hud = player != null ? player.GetComponent<Level04PlayerHUDAndSkills>() : FindObjectOfType<Level04PlayerHUDAndSkills>();
        if (hud != null) hud.OpenDomeShopModal();
    }
}
}
