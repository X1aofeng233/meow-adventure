using UnityEngine;

namespace Level2ManboForest
{
    public class CameraFollow2D : MonoBehaviour
    {
        public Transform target;
        public Vector3 offset = new Vector3(1.5f, 1.5f, -10f);
        public float smoothSpeed = 7f;
        public bool useBounds = true;
        public Vector2 minBounds = new Vector2(6f, 4f);
        public Vector2 maxBounds = new Vector2(68f, 15f);

        private void LateUpdate()
        {
            if (target == null)
            {
                HajimiPlayerController player = FindObjectOfType<HajimiPlayerController>();
                if (player != null) target = player.transform;
                else return;
            }

            Vector3 desired = target.position + offset;
            if (useBounds)
            {
                desired.x = Mathf.Clamp(desired.x, minBounds.x, maxBounds.x);
                desired.y = Mathf.Clamp(desired.y, minBounds.y, maxBounds.y);
            }
            desired.z = offset.z;

            transform.position = Vector3.Lerp(transform.position, desired, smoothSpeed * Time.deltaTime);
        }
    }
}
