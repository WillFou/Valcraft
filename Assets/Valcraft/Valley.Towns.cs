using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Geometry belongs to the terrain. No thousands of GameObjects, and no generated blocks in the save.
    public sealed partial class Valley
    {
        public const int TownCount=15, CapitalGap=6000, TownGap=1900, FrontierGap=1000;
        const int OldVillageRadius=13;
        readonly bool settlementsEnabled;
        public static readonly string[] TownNames={
            "Valéria","Hauteroche","Port-Azur",
            "Prés-d’Or","Sabledoux","Forgecendre","Blanchecombe","Clairfeuille","Anse-Corail",
            "Le Vieux Moulin","La Source perdue","Les Trois Fours","Le Col du loup","La Luciole","Les Deux Voiles"
        };
        public readonly struct Town
        {
            public readonly int id,x,z,floor;
            public bool Capital=>id<3;
            public bool Hamlet=>id>=9;
            public int RegionId=>id<3?-1:(id-3)%6-1;
            public bool Coast=>id==2 || RegionId==4;
            public int Radius=>Capital?96:Hamlet?23:46;
            public int Extent=>Radius+(Capital?45:33);
            public string Name=>TownNames[id];
            public Town(int i,int px,int pz)
            {
                id=i; x=px; z=pz;
                floor=i==2 || i==8 || i==14?Sea+1:i==1?43:i==6 || i==12?37:26;
            }
            public int Range(int a,int b)=>Max(Abs(x-a),Abs(z-b));
            public Vector3Int Point(int a,int b,int height=1)=>new Vector3Int(x+a,floor+height,z+b);
            public int Quay=>Capital?-42:Hamlet?-14:-27;
            public int Shops=>Capital?4:Hamlet?1:2;
            public int Aisle=>Capital?11:Hamlet?5:7;
            public Vector3Int Counter(int i)=>Point((i%2==0?-1:1)*Aisle,i<2?-5:6);
            public Vector3Int Arrival=>Point(-Aisle+3,-5);
            public Vector3Int Landing=>Point(0,Capital?-25:Hamlet?-10:-16);
        }

        public readonly Town[] Towns=new Town[TownCount];
        readonly TownModel[] models=new TownModel[TownCount];
        // Towns sit on 512-block grid crossings. Older outpost cores are >=144 blocks from either edge.
        readonly int[] townIndex=new int[128*128];
        public int[] TownCells()
        {
            var cells=new int[TownCount];
            for(int i=0;i<cells.Length;i++) cells[i]=TownKey(Towns[i].x,Towns[i].z);
            return cells;
        }
        static int TownKey(int x,int z)=>(((x-MinCoord+256)>>9)<<7)+((z-MinCoord+256)>>9);
        public int TownAt(int x,int z)
        {
            if (x<MinCoord+256 || x>=Limit-256 || z<MinCoord+256 || z>=Limit-256) return -1;
            int id=townIndex[TownKey(x,z)]-1;
            return id>=0 && Towns[id].Range(x,z)<=Towns[id].Extent?id:-1;
        }
        internal TownModel Model(int i)=>models[i]??=new TownModel(Towns[i],Detail(i,72,80));
        bool NearTown(int x,int z,int margin)
        {
            int id=TownAt(x,z);
            return id>=0 && Towns[id].Range(x,z)<=Towns[id].Radius+margin;
        }
        public bool ClearOfVillages(int x,int z)
        {
            int tx=x>>9,tz=z>>9;
            for(int a=tx-2;a<=tx+1;a++) for(int b=tz-2;b<=tz+1;b++)
            {
                // Reject even potential legacy villages, before any platform-specific terrain noise.
                if (Detail(a,b,64)%4!=0) continue;
                int dx=x-(a*512+144+Detail(a,b,62)%224),dz=z-(b*512+144+Detail(a,b,63)%224);
                if (dx*dx+dz*dz<FrontierGap*FrontierGap) return false;
            }
            return true;
        }

        void PlanTowns(int[] cells,Change[] saved,Chest[] contents,Vector3? previous)
        {
            var occupied=new HashSet<int>();
            // Only choose alternative sites during a migration. Later player edits must never move a town.
            if (cells==null || cells.Length!=TownCount)
            {
                if (saved!=null) foreach(var change in saved)
                    if (Decode(change.index,out var p)) occupied.Add(TownKey(p.x,p.z));
                if (contents!=null) foreach(var c in contents)
                    if(c!=null) occupied.Add(TownKey(c.position.x,c.position.z));
                if (previous.HasValue) occupied.Add(TownKey(FloorToInt(previous.Value.x),FloorToInt(previous.Value.z)));
            }
            bool Suitable(int i,int x,int z)
            {
                if (Max(Abs(x),Abs(z))>Limit-1024 || Beyond(x,z)<550 || occupied.Contains(TownKey(x,z))) return false;
                for(int j=0;j<i;j++)
                {
                    long a=x-Towns[j].x,b=z-Towns[j].z;
                    int gap=i<3?CapitalGap:TownGap;
                    if (a*a+b*b<gap*gap) return false;
                }
                foreach(var v in Havens)
                {
                    int a=x-v.square.x,b=z-v.square.z;
                    if ((long)a*a+(long)b*b<TownGap*TownGap) return false;
                }
                return true;
            }
            float heading=Detail(0,0,85)%6283*.001f;
            for(int i=0;i<TownCount;i++)
            {
                int key=cells!=null && cells.Length==TownCount?cells[i]:-1;
                int x=(key>>7)*512+MinCoord,z=(key&127)*512+MinCoord;
                bool placed=(uint)key<townIndex.Length && Suitable(i,x,z) && ClearOfVillages(x,z);
                int reach=i<3?5050:i<9?2590:7550;
                float angle=heading+(i<3?i*2:i<9?i-2.5f:i-8.8f)*PI/3;
                int u=RoundToInt(Cos(angle)*reach/512),v=RoundToInt(Sin(angle)*reach/512);
                // Search in square rings and resolve ties with integer seed data only.
                for (int ring=0;!placed && ring<=80;ring++)
                {
                    int best=int.MaxValue;
                    for(int a=-ring;a<=ring;a++) for(int b=-ring;b<=ring;b++)
                    {
                        if (Max(Abs(a),Abs(b))!=ring) continue;
                        int cx=(u+a)*512,cz=(v+b)*512;
                        if (!Suitable(i,cx,cz) || !ClearOfVillages(cx,cz)) continue;
                        int value=(a*a+b*b)*32+Detail(cx,cz,68)%25;
                        if (value>=best) continue;
                        best=value;
                        x=cx; z=cz; placed=true;
                    }
                }
                if (!placed) throw new InvalidOperationException("Pas de terrain disponible pour "+TownNames[i]);
                Towns[i]=new Town(i,x,z);
                townIndex[TownKey(x,z)]=i+1;
            }
        }

        float TownHeight(Town town,int x,int z,float h,ref Landscape form,ref Landscape water)
        {
            int a=x-town.x,b=z-town.z;
            float radius=town.Radius;
            float range=Max(Abs(a),Abs(b));
            float k=SmoothStep(0,1,(range-radius)/(town.Extent-radius));
            float level=town.floor;
            if (town.Coast && b<town.Quay)
            {
                level-=Min(12,6+(town.Quay-b)/3);
                water=Landscape.Sea;
            }
            if (town.id==1 && b>80) level+=Min(46,(b-80)*1.6f)*(.94f+.45f*N(x,z,.045f,21));
            if (range<=radius) form=Landscape.Plain;
            return Lerp(level,h,k);
        }

        Block TownGround(Town town,int x,int z,int h)
        {
            if (h<Sea) return Block.Sand;
            if (town.id==1) return h>61?Block.Snow:Block.Shale;
            if (town.Coast) return Block.Sand;
            switch (town.RegionId)
            {
                case 0: return Block.Sand;
                case 1:return Block.Shale;
                case 2:return Block.Snow;
                default:return Block.Meadow;
            }
        }
        // Use the same square as the generator, including the last row of blocks.
        // Extent also covers the surrounding terrain blend, which stays editable.
        // The entire lower layer belongs to the town. Floating islands are independent:
        // e.g. on seed 624 a crystal quest passage is directly above a capital.
        public bool InSettlement(Vector3Int p)
        {
            if (!settlementsEnabled || (uint)p.y>=Layer || !Inside(p.x,p.y,p.z)) return false;
            int x=p.x,z=p.z;
            if (OriginalLand(x,z))
            {
                foreach (var haven in Havens)
                    if (Radius(x,z,haven.square)<=OldVillageRadius) return true;
                return false;
            }
            return NearTown(x,z,0) ||
                FindOutpost(x,z,OldVillageRadius,out var site) && site.kind==Place.Village;
        }
    }
}
