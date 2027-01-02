namespace Paws {
public sealed partial class Adventure {
    static readonly string[] sectorEnglish={"Diamond","Amber","Jade","Amethyst"};
    string Sector(int i)=>Tr(Battle.Sectors[i],sectorEnglish[i]);
    string CrystalTitle(int i)=>!english&&i==3?"紫水晶":Sector(i)+Tr("水晶"," crystal");
}
}
