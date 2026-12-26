#if PAWS_REPLAY
using System;
using System.IO;
using System.Text;
using UnityEngine;
namespace Paws {
public sealed partial class WorldView {
    internal void VerifyOutfits(string output) {
        var dir=Path.Combine(output,"Atlas");Directory.CreateDirectory(dir);
        int first=used,order=drawOrder;
        var original=g.r.set;
        var sets=g.r.set=new int[3];
        var cam=new GameObject("Verification camera").AddComponent<Camera>();
        cam.enabled=false;cam.orthographic=true;cam.orthographicSize=6;
        cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color32(34,42,56,255);
        cam.allowHDR=false;cam.allowMSAA=false;cam.cullingMask=1<<30;
        cam.transform.position=new Vector3(0,0,-10);
        var rt=RenderTexture.GetTemporary(1920,1200,24,RenderTextureFormat.ARGB32);
        var tex=new Texture2D(1920,1200,TextureFormat.RGB24,false);
        var old=RenderTexture.active;cam.targetTexture=rt;
        int clips=0,poses=0,full=0,mixes=0;
        var rows=new StringBuilder("clip,frame,suit,page,col,row\n");
        void Shot(int page){
            for(int n=first;n<used;n++)pool[n].gameObject.layer=30;
            cam.Render();RenderTexture.active=rt;tex.ReadPixels(new Rect(0,0,1920,1200),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(dir,"proof"+page+".png"),tex.EncodeToPNG());
            for(int n=first;n<used;n++){pool[n].gameObject.layer=0;pool[n].enabled=false;}
            used=first;drawOrder=order;
        }
        try {
            var index=Resources.Load<TextAsset>("Art/Wear/ActionIndex").text.Trim().Split('\n');
            int start=1+int.Parse(index[0]);
            for(int ln=start;ln<index.Length;ln++){
                var data=index[ln].Split('\t'); string key=data[0];
                int count=int.Parse(data[1]),ms=0;clips++;
                for(int n=0;n<count;n++){
                    int j=2+18*n,until=int.Parse(data[j]);
                    float t=(ms+until)*.0005f;
                    var art=Art.Get(key,t);
                    if(!art||!art.name.EndsWith("_"+n))throw new Exception("Hero time "+key+" "+n);
                    var reference=Art.Reference(art);
                    var saved=used;var z=drawOrder;
                    for(int h=0;h<=5;h++)for(int b=0;b<=5;b++)for(int l=0;l<=5;l++){
                        sets[0]=h;sets[1]=b;sets[2]=l;
                        var o=Wardrobe.Sample(g.r,key,t);
                        bool empty=h+b+l==0;
                        if(empty!=(o.frame==null)||!empty&&o.frame.until!=until)throw new Exception("Exposure "+key);
                        for(int face=-1;face<=1;face+=2){
                            used=saved;drawOrder=z;
                            DrawDressed(key,0,0,t,face,Color.white,false,reference.height);
                            var body=pool[saved];
                            if(body.sprite!=(o.frame?.body?.Image??art)||body.flipX!=(face<0))throw new Exception("Body "+key);
                            int layer=saved+1;
                            if(!empty)for(int slot=2;slot>=-1;slot--){
                                var cell=slot<0?o.frame.front:o.Part(slot);
                                if(slot>=0&&(cell!=null)!=(sets[slot]>0))throw new Exception("Slot "+key);
                                if(cell==null)continue;
                                var sr=pool[layer++];
                                var p=body.transform.position+new Vector3(cell.offset.x*face,cell.offset.y,0);
                                if(!sr.enabled||sr.sprite!=cell.Image||!sr.sprite||sr.flipX!=body.flipX||
                                    (p-sr.transform.position).sqrMagnitude>1e-8f||sr.sortingOrder!=body.sortingOrder+layer-saved-1)
                                    throw new Exception("Render mismatch "+key+" "+n+" "+slot);
                            }
                            if(layer!=used)throw new Exception("Layer count "+key);
                            mixes++;
                        }
                    }
                    for(int i=saved;i<Math.Min(saved+5,pool.Count);i++)pool[i].enabled=false;
                    used=saved;drawOrder=z;
                    for(int q=1;q<=5;q++){
                        sets[0]=sets[1]=sets[2]=q;
                        int col=full%12,row=(full/12)%10,page=full/120;
                        DrawDressed(key,(col-5.5f)*1.6f+reference.center.x,(4.5f-row)*1.2f+reference.yMin,
                                    t,1,Color.white,false,reference.height);
                        rows.AppendLine($"{key},{n},{q},{page},{col},{row}");
                        if(++full%120==0)Shot(page);
                    }
                    ms=until;poses++;
                }
                if(Mathf.Abs(Art.Duration(key)*1000-ms)>.1f)throw new Exception("Duration "+key);
            }
            if(full%120!=0)Shot(full/120);
            if(clips!=61||poses!=408||full!=2040||mixes!=176256)throw new Exception("Coverage "+clips+" "+poses+" "+full+" "+mixes);
            File.WriteAllText(Path.Combine(dir,"index.csv"),rows.ToString());
            Debug.Log($"WEAR MATRIX PASS clips={clips} poses={poses} full={full} combinationsWithFacing={mixes}");
        } finally {
            g.r.set=original;used=first;drawOrder=order;
            for(int n=first;n<pool.Count;n++){pool[n].enabled=false;pool[n].gameObject.layer=0;}
            cam.targetTexture=null;RenderTexture.active=old;RenderTexture.ReleaseTemporary(rt);Destroy(tex);Destroy(cam.gameObject);
        }
    }
}
}
#endif
