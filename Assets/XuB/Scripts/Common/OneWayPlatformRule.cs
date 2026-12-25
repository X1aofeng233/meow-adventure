using UnityEngine;

namespace CatAdventure.XuB
{
/// <summary>
/// Cross-level universal tag for PlatformEffector2D one-way platforms:
/// - Every platform with PlatformEffector2D (useOneWay=true) ALWAYS allows jumping UP through from below ("上穿单向平台").
/// - allowDropDownWithS controls whether pressing S / DownArrow also drops down through it (disabled only when pure death pit is directly underneath).
/// </summary>
public class OneWayPlatformRule : MonoBehaviour
{
    public bool allowDropDownWithS = true;
}
}
