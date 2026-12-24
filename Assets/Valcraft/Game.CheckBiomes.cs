using UnityEngine;
using System.IO;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckNewGames()
        {
            mode=ScreenMode.Title;
            RenderPreview();
            ClickMenu(new Vector2(mid,485));
            Require(mode==ScreenMode.Create,"New game from title");
            worldDraft="Les Îles d’Azur";
            Capture("Creation");
            ClickMenu(new Vector2(mid,516));
            int seed=valley.Seed;
            var path=save.PathName;
            Require(mode==ScreenMode.Playing && seed>0 && save.Exists && System.Array.FindAll(valley.Chests,c=>c.expedition==0).Length==5 &&
                Expeditions.Length>0 && valley.Chests.Length==5+Expeditions.Length &&
                player.State.worldSeed==seed && !Adventure && !player.Blocked(player.State.feet),"Random creative slot");
            var s=player.State;
            s.elapsed=95;
            Sky();
            OpenMap();
            RenderPreview();
            ClickMenu(new Vector2(mid+260,549));
            Require(mode==ScreenMode.Regions,"Biomes from map");
            Capture("Biomes");
            Travel();
            Require(s.marked && s.visited==0 && s.feet==valley.Spawn,"Guide without teleport");
            string[] photos={"Desert","Volcan","Polaire","Foret","Tropiques"};
            for (int id=0;id<5;id++)
            {
                var c=valley.Centers[id];
                Require(valley.Region(c.x,c.y)==id && !Visited(id),"Distinct region "+photos[id]);
                int viewY=new[]{52,121,59,48,48}[id];
                int viewZ=new[]{-31,-62,-27,-22,-48}[id];
                s.feet=new Vector3(c.x+.5f,viewY,c.y+viewZ+.5f);
                s.yaw=0;
                s.pitch=id==1?23:27;
                s.flying=true;
                s.marked=false;
                Survey();
                VisitBiome();
                terrain.Stream(s.feet,true);
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                UpdateTarget();
                Capture(photos[id]);
                if (id==0 || id==2)
                {
                    int z=c.y+(id==0?40:32);
                    int y=valley.Relief(c.x,z);
                    bool clear=valley.Get(c.x,y+1,z)==Block.Chest;
                    for (int dz=1;dz<=(id==0?13:10);dz++)
                        clear &= valley.Get(c.x,y+1,z-dz)==Block.Air && valley.Get(c.x,y+2,z-dz)==Block.Air;
                    Require(clear,"Accessible entrance "+photos[id]);
                }
                Require(Visited(id) && flockRegion==id && !player.Blocked(s.feet),"Visit "+photos[id]);
                player.Home();
                OpenMap();
                OpenRegions();
                destination=id;
                Travel();
                Require(mode==ScreenMode.Playing && CurrentRegion==id && !player.Blocked(s.feet) &&
                    player.Blocked(s.feet-Vector3.up*.03f),"Safe travel to "+photos[id]);
            }
            OpenMap();
            OpenRegions();
            Capture("Voyages");
            Play();
            var point=Vector3Int.FloorToInt(s.feet)+Vector3Int.up*8;
            valley.Set(point,Block.GlowCap);
            int coralReserve=player.Workshop.Count(Block.CoralStone);
            Require(player.Workshop.Collect(Block.CoralStone) && player.Workshop.Count(Block.CoralStone)==coralReserve,
                "Creative collection keeps the reserve intact");
            ManualSave();
            Require(!dirty && save.Load().visited==31,"Manual save");
            Require(File.Exists(path+".bak"),"Automatic backup");
            Pause();
            Capture("PauseMonde");
            NewWorld();
            worldDraft="Les Îles d’Azur";
            createAdventure=true;
            CreateSlot();
            Require(Adventure && seed!=valley.Seed && path!=save.PathName && System.Array.FindAll(valley.Chests,c=>c.expedition==0).Length==8 &&
                Expeditions.Length>0 && valley.Chests.Length==8+Expeditions.Length && Seals==0 &&
                player.State.visited==0 && player.Workshop.Count(Block.CoralStone)==0,"Independent same-name adventure");
            var other=valley;
            OpenLibrary();
            int first=slots.FindIndex(item=>item.path==path);
            Require(first>=0 && slots.Exists(item=>item.path==save.PathName),"Find both saves");
            pageNumber=first/PerPage;
            Capture("Mondes");
            ClickMenu(new Vector2(mid+300,178+first%PerPage*87));
            Require(!Adventure && valley.Seed==seed && player.State.visited==31 &&
                player.Workshop.Count(Block.CoralStone)==coralReserve && player.Workshop.Unlimited(Block.CoralStone) &&
                valley.Get(point)==Block.GlowCap,"Restore creative slot and full catalog");
            var copy=new Valley(seed:seed);
            int differences=0;
            bool same=true;
            for (int x=-820;x<1050;x+=27)
            for (int z=-874;z<940;z+=33)
            {
                int h=valley.Relief(x,z);
                if (other.Relief(x,z)!=h) differences++;
                if (copy.Relief(x,z)!=h || copy.Region(x,z)!=valley.Region(x,z)) same=false;
            }
            Require(differences>1000 && same,"Seed changes terrain and reproduces exactly");
            for (int i=0;i<5;i++)
            {
                var a=copy.Centers[i];
                bool found=false;
                for (int x=a.x-60;x<a.x+60 && !found;x++)
                for (int z=a.y-60;z<a.y+60 && !found;z++)
                {
                    int y=copy.GroundTop(x,z);
                    found=copy.Get(x,y,z)==(Block)((int)Block.Cactus+i);
                }
                Require(found,"Resource "+photos[i]);
            }
        }
    }
}
