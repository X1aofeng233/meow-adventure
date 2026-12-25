using UnityEngine;

namespace Level1CanMarket
{
    /// <summary>
    /// Non-blocking contextual tutorial trigger for Level 1 (Can Market).
    /// Displays a short one-action hint when the player enters and dismisses when cleared or exited.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    public class Level1TutorialPrompt : MonoBehaviour
    {
        public const float TutorialEndX = 44.2f;

        public string promptText = "A / D  左右移动";
        public KeyCode dismissKey = KeyCode.None;
        public bool dismissOnExit = true;

        private bool inside;
        private bool dismissed;

        private void Awake()
        {
            GetComponent<BoxCollider2D>().isTrigger = true;
        }

        private void Update()
        {
            if (!inside || dismissed) return;
            if (dismissKey != KeyCode.None && Input.GetKeyDown(dismissKey))
            {
                dismissed = true;
                Level1DemoUI.ClearHint(promptText);
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (dismissed || other.GetComponentInParent<HajimiPlayerController>() == null) return;
            inside = true;
            Level1DemoUI.ShowHint(promptText);
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<HajimiPlayerController>() == null) return;
            inside = false;
            if (dismissOnExit)
            {
                Level1DemoUI.ClearHint(promptText);
            }
        }
    }
}
