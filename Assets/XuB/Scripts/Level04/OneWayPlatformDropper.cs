using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Non-invasive companion script attached to HajimiPlayer instance:
/// Allows pressing S / DownArrow to drop through one-way platforms (PlatformEffector2D),
/// such as R4 skybridge (连廊) and B04 bell platforms (敲铃台 -> 侧台), without modifying HajimiPlayerController.cs!
/// </summary>
[RequireComponent(typeof(BoxCollider2D), typeof(Rigidbody2D))]
public class OneWayPlatformDropper : MonoBehaviour
{
    public float dropIgnoreSeconds = 0.28f;
    private BoxCollider2D playerCollider;
    private Rigidbody2D body;
    private readonly List<Collider2D> activeIgnored = new List<Collider2D>();

    private void Awake()
    {
        playerCollider = GetComponent<BoxCollider2D>();
        body = GetComponent<Rigidbody2D>();
    }

    private void Update()
    {
        if (Input.GetKeyDown(KeyCode.S) || Input.GetKeyDown(KeyCode.DownArrow))
        {
            TryDropThroughCurrentOneWayPlatforms();
        }
    }

    public bool TryDropThroughCurrentOneWayPlatforms()
    {
        if (playerCollider == null) return false;
        Bounds b = playerCollider.bounds;
        Vector2 checkCenter = new Vector2(b.center.x, b.min.y - 0.08f);
        Vector2 checkSize = new Vector2(b.size.x * 0.95f, 0.22f);
        Collider2D[] below = Physics2D.OverlapBoxAll(checkCenter, checkSize, 0f);

        bool droppedAny = false;
        foreach (Collider2D col in below)
        {
            if (col == null || col == playerCollider || col.isTrigger) continue;
            PlatformEffector2D effector = col.GetComponent<PlatformEffector2D>();
            if (effector != null && effector.useOneWay)
            {
                OneWayPlatformRule rule = col.GetComponent<OneWayPlatformRule>();
                if (rule != null && !rule.allowDropDownWithS) continue;
                StartCoroutine(TemporarilyIgnore(col));
                droppedAny = true;
            }
        }

        if (droppedAny && body != null && body.velocity.y >= -0.5f)
        {
            body.velocity = new Vector2(body.velocity.x, -2.5f);
            body.WakeUp();
        }
        return droppedAny;
    }

    private IEnumerator TemporarilyIgnore(Collider2D platformCol)
    {
        if (platformCol == null || playerCollider == null) yield break;
        Physics2D.IgnoreCollision(playerCollider, platformCol, true);
        activeIgnored.Add(platformCol);
        yield return new WaitForSeconds(dropIgnoreSeconds);
        if (platformCol != null && playerCollider != null)
        {
            Physics2D.IgnoreCollision(playerCollider, platformCol, false);
        }
        activeIgnored.Remove(platformCol);
    }

    private void OnDisable()
    {
        if (playerCollider == null) return;
        foreach (Collider2D col in activeIgnored)
        {
            if (col != null) Physics2D.IgnoreCollision(playerCollider, col, false);
        }
        activeIgnored.Clear();
    }
}
}
