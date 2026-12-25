using UnityEngine;

// A continuous test hazard; player invincibility prevents damage every physics tick.
[RequireComponent(typeof(BoxCollider2D))]
public class DamageTestZone : MonoBehaviour
{
    private void Reset()
    {
        GetComponent<BoxCollider2D>().isTrigger = true;
    }

    private void OnTriggerEnter2D(Collider2D other) { TryDamage(other); }
    private void OnTriggerStay2D(Collider2D other) { TryDamage(other); }

    private void TryDamage(Collider2D other)
    {
        PlayerTestHealth health = other.GetComponentInParent<PlayerTestHealth>();
        if (health != null) health.TryTakeDamage(transform.position);
    }
}
