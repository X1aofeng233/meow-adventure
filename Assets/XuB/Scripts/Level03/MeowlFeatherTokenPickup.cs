using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Official v1.5 S03_夜枭滑翔 animated Feather Skill Token + Light Beam dropped upon defeating B03 Meowl!
/// Replaces the old text-only placeholder; touching unlocks Key 3 夜枭滑翔, grants 6/9 Guardian Fragment, and tops up energy to 25 if < 25.
/// </summary>
public class MeowlFeatherTokenPickup : MonoBehaviour
{
    public SpriteRenderer tokenRenderer;
    public SpriteRenderer beamRenderer;

    private Sprite[] tokenFrames;
    private Sprite[] beamFrames;
    private Vector3 basePos;

    private void Awake()
    {
        tokenFrames = WorkshopArt.Frames("FeatherToken", 12);
        beamFrames = WorkshopArt.Frames("FeatherBeam", 8);
    }

    private void OnEnable()
    {
        basePos = transform.position;
    }

    private void Update()
    {
        transform.position = basePos + new Vector3(0f, Mathf.Sin(Time.time * 3.8f) * 0.10f, 0f);
        if (tokenFrames == null || tokenFrames.Length == 0) tokenFrames = WorkshopArt.Frames("FeatherToken", 12);
        if (beamFrames == null || beamFrames.Length == 0) beamFrames = WorkshopArt.Frames("FeatherBeam", 8);

        if (tokenRenderer != null && tokenFrames != null && tokenFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * 10f) % tokenFrames.Length;
            if (tokenFrames[idx] != null) tokenRenderer.sprite = tokenFrames[idx];
        }
        if (beamRenderer != null && beamFrames != null && beamFrames.Length > 0)
        {
            int idx = Mathf.FloorToInt(Time.time * 10f) % beamFrames.Length;
            if (beamFrames[idx] != null) beamRenderer.sprite = beamFrames[idx];
        }
    }
}
}
