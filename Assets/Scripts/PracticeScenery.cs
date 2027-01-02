using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Paws {
public sealed partial class WorldView {
    // Cache the lesson cutouts without changing the original A-room sprites.
    readonly Dictionary<string,Sprite>[] courseArt=new Dictionary<string,Sprite>[6];
    readonly Dictionary<(Sprite,int,int,int,int),Sprite> courseCuts=new Dictionary<(Sprite,int,int,int,int),Sprite>();
    StageLayout courseRoom;
    SpriteRenderer firstPier;
    int pierOrder;

    void ReleaseCourseRoom(){
        if(firstPier)firstPier.sortingOrder=pierOrder;
        firstPier=null;
        courseRoom=null;
    }
    void DisposePracticeScenery(){
        ReleaseCourseRoom();
        foreach(var s in courseCuts.Values)if(s)Destroy(s);
        courseCuts.Clear();
    }
    void ConnectCourseRoom(){
        if(courseRoom==stage)return;
        ReleaseCourseRoom();
        courseRoom=stage;
        if(!stage)return;
        foreach(var r in stage.GetComponentsInChildren<SpriteRenderer>(true)){
            if(!r.sprite)continue;
            string key=r.sprite.name;
            // The right elbow now passes through the first mill support.
            // Keep that post behind the pipe without changing the floor.
            if(g.L==3&&key=="D00_Pier"&&Abs(r.transform.position.x-4.26f)<.12f){
                firstPier=r;pierOrder=r.sortingOrder;
                r.sortingOrder=PipeBaseOrder-1;
            }
        }
    }
    void PracticeScenery(){
        int level=g.L;
        if(level==1||g.b!=null||g.LessonTiles==null||g.LessonTiles.Count==0){
            if(courseRoom)ReleaseCourseRoom();
            return;
        }
        if(courseArt[level]==null){
            var art=courseArt[level]=new Dictionary<string,Sprite>();
            var room=StageLayout.Template((level-1)*2);
            foreach(var r in room.GetComponentsInChildren<SpriteRenderer>(true))
                if(r.sprite)art[r.sprite.name]=r.sprite;
        }
        ConnectCourseRoom();
        // The decoration plan stays in local U. Only drawing and culling
        // cross the seam into the stage's world coordinates.
        foreach(var tile in g.LessonTiles){
            if(tile.x2<cx-hw-3||tile.x>cx+hw+3)continue;
            float a=tile.x-g.LessonDX,b=tile.x2-g.LessonDX,y=tile.y-g.LessonDY;
            switch(level){
                case 2:CourseGrove(a,b,y,tile.label);break;
                case 3:CourseWorks(a,b,y);break;
                case 4:CourseNeon(a,b,y);break;
                case 5:CourseOrbit(a,b,y);break;
            }
        }
    }
    // Source coordinates use the top left of the original pixel artwork.
    Sprite CourseCrop(Sprite source,int u,int v,int width,int height){
        var key=(source,u,v,width,height);
        if(courseCuts.TryGetValue(key,out var s))return s;
        var r=source.rect;
        var region=new Rect(r.x+u,r.yMax-v-height,width,height);
        s=Sprite.Create(source.texture,region,new Vector2(.5f,.5f),source.pixelsPerUnit,0,SpriteMeshType.FullRect);
        s.name=source.name+" practice";
        courseCuts.Add(key,s);
        return s;
    }
    void CourseImage(Sprite s,float x,float top,float opacity=1,float scale=1){
        float k=scale/s.pixelsPerUnit;
        Paint(s,x+g.LessonDX+(s.pivot.x-s.rect.width/2)*k,top+g.LessonDY-(s.rect.height-s.pivot.y)*k,scale,scale,new Color(1,1,1,opacity));
    }
    void CourseTop(string key,float x,float top,float opacity=1)=>CourseImage(courseArt[g.L][key],x,top,opacity);
    void CourseBase(string key,float x,float bottom,float opacity=1){
        var s=courseArt[g.L][key];
        CourseImage(s,x,bottom+s.rect.height/s.pixelsPerUnit,opacity);
    }
    // Repeat only the interior of each deck so the end caps remain intact.
    void CourseDeck(string key,float a,float b,float top,float height=0){
        var s=courseArt[g.L][key];
        a+=g.LessonDX;b+=g.LessonDX;top+=g.LessonDY;
        float ppu=s.pixelsPerUnit,w=b-a;
        if(w<=.001f)return;
        int iw=RoundToInt(s.rect.width),ih=RoundToInt(s.rect.height);
        float sy=height>0?height*ppu/ih:1,y=top-sy*ih/(2*ppu);
        if(w<1){
            // A short continuation of the official deck, never a second building.
            int pixels=Clamp(RoundToInt(w*ppu),1,iw);
            Paint(CourseCrop(s,0,0,pixels,ih),(a+b)/2,y,w*ppu/pixels,sy,Color.white);
            return;
        }
        if(Abs(w-iw/ppu)<=Max(.015f,w*.012f)){
            Paint(s,a+s.pivot.x*w/iw,top-(ih-s.pivot.y)*sy/ppu,w*ppu/iw,sy,Color.white);
            return;
        }
        int cap=Max(1,Min(RoundToInt(.16f*iw),FloorToInt(w*ppu/3)));
        float end=cap/ppu;
        Paint(CourseCrop(s,0,0,cap,ih),a+end/2,y,1,sy,Color.white);
        Paint(CourseCrop(s,iw-cap,0,cap,ih),b-end/2,y,1,sy,Color.white);
        int span=iw-2*cap;
        for(float left=a+end;left<b-end-.001f;left+=span/ppu){
            float width=Min(span/ppu,b-end-left);
            int n=Clamp(RoundToInt(width*ppu),1,span);
            int start=key=="N32_drop"&&n<iw/3?iw/4-n/2:cap;
            Paint(CourseCrop(s,start,0,n,ih),left+width/2,y,width*ppu/n,sy,Color.white);
        }
    }
    // Top-aligned strips follow the arch pixel by pixel, without the bench
    // or the floor below it. The scene camera and the player use these same cuts.
    static readonly int[] ArchEdges={0,169,180,193,213,230,250,265,284,302,320,341,360,380,392,402,553};
    static readonly int[] ArchHeights={358,267,257,249,243,239,235,233,232,232,234,237,241,249,260,358};
    void CourseArch(float c){
        var art=courseArt[2];
        var house=art["F03_Crown"];
        float unit=1/house.pixelsPerUnit;
        Halo(g.LessonDX+c-89*unit,g.LessonDY+87*unit,1.5f,C(0xFFB034,.39f));
        Halo(g.LessonDX+c+85*unit,g.LessonDY+87*unit,1.5f,C(0xFFB034,.39f));
        CourseImage(CourseCrop(art["F25_Branch"],99,49,266,89),c+unit,131*unit);
        float left=c-286*unit;
        for(int i=0;i<ArchHeights.Length;i++){
            int a=ArchEdges[i],b=ArchEdges[i+1];
            CourseImage(CourseCrop(house,a,0,b-a,ArchHeights[i]),left+(a+b)*.5f*unit,358*unit);
        }
    }
    // At deck height, trim the edge of the bole where it would fill the gap.
    // Let the roots spread naturally below the walkable lip.
    void CourseTree(Sprite s,float x,float top,float a,float b,float lip,float opacity=1){
        float ppu=s.pixelsPerUnit;
        int w=RoundToInt(s.rect.width),h=RoundToInt(s.rect.height);
        int left=Clamp(RoundToInt((a-x)*ppu+w*.5f),0,w);
        int right=Clamp(RoundToInt((b-x)*ppu+w*.5f),0,w);
        int cut=Clamp(RoundToInt((top-lip)*ppu),0,h);
        if(cut==0||left==0&&right==w){CourseImage(s,x,top,opacity);return;}
        if(right>left)CourseImage(CourseCrop(s,left,0,right-left,cut),x+(left+right-w)*.5f/ppu,top,opacity);
        if(cut<h)CourseImage(CourseCrop(s,0,cut,w,h-cut),x,top-cut/ppu,opacity);
    }
    void CourseGrove(float a,float b,float y,string label){
        float c=(a+b)/2;
        var art=courseArt[2];
        if(label=="roof"){CourseArch(c);return;}
        if(a>=22.89f){CourseDeck("G03_deck",a,b,y);return;}
        if(y<-.1f){
            CourseImage(CourseCrop(art["F27_Branch"],0,31,176,100),c,y-.13f);
            CourseDeck("G03_deck",a,b,y);
            return;
        }
        float lip=y-.83f;
        if(a<0){
            CourseTree(CourseCrop(art["F29_Branch"],124,0,197,188),a+1.46f,y+186f/68,a,b,lip,.93f);
            var flowers=art["F08_Meadow"];
            CourseTree(flowers,a+2.72f,y-.04f+flowers.rect.height/flowers.pixelsPerUnit,a,b,lip,.95f);
            CourseTree(CourseCrop(art["F04_Meadow"],44,0,388,36),a+7.82f,y+.5f,a,b,lip,.96f);
            CourseTree(art["F00_Bole"],a+2.68f,y-.13f,a,b,lip);
            CourseTree(art["F00_Bole"],b-2.32f,y-.13f,a,b,lip);
        }else{
            var canopy=art["F02_Crown"];
            CourseTree(canopy,b-3.75f,y-.05f+canopy.rect.height/canopy.pixelsPerUnit,a,b,lip,.92f);
            CourseTree(art["F00_Bole"],a+2.32f,y-.13f,a,b,lip);
            CourseTree(art["F08_Bole"],b-2.79f,y-.13f,a,b,lip);
            CourseTop("F03_Meadow",b-3.48f,y+.456f);
        }
        CourseDeck("G03_deck",a,b,y);
    }
    void CourseWorks(float a,float b,float y){
        if(a<0){
            CourseTop("D00_Pier",b-4.24f,y-.235f);
            CourseTop("D00_Frame",b-4.287f,y+6.456f);
            CourseTop("D00_Machinery",b-4.79f,y+1.912f);
        }else if(a<23){
            CourseTop("D00_Pier",a+4.26f,y-.235f);
            CourseTop("D01_Frame",a+3.15f,y+6.25f);
            CourseTop("D01_Tools",a+3.18f,y+1.40f);
            CourseTop("D00_Frame",16.1f,y+6.456f);
            CourseTop("D00_Pier",16.1f,y-.235f);
            // Hang the lanterns below the new headers, clear of the pipe and brace.
            CourseImage(CourseCrop(courseArt[3]["D02_Bridge"],0,42,118,88),20.38f,y-.73f);
        }else{
            CourseImage(CourseCrop(courseArt[3]["D02_Bridge"],350,42,118,88),27.76f,y-.73f);
        }
        CourseDeck("W00_deck",a,b,y);
    }
    void CourseNeon(float a,float b,float y){
        if(a>0){
            CourseDeck("D32_Trim",a+.08f,b-.08f,y-.25f);
            CourseDeck("N32_drop",a,b,y);
        }else{
            CourseTop("D00_Piers",a+2.5f,y-.28f);
            CourseTop("D00_Piers",b-2.5f,y-.28f);
            CourseBase("D00_Facade",a+2.28f,y-.09f);
            CourseBase("D00_Sign",a+3.765f,y+2.176f);
            CourseDeck("N00_deck",a,b,y);
        }
    }
    void CourseOrbit(float a,float b,float y){
        if(y>.1f)CourseTop("D03_Base",(a+b)/2,y-.118f);
        else if(a<0)CourseTop("D00_Base",(a+b)/2,y+.044f);
        else{
            // The second crystal island is already supplied by the main room.
            var crystal=CourseCrop(courseArt[5]["D01_Base"],0,0,293,153);
            CourseImage(crystal,(a+b)/2,y+.07f,1,(b-a)*crystal.pixelsPerUnit/crystal.rect.width);
        }
        CourseDeck(y>.1f?"Hull03":a<0?"Hull00":"Hull01",a,b,y,.4f);
    }
}
}
