using UnityEngine;
public static class XuEnemyArt {
 public static Sprite Get(string name)=>Resources.Load<Sprite>("XuEnemyArt/"+name);
 public static Sprite[] Frames(string prefix){var arr=new Sprite[5];for(int i=0;i<5;i++)arr[i]=Get(prefix+"0"+(i+1));return arr;}
}