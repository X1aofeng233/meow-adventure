using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Projectile fired by E17 霓虹耳机猫, E18 长衣巷影猫, and E20 霓虹巡夜猫.
/// Automatically cleared when entering R5 Dome Station safe zone.
/// </summary>
public class Level04EnemyProjectile : MonoBehaviour
{
    public Vector2 velocity;
    public float maxLifetime = 3.2f;
    public LayerMask groundLayer;
    private float spawnTime;

    private void Awake()
    {
        spawnTime = Time.time;
    }

    private void Update()
    {
        transform.position += (Vector3)(velocity * Time.deltaTime);
        if (Time.time - spawnTime >= maxLifetime)
        {
            Destroy(gameObject);
            return;
        }

        // Check ground block
        Collider2D wall = Physics2D.OverlapCircle(transform.position, 0.12f, groundLayer);
        if (wall != null && !wall.isTrigger && wall.GetComponent<PlatformEffector2D>() == null)
        {
            Destroy(gameObject);
            return;
        }

        // Check player hit
        HajimiPlayerController player = FindObjectOfType<HajimiPlayerController>();
        if (player != null)
        {
            BoxCollider2D pBox = player.GetComponent<BoxCollider2D>();
            if (pBox != null && pBox.OverlapPoint(transform.position))
            {
                Level04PlayerHUDAndSkills hud = player.GetComponent<Level04PlayerHUDAndSkills>();
                if (hud != null && hud.TryAbsorbDamageWithShield())
                {
                    Destroy(gameObject);
                    return;
                }
                PlayerTestHealth hp = player.GetComponent<PlayerTestHealth>();
                if (hp != null) hp.TryTakeDamage(transform.position);
                Destroy(gameObject);
            }
        }
    }

    public static void ClearAllProjectiles()
    {
        foreach (Level04EnemyProjectile p in FindObjectsOfType<Level04EnemyProjectile>())
        {
            if (p != null) Destroy(p.gameObject);
        }
    }
}
}
