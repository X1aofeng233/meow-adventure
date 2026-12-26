using UnityEngine;
namespace Paws {
// A sibling anchor keeps the sound source or landing independent from the E control.
[SelectionBase,DisallowMultipleComponent]
public sealed class MechanismPart:MonoBehaviour {
    [Tooltip("所属机关。可拖动此物体单独修改铃体或落点。")] public StagePiece owner;
    [Tooltip("勾选表示铃体中心。其他为落点地面中心。")] public bool chime;
}
}
