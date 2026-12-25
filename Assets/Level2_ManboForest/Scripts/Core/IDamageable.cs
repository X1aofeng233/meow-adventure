using UnityEngine;

namespace Level2ManboForest
{
    public interface IDamageable
    {
        void TakeDamage(int damage, Vector2 knockback, bool isTerrainKill = false, bool isBomb = false);
    }
}
