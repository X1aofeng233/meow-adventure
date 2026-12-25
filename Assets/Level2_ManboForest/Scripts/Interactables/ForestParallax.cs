using UnityEngine;
namespace Level2ManboForest
{
    [DefaultExecutionOrder(200)]
    public class ForestParallax : MonoBehaviour
    {
        void LateUpdate()
        {
            var p = transform.parent.position;
            transform.localPosition = new Vector3(Mathf.Clamp((18-p.x)*.13f,-7,7),Mathf.Clamp(-p.y*.13f,-1.6f,0),11);
        }
    }
}
