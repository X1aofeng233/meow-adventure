using UnityEngine;

namespace CatAdventure.XuB
{
[RequireComponent(typeof(BoxCollider2D))]
public class PitTestZone : MonoBehaviour
{
    private void Reset() { GetComponent<BoxCollider2D>().isTrigger = true; }
    private void OnTriggerEnter2D(Collider2D other) { Check(other); }
    private void OnTriggerStay2D(Collider2D other) { Check(other); }
    private void Check(Collider2D other)
    {
        PlayerExtraActions player = other.GetComponentInParent<PlayerExtraActions>();
        if (player != null) { player.BeginFall(); return; }
        CombatTestDummy enemy = other.GetComponentInParent<CombatTestDummy>();
        if (enemy != null) enemy.DefeatByEnvironment();
    }
}
}
