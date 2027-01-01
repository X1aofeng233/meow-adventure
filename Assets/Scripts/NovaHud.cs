namespace Paws {
public sealed partial class Adventure {
    static readonly int[] sectorColors={0x56DBFF,0xFFBE50,0x55EBBE,0xCE9EFF};
    static readonly string[] sectorEnglish={"Diamond","Amber","Jade","Amethyst"};
    string Sector(int i)=>Tr(Battle.Sectors[i],sectorEnglish[i]);
}
}
