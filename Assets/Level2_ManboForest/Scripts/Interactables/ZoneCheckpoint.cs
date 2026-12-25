using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Updates PlayerExtraActions.spawnPoint when the player passes through a Zone checkpoint.
    /// Zero modifications to teammate scripts required.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class ZoneCheckpoint : MonoBehaviour
    {
        public string zoneName = "Zone 1";
        public Transform respawnMarker;
        private bool activated;
        private SpriteRenderer indicator;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
            indicator = GetComponentInChildren<SpriteRenderer>();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            PlayerExtraActions actions = other.GetComponentInParent<PlayerExtraActions>();
            if (actions == null) return;

            actions.spawnPoint = respawnMarker != null ? respawnMarker : transform;
            if (!activated)
            {
                activated = true;
                if (indicator != null) indicator.color = new Color(0.3f, 1f, 0.45f, 0.9f);
                Debug.Log("[Level2] Checkpoint activated: " + zoneName);
            }
        }
    }
}
