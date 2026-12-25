using System.Collections;
using UnityEngine;

namespace Level1CanMarket
{
    /// <summary>
    /// Harmless rolling empty tin can in the X 17~26 dodge tutorial zone.
    /// Shows a 1.0s ground arrow warning before rolling slowly so new players practice Shift roll safely.
    /// </summary>
    public class RollingTutorialCan : MonoBehaviour
    {
        public float startX = 23.5f;
        public float endX = 17.5f;
        public float groundY = 0.35f;
        public float rollSpeed = 4.2f;
        public float warningSeconds = 1.0f;
        public float cycleDelay = 2.6f;

        private SpriteRenderer canSr;
        private GameObject arrowObj;

        private void Start()
        {
            canSr = GetComponent<SpriteRenderer>();
            CreateArrow();
            StartCoroutine(RollLoop());
        }

        private void CreateArrow()
        {
            arrowObj = new GameObject("CanWarningArrow");
            arrowObj.transform.position = new Vector3((startX + endX) * 0.5f, groundY + 0.15f, 0f);
            arrowObj.transform.localScale = new Vector3(Mathf.Abs(startX - endX), 0.16f, 1f);
            SpriteRenderer sr = arrowObj.AddComponent<SpriteRenderer>();
            sr.sprite = Level2ManboForest.Level2SpriteFactory.GetSquare();
            sr.color = new Color(1f, 0.78f, 0.15f, 0.45f);
            sr.sortingOrder = 4;
            arrowObj.SetActive(false);
        }

        private IEnumerator RollLoop()
        {
            while (true)
            {
                transform.position = new Vector3(startX, groundY, 0f);
                if (canSr != null) canSr.enabled = false;
                if (arrowObj != null) arrowObj.SetActive(true);
                yield return new WaitForSeconds(warningSeconds);

                if (arrowObj != null) arrowObj.SetActive(false);
                if (canSr != null) canSr.enabled = true;

                while (transform.position.x > endX)
                {
                    transform.position += Vector3.left * rollSpeed * Time.deltaTime;
                    transform.Rotate(0f, 0f, 360f * Time.deltaTime);
                    yield return null;
                }

                if (canSr != null) canSr.enabled = false;
                yield return new WaitForSeconds(cycleDelay);
            }
        }
    }
}
