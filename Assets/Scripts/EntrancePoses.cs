using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    readonly struct Portrait {
        public readonly string key;
        public readonly float frame,x,y,z,angle;
        public readonly bool left;
        public Portrait(string key,float frame,float x,float y,float z,bool left,float angle=0){
            this.key=key;this.frame=frame;this.x=x;this.y=y;this.z=z;this.left=left;this.angle=angle;
        }
    }
    // Timings and foot anchors from the selected 960 x 540 Moonshadow storyboard.
    static float Phase(float a,float start,float end)=>InverseLerp(start,end,a);
    static float Curve(float a,float start,float end)=>SmoothStep(0,1,Phase(a,start,end));
    static Portrait PickPortrait(int id,float t,float u,float h0){
        float hold=Curve(h0,.13f,1.42f),bob=Sin(Max(0,h0-.125f)*3.48f),j=Curve(h0,-.094f,.034f);
        float wink=t-u;
        if(id==1){
            if(t<.34f)return new Portrait("B01attack",0,610,434,2.5f,true);
            if(t<.56f)return new Portrait("B01attack",2+4*Phase(t,.34f,.56f),613,434,2.54f,true);
            if(t<.69f)return new Portrait("B01attack",7+Phase(t,.56f,.69f)*1.9f,595-60*Curve(t,.56f,.69f),434-50*Curve(t,.56f,.69f),2.43f,true);
            if(t<1.025f){float q=Phase(t,.69f,1.025f);return new Portrait("B01attack",9+3.99f*q,562-257*q,383+51*q-85*Sin(PI*q),2.08f,true,-.095f+.36f*q);}
            if(u<-.13f)return new Portrait("B01attack",13,296,435,2.56f,true);
            if(u<.38f)return new Portrait("B01weak",2+9*Phase(u,-.13f,.38f),307,435,2.62f,true);
            if(h0<-.33f){float dash=Curve(u,.38f,.58f);return new Portrait("B01weak",1,325+210*dash,435-35*Sin(dash*PI),2.43f,true);}
            if(h0<-.15f)return new Portrait("B01attack",2+4*Curve(h0,-.36f,-.15f),542,435,2.92f,true);
            if(h0<-.068f)return new Portrait("B01attack",7,554,415,2.7f,true);
            return new Portrait("B01attack",9+Min(3,Floor(hold*4)),Lerp(545,518,j)-45*hold,414+9*hold+2*bob,2.59f+j*.17f+.15f*hold,true,.074f+.034f*hold);
        }
        if(id==2){
            if(t<.64f){float k=Curve(t,.15f,.64f);return new Portrait("B02alt",k<.49f?4:10+k*2,688-153*k,349+4*k-11*Sin(k*PI),1.91f,true,-.09f+.22f*k);}
            if(t<.72f)return new Portrait("B02extra",6+Phase(t,.64f,.72f)*2,519,346,2.05f,true,-.07f);
            if(t<1.03f){float v=Phase(t,.72f,1.03f);return new Portrait("B02extra",9+2.99f*v,526-191*v,354+80*v-28*Sin(PI*v),2.23f,true,.16f);}
            if(u<-.21f)return new Portrait("B02extra",12,315,435,2.6f,true);
            if(u<.25f)return new Portrait("B02attack",0,340,435,2.76f,true);
            if(h0<-.31f)return new Portrait("B02attack",2+Curve(u,.23f,.52f)*2.9f,345+60*Curve(u,.25f,.51f),435,2.68f,true);
            if(h0<-.085f)return new Portrait("B02attack",4,424,435,2.8f,true);
            return new Portrait("B02attack",11+(Floor(1.88f*hold)),Lerp(426,415,j)-10*hold,432,1.984f+.34f*j+.03f*hold+.009f*bob,true,-.05f-.02f*hold);
        }
        if(id==3){
            if(t<.45f)return new Portrait("B03alt",11+Phase(t,.21f,.45f)*5.99f,380,345-26*Curve(t,.2f,.45f),2.1f,false);
            if(t<.66f)return new Portrait("B03alt",6+Phase(t,.45f,.66f)*4.9f,365-114*Curve(t,.45f,.66f),306-36*Curve(t,.45f,.66f),1.94f,false,-.08f);
            if(t<.79f)return new Portrait("B03attack",2+Curve(t,.66f,.79f)*3,238,258,2.06f,false);
            if(u<-.03f){float v=Phase(t,.79f,wink-.02f);return new Portrait("B03attack",9+5.9f*v,228+319*v,267+75*v*v,1.92f+.28f*v,false,.075f+.13f*v);}
            if(u<.34f){float r=Curve(u,-.03f,.34f);return new Portrait("B03hurt",4+3*r,553-83*r,372-56*Sin(PI*r),1.92f,false,-.34f*Sin(PI*r));}
            if(h0<-.19f)return new Portrait("B03extra",8+Curve(u,.36f,.64f),459-80*Curve(u,.34f,.70f),347-21*Sin(u*8),2.05f,false);
            if(h0<-.075f)return new Portrait("B03attack",6,391,312,2.09f,false);
            return new Portrait("B03attack",10+3.98f*hold,Lerp(390,476,j)+21*hold,389+19*j+8*hold+4*bob,2.02f+.33f*j+.055f*hold,false,.006f+.012f*hold);
        }
        if(id==4){
            if(t<.38f)return new Portrait("B04alt",3,480,435,2.1f,true);
            if(t<.57f)return new Portrait("B04attack",2+5*Curve(t,.38f,.57f),480,435,2.29f,true);
            if(t<.74f)return new Portrait("B04attack",8+Curve(t,.57f,.74f),479,431-118*Curve(t,.57f,.74f),1.94f,true);
            if(t<.97f){float v=Phase(t,.74f,.97f);return new Portrait("B04attack",10+4.99f*v,466,313+121*v*v,2.18f+.22f*v,true);}
            if(t<1.17f)return new Portrait("B04attack",15+2*Curve(t,.97f,1.17f),471,436,2.41f,true);
            if(u<.29f)return new Portrait("B04alt",t<1.29f?3:6+6.9f*Curve(u,-.1f,.29f),t<1.29f?473:414,435,2.12f,true);
            if(h0<-.31f)return new Portrait("B04alt",1,469,435,2.17f,true);
            if(h0<-.12f)return new Portrait("B04attack",2+5*Curve(h0,-.31f,-.12f),473,435,2.25f,true);
            if(h0<-.06f)return new Portrait("B04attack",8,486,404,2.04f,true);
            return new Portrait("B04attack",10+Min(4,Floor(hold*5)),Lerp(486,459,j)-12*hold,413+7*hold+2*bob,2.31f+.23f*j+.052f*hold,true,.048f);
        }
        if(t<.45f)return new Portrait("B05ufo",3,445,326,2.12f,true);
        if(t<.705f)return new Portrait("B05ufo",5+2.98f*Curve(t,.45f,.705f),439+237*Curve(t,.45f,.705f),320-17*Sin(6*t),1.92f,true);
        if(t<1.144f){float v=Phase(t,.705f,1.144f);return new Portrait("B05dive",7+4.96f*v,697-465*(1-Pow(1-v,3)),319+28*Sin(PI*v),2.07f,true,.055f+.09f*Sin(v*PI));}
        if(u<.21f)return new Portrait("B05ufo",13+2*Curve(u,-.35f,.21f),237+79*Curve(u,-.4f,.21f),317+9*Sin(t*8),2.36f,true);
        if(h0<-.18f)return new Portrait("B05ufo",3+Curve(u,.22f,.66f),318+144*Curve(u,.21f,.67f),334-38*Curve(u,.28f,.64f),2.12f,false);
        if(h0<-.067f)return new Portrait("B05ufo",5+1.94f*Curve(h0,-.18f,-.067f),464,331,2.04f,false);
        return new Portrait("B05ufo",9+Min(2,Floor(hold*3)),439+23*hold,437+4*bob,1.98f+.24f*j+.07f*hold,false,-.028f+.027f*hold);
    }
}
}
