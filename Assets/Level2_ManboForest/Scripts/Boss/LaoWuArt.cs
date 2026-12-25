using UnityEngine;
using System.Collections.Generic;

namespace Level2ManboForest
{
    public class LaoWuArt : MonoBehaviour
    {
        SpriteRenderer actor, effect, rope;
        Sprite idle, stun;
        readonly Dictionary<string,Sprite[]> clips = new Dictionary<string,Sprite[]>();
        string action;
        float start, duration;

        void Awake()
        {
            actor = GetComponent<SpriteRenderer>();
            idle = actor.sprite;
            stun = Resources.Load<Sprite>("Forest/OwlStun");
            effect = new GameObject("LaoWuFX").AddComponent<SpriteRenderer>();
            effect.transform.SetParent(transform,false);
            effect.sortingOrder = actor.sortingOrder+1;
            rope = new GameObject("Canopy tether").AddComponent<SpriteRenderer>();
            rope.transform.SetParent(transform,false);
            rope.sprite = Resources.Load<Sprite>("Forest/Vine");
            rope.drawMode = SpriteDrawMode.Tiled;
            rope.sortingOrder = actor.sortingOrder-1;
            foreach(string key in new[]{"Claw","Swing","FXClaw","FXWave","FXSwing","FXDive"})
            {
                int count = key=="Claw"?5:key=="Swing"?3:key=="FXClaw"?17:16;
                var frames = new Sprite[count];
                for(int i=0;i<count;i++) frames[i]=Resources.Load<Sprite>("Forest/Owl"+key+(i+1).ToString("00"));
                clips[key]=frames;
            }
        }
        public void Play(string key,float seconds)
        {
            action=key;
            start=Time.time;
            duration=seconds;
        }
        void LateUpdate()
        {
            effect.enabled=false;
            rope.enabled=false;
            if (!actor.enabled) return;
            if (duration<=0 || Time.time-start>=duration) {actor.sprite=idle;return;}
            if (action=="Stun") {actor.sprite=stun;return;}
            float progress=(Time.time-start)/duration;
            if(action=="Swing")
            {
                Vector2 hand = (Vector2)actor.transform.position + new Vector2(actor.flipX?-.16f:.16f,.64f);
                Vector2 delta = new Vector2(0,11.6f)-hand;
                rope.enabled=true;
                rope.transform.position=hand+delta*.5f;
                rope.transform.up=delta;
                rope.size=new Vector2(.5f,delta.magnitude);
            }
            var poses=clips[action=="Swing"?"Swing":"Claw"];
            actor.sprite=poses[Mathf.Min(poses.Length-1,(int)(progress*poses.Length))];
            var fx=clips["FX"+action];
            effect.enabled=true;
            effect.flipX=actor.flipX;
            effect.sprite=fx[Mathf.Min(fx.Length-1,(int)(progress*fx.Length))];
        }
    }
}
