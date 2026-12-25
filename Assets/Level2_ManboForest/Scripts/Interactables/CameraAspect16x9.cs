using UnityEngine;

namespace Level2ManboForest
{
    /// <summary>
    /// Enforces a clean 16:9 viewport across all monitor/window aspect ratios
    /// so every teammate sees identical framing.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraAspect16x9 : MonoBehaviour
    {
        public float targetAspect = 16f / 9f;
        private Camera cam;
        private int lastW;
        private int lastH;

        private void Awake()
        {
            cam = GetComponent<Camera>();
            ApplyAspect();
        }

        private void Update()
        {
            if (Screen.width != lastW || Screen.height != lastH)
            {
                ApplyAspect();
            }
        }

        private void ApplyAspect()
        {
            if (cam == null || Screen.height <= 0) return;
            lastW = Screen.width;
            lastH = Screen.height;
            float windowAspect = (float)Screen.width / Screen.height;
            float scaleHeight = windowAspect / targetAspect;

            if (scaleHeight < 0.999f)
            {
                Rect rect = new Rect(0f, (1f - scaleHeight) * 0.5f, 1f, scaleHeight);
                cam.rect = rect;
            }
            else if (scaleHeight > 1.001f)
            {
                float scaleWidth = 1f / scaleHeight;
                Rect rect = new Rect((1f - scaleWidth) * 0.5f, 0f, scaleWidth, 1f);
                cam.rect = rect;
            }
            else
            {
                cam.rect = new Rect(0f, 0f, 1f, 1f);
            }
        }
    }
}
