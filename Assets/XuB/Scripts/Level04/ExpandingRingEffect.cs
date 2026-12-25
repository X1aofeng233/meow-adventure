using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Expanding radial wave visual for active skill 4「圆头哈气」.
/// </summary>
public class ExpandingRingEffect : MonoBehaviour
{
    private float elapsed;
    private SpriteRenderer sr;

    private void Awake()
    {
        sr = GetComponent<SpriteRenderer>();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        float t = Mathf.Clamp01(elapsed / 0.35f);
        float d = Mathf.Lerp(1.2f, 8.0f, t);
        transform.localScale = new Vector3(d, d, 1f);
        if (sr != null) sr.color = new Color(0.32f, 0.96f, 1f, (1f - t) * 0.85f);
        if (elapsed >= 0.35f) Destroy(gameObject);
    }
}
}
