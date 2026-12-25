using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

namespace Meow05.EditorTools
{
    public static class BuildRoute
    {
        public const string PathName = "Assets/Scenes/Level05_Graybox.unity";
        const string Pix = "Assets/Meow05/Block.png";
        static Sprite pixel;
        static Transform group;
        static Route route;
        static List<Station> points;
        static List<CombatTestDummy> dummies;
        static readonly Color stone=C("526176"), trim=C("cedeeb"), mint=C("70e2b7"), hot=C("ff826e"), yellow=C("ffcd67");
        static Color C(string hex){ColorUtility.TryParseHtmlString("#"+hex,out var col);return col;}

        static void PrepareSprite()
        {
            if(!File.Exists(Pix)){
                var tex=new Texture2D(8,8,TextureFormat.RGBA32,false);
                for(int i=0;i<64;i++) tex.SetPixel(i%8,i/8,Color.white);
                tex.Apply(); File.WriteAllBytes(Pix,tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(Pix,ImportAssetOptions.ForceSynchronousImport);
                var imp=(TextureImporter)AssetImporter.GetAtPath(Pix);
                imp.textureType=TextureImporterType.Sprite;
                imp.spriteImportMode=SpriteImportMode.Single;imp.spritePixelsPerUnit=8;
                imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;imp.SaveAndReimport();
            }
            pixel=AssetDatabase.LoadAssetAtPath<Sprite>(Pix);
            if(!pixel)throw new Exception("Block sprite missing");
        }
        static GameObject Root(string n, Transform parent,float x,float y)
        {
            var go=new GameObject(n);go.transform.SetParent(parent,false);
            go.transform.position=new Vector3(x,y,0);return go;
        }
        static void Section(string n){group=Root(n,null,0,0).transform;}
        static SpriteRenderer Bar(Transform p,string n,float x,float y,float w,float h,Color c,int order=0)
        {
            var go=Root(n,p,x,y);go.transform.localScale=new Vector3(w,h,1);
            var sr=go.AddComponent<SpriteRenderer>();sr.sprite=pixel;sr.color=c;sr.sortingOrder=order;return sr;
        }
        static void Label(Transform p,string s,float x,float y,float size,Color col)
        {
            var go=Root(s,p,x,y);var tm=go.AddComponent<TextMesh>();
            tm.font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var mr=go.GetComponent<MeshRenderer>();mr.sharedMaterial=tm.font.material;mr.sortingOrder=6;
            tm.fontSize=64;tm.characterSize=size/5f;tm.anchor=TextAnchor.MiddleCenter;
            tm.alignment=TextAlignment.Center;tm.color=col;tm.text=s;
        }
        static GameObject Floor(string n,float l,float r,float top,bool step=false,float h=.48f)
        {
            var go=Root(n,group,(l+r)/2,top);go.layer=6;
            var col=go.AddComponent<BoxCollider2D>();col.size=new Vector2(r-l,h);col.offset=new Vector2(0,-h/2);
            Bar(go.transform,"Block",(r+l)/2,top-h/2,r-l,h,h>1?C("364559"):stone);
            Bar(go.transform,"Top",(r+l)/2,top-.05f,r-l,.1f,step?mint:trim,1);
            for(float x=l+.25f;x<r;x+=1)Bar(go.transform,"Tick",x,top-.19f,.035f,.12f,trim,1);
            if(h>1)for(float y=top-.6f;y>top-h+.3f;y-=.7f)
                Bar(go.transform,"Stripe",(l+r)/2,y,.50f,.09f,C("677990"),1).transform.rotation=Quaternion.Euler(0,0,35);
            return go;
        }
        static void TP(int id,float x,float y,bool exit=false)
        {
            string[] colors={"","4addff","b39aff","ffc564","65e3cb","ff96c2","a3e270","63b0ff"};
            var c=C(colors[id]);var go=Root("TP"+id+(exit?" B":" A"),group,x,y);
            for(int i=0;i<24;i++){
                float a=i*Mathf.PI/12;
                Bar(go.transform,"Ring",x+.64f*Mathf.Cos(a),y+.78f+.64f*Mathf.Sin(a),.18f,.065f,c,4).transform.rotation=Quaternion.Euler(0,0,15*i+90);
            }
            Bar(go.transform,"Pad",x,y+.04f,1.5f,.08f,c,4);
            Label(go.transform,"TP"+id,x,y+1.84f,.33f,c);
            points.Add(new Station{node=go.transform,kind=Kind.Portal,number=id,exit=exit});
        }
        static void Point(Kind type,string label,float x,float y,int i=0,bool exit=false)
        {
            var go=Root(label,group,x,y);
            Color col=type==Kind.Pipe?mint:yellow;
            Bar(go.transform,"Post",x,y+.43f,.64f,.86f,C("374453"),2);
            Bar(go.transform,"Cap",x,y+.87f,.82f,.14f,col,3);
            Label(go.transform,label,x,y+1.34f,.28f,col);
            points.Add(new Station{node=go.transform,kind=type,number=i,exit=exit});
        }
        static void Target(float x,float y,string role="近战",int hp=3)
        {
            var go=Root(role+" • "+(dummies.Count+1),group,x,y+.42f);go.layer=7;
            var body=go.AddComponent<Rigidbody2D>();body.gravityScale=3;body.freezeRotation=true;
            var box=go.AddComponent<BoxCollider2D>();box.size=new Vector2(.66f,.8f);
            var dummy=go.AddComponent<CombatTestDummy>();dummy.hitsToDefeat=hp;
            dummy.visual=Bar(go.transform,"Target",x,y+.42f,.66f,.8f,role=="精英"?C("db93ff"):hot,3);
            dummy.fallBelowY=-5;dummies.Add(dummy);
        }
        static Transform Bucket(int i,float x,float y)
        {
            var go=Root("吊桶 "+(i+1),group,x,y+3.6f);
            Bar(go.transform,"Bucket",x,y+3.6f,1.35f,.72f,yellow,3);
            Bar(go.transform,"Lip",x,y+3.93f,1.6f,.15f,hot,4);
            Bar(group,"落点",x,y+.025f,2.5f,.05f,hot,2);
            return go.transform;
        }
        // Keep the source objects and their scene references when applying the wider layout.
        static void Hazard(CycleTrap.Mode mode,float x,float y,float clearance=0)
        {
            var host=Root(mode.ToString(),group,x,y);var h=host.AddComponent<CycleTrap>();
            h.route=route;h.mode=mode;h.clearance=clearance;float w=h.Width;
            h.signal=Bar(host.transform,"Phase",x,y+.035f,w,.07f,mint,4);
            h.preview=Root("Warning",host.transform,x,y).transform.gameObject;
            h.moving=Root("Active",host.transform,x,y).transform;
            var danger=C("ff4d5b");
            for(float dx=-w/2+.12f;dx<w/2;dx+=.35f){
                Bar(h.preview.transform,"Dash",x+dx,y+(mode==CycleTrap.Mode.Laser?1.1f:.82f),.21f,.055f,yellow,6);
                if(mode==CycleTrap.Mode.Laser)Bar(h.preview.transform,"Dash",x+dx,y+.1f,.21f,.055f,yellow,6);
            }
            if(mode==CycleTrap.Mode.Laser){
                foreach(int sign in new[]{-1,1}){
                    Bar(host.transform,"Emitter",x+sign*3.12f,y+.6f,.24f,1.2f,stone,3);
                    Bar(host.transform,"Lamp",x+sign*3.02f,y+.6f,.05f,1,danger,4);
                }
                Bar(h.moving,"Light",x,y+.6f,6,1,new Color(1,.11f,.18f,.76f),4);
                Bar(h.moving,"Core",x,y+.6f,6,.065f,Color.white,5);
                Label(host.transform,"LASER",x,y+1.65f,.25f,hot);
            }else if(mode==CycleTrap.Mode.Press){
                Bar(h.moving,"Plate",x,y,2.5f,.3f,C("a43d56"),4);
                for(int i=-3;i<=3;i++)Bar(h.moving,"Stripe",x+i*.34f,y,.12f,.28f,yellow,5).transform.rotation=Quaternion.Euler(0,0,-30);
                foreach(int sign in new[]{-1,1})Bar(host.transform,"Guide",x+sign*1.2f,y+clearance*.5f,.035f,clearance,stone,-1);
                h.moving.localPosition=Vector3.up*clearance;
            }else{
                for(int i=0;i<5;i++){
                    for(int j=0;j<8;j++)Bar(h.moving,"Spike",x-.8f+i*.4f,y+.05f+j*.1f,.39f-j*.048f,.104f,j>5?Color.white:danger,4);
                }
            }
            h.preview.SetActive(false);
        }
        // Upgrade the existing platforms without changing the scene GUID or replacing its player.
        static void Revision2(Scene scene){
            var f=new Dictionary<string,BoxCollider2D>();
            foreach(var root in scene.GetRootGameObjects())
                foreach(var b in root.GetComponentsInChildren<BoxCollider2D>(true))
                    if(b.gameObject.layer==6)f.Add(b.name,b);
            void Slab(string key,float left,float right,float y){
                var b=f[key];b.transform.position=new Vector3((left+right)/2,y,0);
                float w=right-left;b.size=new Vector2(w,b.size.y);
                int tick=0;
                foreach(Transform t in b.transform){
                    if(t.name=="Block"||t.name=="Top"){
                        t.localPosition=Vector3.down*(t.name=="Block"?.24f:.05f);
                        t.localScale=new Vector3(w,t.localScale.y,1);
                    }else if(t.name=="Tick"){
                        float dx=tick+++.25f;t.gameObject.SetActive(dx<w);t.localPosition=new Vector3(dx-w/2,-.19f,0);
                    }
                }
            }
            void Step(string name,float l,float r,float y){
                var step=Floor(name,l,r,y,true);
                var e=step.AddComponent<PlatformEffector2D>();e.useOneWay=true;e.useColliderMask=false;e.surfaceArc=175;
                step.GetComponent<BoxCollider2D>().usedByEffector=true;
            }
            void TargetAt(int i,float x,float y){route.targets[i].transform.position=new Vector3(x,y+.42f,0);}
            void Shift(Kind k,int number,bool exit,float x,float y){
                Array.Find(route.stations,a=>a.kind==k&&a.number==number&&a.exit==exit).node.position=new Vector3(x,y,0);
            }
            group=f["A0"].transform.parent;
            Slab("A1",23.4f,26.7f,2.2f);Slab("A2",29.3f,32.5f,4.3f);
            Slab("A3",18,23.1f,7.95f);Slab("A4",25.7f,28.5f,10.05f);
            Slab("A5",31.1f,33.8f,8.25f);Slab("A6",36.4f,39,10.35f);
            Shift(Kind.Portal,2,true,19.4f,7.95f);Shift(Kind.Release,0,false,21.8f,7.95f);
            TargetAt(3,27.4f,10.05f);TargetAt(4,37.8f,10.35f);
            Hazard(CycleTrap.Mode.Spikes,30.55f,0);
            group=f["B0"].transform.parent;
            Step("B8",52.4f,55.9f,12.6f);Floor("B9",58.2f,68.2f,11.45f);Step("B10",70.4f,73.6f,9.4f);
            TargetAt(5,72.5f,9.4f);
            Hazard(CycleTrap.Mode.Laser,63.2f,11.45f);
            Hazard(CycleTrap.Mode.Press,66.1f,-.9f,2.45f);
            group=f["C2"].transform.parent;
            if(route.press)route.press.gameObject.SetActive(false);
            if(group.Find("压板落点"))group.Find("压板落点").gameObject.SetActive(false);
            Slab("C2",105,124,-.9f);Slab("C3",110,114.4f,1.35f);Step("C8",116.6f,120.4f,3.35f);
            TargetAt(10,109,-.9f);Shift(Kind.Portal,5,false,122.45f,-.9f);
            Hazard(CycleTrap.Mode.Press,112.95f,-.9f,1.58f);Hazard(CycleTrap.Mode.Spikes,118.4f,-.9f);
            group=f["D0"].transform.parent;
            Slab("D0",105,109.5f,7);Floor("D6",111.9f,117.4f,9.2f);Floor("D7",119.8f,124.1f,7);
            group.Find("落点").position=new Vector3(114.65f,9.225f,0);
            route.buckets[2].position=new Vector3(114.65f,12.8f,0);TargetAt(13,114.65f,9.2f);
            Shift(Kind.Portal,7,false,122.45f,7);
            var tp=Array.Find(route.stations,t=>t.number==7&&t.exit).node;
            var delta=new Vector3(0,.04f,0)-tp.Find("Pad").localPosition;
            foreach(Transform piece in tp)piece.localPosition+=delta;
            Slab("D1",138,143,6);Slab("D2",145.1f,152,8.15f);
            Slab("D3",143.6f,147,3.6f);Slab("D4",149.1f,152.5f,3.45f);
            Step("D8",139.3f,142.9f,10.3f);Step("D9",154.2f,157.8f,10.3f);
            var lock3=route.locks[2].transform;
            lock3.Find("Block").localPosition=new Vector3(0,-3.3f,0);
            lock3.position=new Vector3(160.7f,15,0);
            lock3.localScale=new Vector3(1,8.6f/6.6f,1);
            dummies=new List<CombatTestDummy>(route.targets);Target(140.9f,10.3f,"远程",4);Target(156,10.3f,"远程",4);
            route.targets=dummies.ToArray();
            var guns=route.gameObject.AddComponent<TwinGunners>();guns.route=route;
            guns.pair=new[]{route.targets[16],route.targets[17]};
            foreach(var shooter in guns.pair)shooter.visual.color=C("ff8ab2");
            guns.sight=Bar(group,"Aim",0,0,1,.04f,yellow,6);guns.sight.enabled=false;
            guns.bolt=Bar(group,"Bolt",0,0,.25f,.25f,hot,7);guns.bolt.enabled=false;
            var all=new List<CycleTrap>();foreach(var obj in scene.GetRootGameObjects())all.AddRange(obj.GetComponentsInChildren<CycleTrap>());route.traps=all.ToArray();
            route.guns=guns;
            EditorUtility.SetDirty(route);
        }
        static void Layout(Scene scene)
        {
            var f = new Dictionary<string,BoxCollider2D>();
            foreach(var root in scene.GetRootGameObjects())
                foreach(var b in root.GetComponentsInChildren<BoxCollider2D>(true))
                    if(b.gameObject.layer==6)f.Add(b.name,b);
            void Move(string key,float left,float right,float y,bool through=false){
                var floor=f[key];
                float w=right-left;
                floor.transform.position=new Vector3((left+right)*.5f,y,0);
                floor.size=new Vector2(w,floor.size.y);
                int tick=0;
                foreach(Transform child in floor.transform){
                    if(child.name=="Block"||child.name=="Top"){
                        var scale=child.localScale;scale.x=w;child.localScale=scale;
                    }
                    if(child.name=="Tick"){
                        float dx=tick+++.25f;
                        child.gameObject.SetActive(dx<w);
                        child.localPosition=new Vector3(dx-w/2,-.19f,0);
                    }
                }
                if(through){
                    var eff=floor.GetComponent<PlatformEffector2D>();
                    if(!eff)eff=floor.gameObject.AddComponent<PlatformEffector2D>();
                    eff.useOneWay=true;eff.surfaceArc=175;eff.useColliderMask=false;
                    floor.usedByEffector=true;
                }
            }
            void Mob(int index,float x,float y){route.targets[index].transform.position=new Vector3(x,y+.42f,0);}
            void StationAt(Kind k,int i,bool exit,float x,float y){
                Array.Find(route.stations,s=>s.kind==k&&s.exit==exit&&s.number==i).node.position=new Vector3(x,y,0);
            }
            Move("A1",23.5f,26.9f,2.2f,true);Mob(2,25,2.2f);
            Move("A2",29.1f,32.4f,4.05f,true);
            Move("A4",26,29.2f,9.45f,true);Mob(3,27.5f,9.45f);
            Move("A5",31.2f,34.4f,8.65f,true);
            Move("B1",41,61.4f,-.9f);
            Move("B2",52.9f,56,3.5f);Mob(8,53.45f,3.5f);
            StationAt(Kind.Pipe,0,true,55.1f,3.5f);
            Move("B3",58.3f,61.6f,1.35f,true);
            Move("B4",63.7f,67,3.2f,true);
            Move("B5",69,73,4.65f);
            StationAt(Kind.Bell,0,false,69.9f,4.65f);
            StationAt(Kind.Portal,3,false,72,4.65f);
            Move("B7",63.6f,78,-.9f);
            Move("C1",87,90,1.15f,true);
            Move("C3",113,117,1.35f,true);
            Move("C5",87.1f,90.5f,8.2f,true);Mob(12,89,8.2f);
            Move("C6",81.8f,85,10.4f,true);
            Move("C7",76.25f,79.8f,12.4f);
            StationAt(Kind.Portal,6,false,78.9f,12.4f);
            StationAt(Kind.Release,2,false,77.05f,12.4f);
            Move("D1",138,143,6,true);
            f["D1"].transform.Find("Top").GetComponent<SpriteRenderer>().color=mint;
            Move("D2",145.1f,152,8.15f);Mob(14,148.8f,8.15f);Mob(15,150,8.15f);
            Move("D3",143.6f,147,3.6f,true);
            Move("D4",149.1f,152.5f,3.45f,true);
            Move("D5",154.4f,158,5.55f);

            group=f["Wall1"].transform.parent;
            var first=Floor("Lock 01",39,41,15.5f,false,6.2f);
            group=f["Wall3"].transform.parent;
            var last=Floor("Lock 03",159.6f,161.8f,13,false,6.6f);
            route.locks=new[]{first,f["Gate"].gameObject,last};
            for(int i=0;i<3;i++){
                Transform gate=route.locks[i].transform;
                gate.Find("Block").GetComponent<SpriteRenderer>().color=C("873c49");
                gate.Find("Top").GetComponent<SpriteRenderer>().color=hot;
                foreach(Transform t in gate)if(t.name=="Stripe")t.GetComponent<SpriteRenderer>().color=hot;
            }
            route.actor.groundLayer=1<<6;route.actor.enemyLayer=1<<7;
            PrefabUtility.RecordPrefabInstancePropertyModifications(route.actor);
        }
        [MenuItem("Meow05/Create new graybox scene")]
        static void Build()
        {
            if(EditorApplication.isPlayingOrWillChangePlaymode)return;
            PrepareSprite();
            var current=SceneManager.GetActiveScene();
            bool replace=current.path=="Assets/Scenes/SampleScene.unity"&&!current.isDirty&&SceneManager.sceneCount==1;
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            SceneManager.SetActiveScene(scene);
            points=new List<Station>();dummies=new List<CombatTestDummy>();
            Section("00   第五关  /  灰模测试");
            route=group.gameObject.AddComponent<Route>();
            var cam=Root("Main Camera",group,3,2);cam.tag="MainCamera";route.cam=cam.AddComponent<Camera>();
            cam.transform.position=new Vector3(3,2,-10);route.cam.orthographic=true;route.cam.orthographicSize=5.7f;
            route.cam.clearFlags=CameraClearFlags.SolidColor;route.cam.backgroundColor=C("151e2d");cam.AddComponent<AudioListener>();
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/HajimiV11/Prefabs/HajimiPlayer.prefab");
            var player=(GameObject)PrefabUtility.InstantiatePrefab(prefab,scene);
            player.transform.position=new Vector3(0,.56f,0);
            route.actor=player.GetComponent<HajimiPlayerController>();
            var extra=player.GetComponent<PlayerExtraActions>();extra.spawnPoint=Root("安全回位点",group,0,.56f).transform;
            extra.fallBelowY=-4;var hp=player.GetComponent<PlayerTestHealth>();hp.showTestHud=false;hp.enableTestResetKey=false;
            foreach(var component in new Component[]{extra,hp,player.transform})
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            route.buckets=new Transform[3];
            Section("01   入口与回传  /  TP1 - TP2");
            Floor("Start",-2,4,0);TP(1,2.6f,0);
            Floor("A0",18,39,0);TP(1,19.4f,0,true);TP(2,37.6f,0);
            Target(22,0);Target(34.4f,0);Floor("A1",24,27,1.2f,true);Target(25,1.2f);
            Floor("A2",28.6f,31.5f,2.4f,true);route.buckets[0]=Bucket(0,34.4f,0);
            Floor("A3",18,24,7.6f);TP(2,19.4f,7.6f,true);Point(Kind.Release,"DROP 1",22,7.6f,0);
            Floor("A4",25.8f,29,8.7f,true);Target(27,8.7f);
            Floor("A5",31,34.2f,8.1f,true);Floor("A6",36.2f,39,8.9f);Target(37.7f,8.9f);
            Floor("Wall1",39,41,9.3f,false,16);
            Section("02   货舱与回路  /  TP3");
            Floor("B0",42.6f,47.5f,4.3f);Point(Kind.Pipe,"PIPE",45,4.3f);Target(46.7f,4.3f);
            Floor("B1",47,60,-.9f);Target(55,-.9f);Target(56.5f,-.9f);
            route.buckets[1]=Bucket(1,52,-.9f);
            Floor("B2",53.25f,56.25f,2.7f);Target(53.85f,2.7f,"远程");Point(Kind.Pipe,"PIPE",55.25f,2.7f,0,true);
            Floor("B3",58,61,.3f,true);Floor("B4",62.7f,65.7f,1.5f,true);
            Floor("B5",67.4f,73,2.7f);TP(3,71.5f,2.7f);Point(Kind.Bell,"BELL",68.5f,2.7f);
            Floor("B6",43,50,14.6f);TP(3,44.5f,14.6f,true);Point(Kind.Release,"DROP 2",48,14.6f,1);
            Floor("B7",64,78,-.9f);
            Floor("Wall2",74,76,17,false,15.2f);
            Floor("Gate",74,76,1.8f,false,2.7f);
            Label(group,"02",75,2.6f,.4f,trim);
            Section("03   下探与折返  /  TP4 - TP5");
            Floor("C0",78,85,-.9f);TP(4,80,-.9f);Target(83,-.9f);Floor("C1",86.7f,89.6f,.35f,true);
            Floor("C2",105,123,-.9f);TP(4,106.5f,-.9f,true);TP(5,121.5f,-.9f);
            Target(110,-.9f,"盾兵",5);
            Floor("C3",113,117,.5f,true);
            route.press=Bar(group,"下压板",115,.02f,2.5f,.2f,hot,3).transform;
            Bar(group,"压板落点",115,-.86f,2.5f,.06f,hot,1);
            Floor("C4",78,85,6);TP(5,83.5f,6,true);Target(80,6);
            Floor("C5",86.7f,90,7.15f,true);Target(89,7.15f,"远程");
            Floor("C6",81.5f,85,8.4f,true);
            Floor("C7",76.4f,79.8f,9.55f);TP(6,78.8f,9.55f);Point(Kind.Release,"DROP 3",77,9.55f,2);
            Section("04   精英与断边  /  TP6 - TP7");
            Floor("D0",105,118,7);TP(6,106.5f,7,true);TP(7,116.5f,7);
            route.buckets[2]=Bucket(2,111.5f,7);Target(111.5f,7,"精英",10);
            Floor("D1",138,143,6);TP(7,139.3f,6,true);
            Floor("D2",145,151,7.2f);Target(148.8f,7.2f);Target(150,7.2f);
            Floor("D3",143.6f,146.9f,4.3f,true);Floor("D4",148.5f,152,4,true);
            Floor("D5",153.8f,158,5.2f);Floor("Wall3",159.6f,161.8f,6.4f,false,13);
            Section("05   补给与终点");
            Floor("End",163.4f,177,4);Point(Kind.Shop,"SHOP",166,4);Point(Kind.End,"BOSS",175,4);
            route.stations=points.ToArray();route.targets=dummies.ToArray();
            Layout(scene);Revision2(scene);
            string path=AssetDatabase.GenerateUniqueAssetPath(PathName);
            if(!EditorSceneManager.SaveScene(scene,path))throw new IOException("Unable to save "+path);
            if(replace)EditorSceneManager.CloseScene(current,true);
            else EditorSceneManager.CloseScene(scene,true);
            if(replace && SceneView.lastActiveSceneView!=null){
                var view=SceneView.lastActiveSceneView;view.in2DMode=true;
                view.orthographic=true; view.LookAtDirect(new Vector3(25,5,0),Quaternion.identity,18);
            }
            Debug.Log("[Meow05] Saved "+path+" / "+points.Count+" stations / "+dummies.Count+" targets");
        }
    }
}



