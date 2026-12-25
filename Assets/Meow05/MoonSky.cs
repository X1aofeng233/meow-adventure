using UnityEngine;

namespace Meow05
{
    [DefaultExecutionOrder(200)]
    public class MoonSky : MonoBehaviour
    {
        public Camera view;
        public Transform[] sky, ruins;
        public Transform[] portals;
        void LateUpdate()
        {
            var p=view.transform.position;
            // Width covers the full camera even at ultrawide resolutions.
            float h=Mathf.Max(12.6f,view.orthographicSize*2.04f,view.orthographicSize*view.aspect*.74f);
            for(int i=0;i<sky.Length;i++){
                sky[i].localScale=ruins[i].localScale=Vector3.one*(h/6);
                sky[i].position=new Vector3(p.x+h*.56f-p.x*.062f+(i-1)*3*h,p.y+.24f,5);
                ruins[i].position=new Vector3(p.x+h*.75f-p.x*.29f+(i-1)*3*h,p.y-.42f,4);
            }
            float pulse=1+.035f*Mathf.Sin(Time.time*3.5f);
            foreach(var t in portals)t.localScale=new Vector3(pulse,pulse,1);
        }
    }
}
