using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Valley
    {
        public enum Place { None, Village, Dungeon, Shrine, Dragon }
        public readonly struct Outpost
        {
            public readonly Place kind;
            public readonly int x,z,y,style;
            public Outpost(Place type,int x,int z,int y,int style)
            { kind=type; this.x=x; this.z=z; this.y=y; this.style=style; }
            public int Range(int a,int b) => Max(Abs(x-a),Abs(z-b));
        }

        // All details are functions of (seed, tile), never of arrival order or save time.
        float Continent(int x,int z) => N(x,z,.00061f,66)+.32f*N(x,z,.0018f,67)+.10f*N(x,z,.0071f,68);
        static int Beyond(int x,int z) =>
            Max(Max(OldMin-x,x-OldLimit+1),Max(OldMin-z,z-OldLimit+1));

        // Keep the old border, including the ground queried for nearby ruins, unchanged.
        float FrontierHeight(int x,int z,float h,ref Landscape form,ref Landscape water)
        {
            int edge=Beyond(x,z);
            if (edge<=40) return h;
            float plate=Continent(x,z);
            float ramp=Ease((edge-40)/224f);
            float deep=1-Ease((plate+.165f)/.14f);
            float ridge=1-Abs(N(x,z,.00147f,69))*7;
            float peaks=Ease((ridge-.16f)/.83f)*Ease((plate-.045f)/.13f);
            float seaBed=6+N(x,z,.019f,70)*6;
            float raised=h+peaks*(35+23*N(x,z,.016f,71))*Ease((h-18)/13);
            float level=Lerp(h,Lerp(raised,seaBed,deep),ramp);
            if (deep>.15f && level<Sea-1) water=Landscape.Sea;
            if (peaks>.4f && level>36) form=Landscape.Mountain;
            if (FindOutpost(x,z,54,out var site))
            {
                float blend=Ease((site.Range(x,z)-17)/37f);
                level=Lerp(site.y,level,blend);
                if (blend==0) form=Landscape.Plain;
            }
            return level;
        }

        // Rare glades of giant luminous caps and long conifer ridges.
        public bool MoonGrove(int x,int z) =>
            Beyond(x,z)>400 && N(x,z,.00116f,72)>.292f && Continent(x,z)>.01f;

        public bool FindOutpost(int x,int z,int range,out Outpost p)
        {
            p=default;
            // Each centre lies at least 144 cells from its tile edge. Local queries
            // up to 128 need no neighbouring tiles or persistent structure registry.
            int tx=x>>9,tz=z>>9;
            int cx=tx*512+144+Detail(tx,tz,62)%224;
            if (Abs(x-cx)>range) return false;
            int cz=tz*512+144+Detail(tx,tz,63)%224;
            if (Abs(z-cz)>range || Beyond(cx,cz)<125 || !Inside(cx,0,cz)) return false;
            if (Continent(cx,cz)<-.055f) return false;
            int seed=Detail(tx,tz,64);
            p=new Outpost((Place)(1+seed%4),cx,cz,25+Detail(tx,tz,65)%10,seed);
            return true;
        }

        // Only the most recently stamped maze is needed. Its layout is immutable.
        int lastMazeSeed;
        Labyrinth localMaze;
        void FrontierStamp(int x,int z,int floor,Block[] blocks,int start)
        {
            if (!FindOutpost(x,z,16,out var p)) return;
            int a=x-p.x,b=z-p.z,r=Max(Abs(a),Abs(b)),ground=start+floor;
            int variant=(p.style/4)%3;
            switch (p.kind)
            {
                case Place.Village:
                    if (r<=OldVillageRadius) StampTown(variant,a,b,blocks,ground,p.style%12);
                    if (a==0 && b==-6) blocks[ground+1]=Block.Chest;
                    break;
                case Place.Dungeon:
                    if (r>15) break;
                    if (localMaze==null || lastMazeSeed!=p.style)
                    { lastMazeSeed=p.style; localMaze=new Labyrinth(p.style); }
                    StampMaze(variant,a,b,blocks,ground,localMaze);
                    // The vault is reached through the 25 rooms. The original
                    // three quest seals and their state are exclusive to the valley.
                    if ((b==10 && Abs(a)<=1) || (a==10 && b==0))
                        for (int j=1;j<=3;j++) blocks[ground+j]=Block.Air;
                    break;
                case Place.Shrine:
                    if (r>9) break;
                    blocks[ground]=r%3==0?Block.Pavers:Block.Parquet;
                    if (r==8 && (Abs(a)==8 && b%4==0 || Abs(b)==8 && Abs(a)==4))
                    {
                        for (int j=1;j<=6;j++) blocks[ground+j]=j==6?Block.Lantern:j==4?Rune(variant):Block.Shale;
                    }
                    if (r<=3) blocks[ground+1]=r==3?Block.Moss:Block.Pavers;
                    if (r==0) blocks[ground+2]=Block.Chest;
                    if (Abs(a)==3 && Abs(b)==3)
                        for (int j=2;j<=8;j++) blocks[ground+j]=j==8?Block.Sunstone:Block.Sandstone;
                    if (r<=3) blocks[ground+9]=r==3?Block.Roof:Block.Frost;
                    break;
                case Place.Dragon:
                    if (r>12) break;
                    int d=a*a+b*b;
                    if (d<29) blocks[ground]=d<=10 ? Block.Parquet : Block.Cedar;
                    if (d>=18 && d<29 && !(b<0 && Abs(a)<2)) blocks[ground+1]=Block.Moss;
                    if (r==0) blocks[ground+1]=Block.Chest;
                    if (r==10 && Abs(a)==Abs(b))
                        for (int j=1;j<=10;j++) blocks[ground+j]=j==10?Block.Sunstone:j<5?Block.Shale:Block.Frost;
                    break;
            }
        }
    }
}
