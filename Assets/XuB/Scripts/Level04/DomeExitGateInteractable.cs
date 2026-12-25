using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// R5 Dome Station Exit Gate -> opens exit confirmation dialog ("直接挑战圆头猫？" / "保留当前装备进入战斗？")
/// without any mandatory purchase threshold (L04 07).
/// </summary>
public class DomeExitGateInteractable : MonoBehaviour, ILevel04Interactable
{
    public RoomProgressGate prerequisiteGate;
    public Vector2 interactOffset = new Vector2(0f, 0.5f);
    public float radius = 1.6f;

    public Vector2 InteractionPoint { get { return (Vector2)transform.position + interactOffset; } }
    public float InteractionRadius { get { return radius; } }
    public string PromptText
    {
        get
        {
            bool isL03 = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name.Contains("Level03");
            return isL03 ? "[E] 出站确认（前往 B03 Meowl 装罐车间检修台）" : "[E] 出站确认（前往圆头猫穹顶战场）";
        }
    }
    public bool CanInteractNow { get { return prerequisiteGate == null || prerequisiteGate.IsUnlocked; } }

    private void OnEnable() { Level04InteractionManager.Register(this); }
    private void OnDisable() { Level04InteractionManager.Unregister(this); }

    public void ExecuteInteraction(HajimiPlayerController player)
    {
        Level04EnemyProjectile.ClearAllProjectiles();
        Level04PlayerHUDAndSkills hud = player != null ? player.GetComponent<Level04PlayerHUDAndSkills>() : FindObjectOfType<Level04PlayerHUDAndSkills>();
        if (hud != null) hud.OpenDomeExitConfirmModal();
    }
}
}
