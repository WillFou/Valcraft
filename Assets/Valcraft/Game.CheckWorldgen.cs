using System;
using System.Collections;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static ulong SectorFingerprint(Valley land,int x,int z)
        {
            ulong result=14695981039346656037UL;
            for (int a=x;a<x+Valley.Chunk;a++)
            for (int b=z;b<z+Valley.Chunk;b++)
            for (int y=0;y<Valley.Height;y++)
                unchecked { result=(result^(byte)land.Get(a,y,b))*1099511628211UL; }
            return result;
        }

        static void ValidateWorldgenSeed(int seed)
        {
            var land=new Valley(seed:seed);
            ValleySurvey.CheckHome(land);
            Debug.Log(ValleySurvey.Measure(land));
            var replay=new Valley(seed:seed);
            var explorer=new Explorer(land,null,true);
            Require(land.Seed==seed && land.Spawn==replay.Spawn && land.NestSite==replay.NestSite,"Stable landmarks "+seed);
            Require(!explorer.Blocked(land.Spawn) && explorer.Blocked(land.Spawn-Vector3.up*.03f) &&
                !land.WaterAt(land.Spawn),"Safe, dry and supported spawn "+seed);
            for (int a=-5;a<=5;a++) for (int b=-5;b<=5;b++)
            {
                int x=land.StartCell.x+a,z=land.StartCell.y+b;
                Require(land.Get(x,25,z)==Block.Meadow && land.Get(x,26,z)==Block.Air &&
                    land.Get(x,27,z)==Block.Air,"Spawn clearing "+seed+" "+a+" "+b);
            }
            Require(land.Get(land.StartCell.x+8,26,land.StartCell.y)==Block.Cedar,"Starter wood");
            var mine=land.MineEntrance;
            Require(land.Get(mine+Vector3Int.down)==Block.Pavers && land.Get(mine)==Block.Air &&
                land.Get(mine+Vector3Int.up)==Block.Air && !land.WaterAt((Vector3)mine),"Dry mine entrance");
            for (int z=0;z<16;z++) Require(land.Get(mine+new Vector3Int(0,0,z))==Block.Air,"Walkable mine axis");
            for (int i=0;i<4;i++)
                Require(land.Get(mine+new Vector3Int(6,0,10+i*2))==(Block)((int)Block.Ruby+i),"Four natural mine gems");
            Require(land.Get(land.NestSite+Vector3Int.down)==Block.Meadow && land.Get(land.NestSite)==Block.Air,"Nest ledge");
            for (int i=1;i<4;i++)
                Require(land.Get(land.Shrines[i]+Vector3Int.down)==Block.Parquet &&
                    land.Get(land.Shrines[i])==Block.Air,"Open shrine");
            for (int i=0;i<5;i++)
            {
                var point=land.Landing(i);
                Require(land.Region(point.x,point.y)==i && !land.Wet(point.x,point.y) &&
                    land.Get(point.x,land.Relief(point.x,point.y),point.y)==(i==2?Block.Snow:Block.Meadow),"Safe biome landing");
            }
            var coordinates=new[]{new Vector2Int(0,0),new Vector2Int(176,176),new Vector2Int(192,192),
                new Vector2Int(-16,-16),new Vector2Int(Valley.MinCoord,Valley.MinCoord),
                new Vector2Int(Valley.Limit-16,Valley.Limit-16)};
            var hashes=new ulong[coordinates.Length];
            for (int i=0;i<coordinates.Length;i++) hashes[i]=SectorFingerprint(land,coordinates[i].x,coordinates[i].y);
            for (int i=coordinates.Length-1;i>=0;i--)
                Require(hashes[i]==SectorFingerprint(replay,coordinates[i].x,coordinates[i].y),"Order-independent voxel fingerprint "+seed+" "+i);
            land.AddTreasures();
            for (int i=0;i<3;i++)
            {
                var chest=land.ChestAt(land.TreasureSites[i]);
                Require(chest!=null && chest.treasure==i+1 && !chest.Empty,"Quest treasure "+i);
            }
        }

        static void CheckNaturalSites()
        {
            var land=new Valley(seed:42);
            int caves=0,ruins=0;
            for (int x=-640;x<=640 && caves==0;x+=32)
            for (int z=-640;z<=640 && caves==0;z+=32)
            {
                int h=land.Relief(x,z);
                if (h>35 && land.Get(x,25,z)==Block.Air && land.Get(x,35,z)!=Block.Air) caves++;
            }
            Require(caves>0,"Dry underground cavities outside the starting mine");
            // Locate naturally generated loot using the ruin-owner tile formula.
            for (int tx=-7;tx<=7 && ruins<2;tx++)
            for (int tz=-7;tz<=7 && ruins<2;tz++)
            {
                int x=tx*96+24+land.Detail(tx,tz,81)%49,z=tz*96+24+land.Detail(tx,tz,82)%49;
                var p=new Vector3Int(x,land.Relief(x,z)+1,z);
                if (land.IsLocked(p) || land.Get(p)!=Block.Chest || !land.Natural(p)) continue;
                var chest=land.ChestAt(p);
                Require(!chest.Empty && !land.CanRemove(p),"Natural loot cannot be mined while stocked");
                Array.Clear(chest.stock,0,chest.stock.Length);
                var restored=new Valley(land.Changes(),land.Chests,land.Seed);
                Require(restored.ChestAt(p).Empty,"Natural loot stays empty after reload");
                restored.Set(p,Block.Air);
                var again=new Valley(restored.Changes(),restored.Chests,land.Seed);
                Require(again.Get(p)==Block.Air,"Demolished ruin chest remains removed");
                ruins++;
            }
            Require(ruins>0,"Procedural ruin found");
        }

        static void CheckWorldgenCacheAndSave()
        {
            var land=new Valley(seed:22021);
            var p=new Vector3Int(Valley.MinCoord+3,151,Valley.MinCoord+3);
            land.Set(p,Block.Door,3);
            ulong original=SectorFingerprint(land,0,0);
            for (int i=1;i<=Valley.CacheLimit+20;i++)
            {
                int x=Valley.MinCoord+(i/Valley.Across)*Valley.Chunk;
                int z=Valley.MinCoord+(i%Valley.Across)*Valley.Chunk;
                land.Get(x,0,z);
            }
            Require(land.Cached==Valley.CacheLimit,"Bounded generated-sector cache");
            Require(land.Get(p)==Block.Door && land.Style(p)==3 && !land.Natural(p),"Edit survives eviction");
            Require(SectorFingerprint(land,0,0)==original,"Natural sector regenerated exactly");
            land.AddTreasures();
            var chest=land.ChestAt(land.TreasureSites[0]);
            Array.Clear(chest.stock,0,chest.stock.Length);
            chest.treasure=0;
            string path=Path.Combine(Application.temporaryCachePath,"worldgen-026-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var file=new LocalSave(path);
                var state=new Explorer(land,null,true).State;
                Require(file.Write(state,land),"Write new save");
                var data=file.Load();
                Require(data!=null && data.version==Valley.GenerationVersion && data.worldSeed==land.Seed,"Read versioned save");
                var restored=new Valley(data.changes,data.chests,data.worldSeed);
                Require(restored.Get(p)==Block.Door && restored.Style(p)==3 &&
                    restored.ChestAt(land.TreasureSites[0]).Empty && restored.ChestAt(land.TreasureSites[0]).treasure==0,"Persist empty quest chest and edit");
                restored.Set(land.TreasureSites[0],Block.Air);
                var again=new Valley(restored.Changes(),restored.Chests,restored.Seed);
                Require(again.Get(land.TreasureSites[0])==Block.Air,"Removed treasure never respawns");
                Require(SectorFingerprint(again,0,0)==original,"Save retains base terrain");
            }
            finally
            {
                foreach (string suffix in new[]{"",".tmp",".bak"}) if (File.Exists(path+suffix)) File.Delete(path+suffix);
            }
        }

        void CheckFrontier()
        {
            // Validate Unity's JsonUtility itself, including keys above Int32.MaxValue.
            var prior=new Progress { version=36, worldSeed=1683533928, explored=new int[512],
                changes=new[]{new Change{index=((208+928)*2048+1119+928)*160+151,block=Block.Stairs,style=3}} };
            prior.explored[511]=int.MinValue;
            var data=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(prior));
            SaveUpgrade.ReadWorld(data);
            Require(data.version==Valley.GenerationVersion && data.atlas.Count==1 && data.changes[0].index>int.MaxValue,"0.36 import");
            var converted=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(data));
            SaveUpgrade.ReadWorld(converted);
            var land=new Valley(converted.changes,null,converted.worldSeed);
            var stair=new Vector3Int(208,151,1119);
            Require(land.Style(stair)==3 && land.Get(stair)==Block.Stairs,"Preserved old northern edge");
            var pilot=new Explorer(land,null);
            pilot.State.flying=true;
            foreach (int dir in new[]{0,1,2,3})
            {
                pilot.State.feet=new Vector3(dir==1?1119:dir==3?-927:208,142,dir==0?1119:dir==2?-927:208);
                pilot.State.yaw=90*dir;
                for (int i=0;i<20;i++) pilot.Step(Vector3.forward,false,false,.05f);
                var p=Vector3Int.FloorToInt(pilot.State.feet);
                Require(!Valley.OriginalLand(p.x,p.z) && land.Get(p.x,0,p.z)!=Block.Air,"Flight past old border "+dir);
            }
            var far=new Vector3Int(32010,151,-29770);
            land.Set(far,Block.Chest);
            land.ChestAt(far).stock[(int)Block.Diamond]=7;
            pilot.State.changes=land.Changes();
            pilot.State.chests=land.Chests;
            pilot.State.hotbar[0]=-(int)Tool.Pick;
            var result=JsonUtility.FromJson<Progress>(JsonUtility.ToJson(pilot.State));
            SaveUpgrade.ReadWorld(result);
            var replay=new Valley(result.changes,result.chests,result.worldSeed);
            Require(replay.ChestAt(far).stock[(int)Block.Diamond]==7 && result.hotbar[0]==-(int)Tool.Pick,
                "Far chest and saved tool");
            result.marked=true; result.markerX=208; result.markerZ=1120;
            result.feet=new Vector3(208.5f,139,1126);
            Require(!Valcraft.Waypoint.Arrived(result,false,default),"Marker outside radius");
            result.feet=new Vector3(208.5f,138,1120);
            Require(Valcraft.Waypoint.Arrived(result,false,default) && !result.marked,"Arrival in flight");
            OpenMap();
            for (int i=0;i<4;i++) ZoomMap();
            Require(span==256,"Four zoom levels");
            Play();
        }

        IEnumerator CheckWorldgenGame()
        {
            string failure=null;
            try
            {
                foreach (int seed in new[]{1,-1,42,22021,20261216,int.MinValue,int.MaxValue})
                    ValidateWorldgenSeed(seed);
                var a=new Valley(seed:42);
                var b=new Valley(seed:43);
                int different=0,wet=0,dry=0;
                for (int x=0;x<192;x+=4) for (int z=0;z<192;z+=4)
                    if (a.Relief(x,z)!=b.Relief(x,z)) different++;
                Require(different>1200 && a.StartCell!=b.StartCell,"Different seeds change the former core");
                for (int x=Valley.OldMin;x<Valley.OldLimit;x+=16)
                for (int z=Valley.OldMin;z<Valley.OldLimit;z+=16)
                {
                    if (a.Relief(x,z)<Valley.Sea-1) wet++;
                    else dry++;
                }
                Require(wet>0 && dry>0,"Wet and dry terrain");
                CheckWorldgenCacheAndSave();
                CheckFrontier();
                CheckNaturalSites();

                var land=new Valley(seed:42);
                land.AddCaches();
                var ice=land.Centers[2];
                Require(land.Get(ice.x,Winter.Floor,ice.y)==Block.Polar,"Frozen centre");
                Require(land.Get(ice.x,Winter.Floor+1,ice.y+32)==Block.Chest,"Blue cave treasure");
                for (int z=-24;z<32;z++)
                {
                    var feet=new Vector3Int(ice.x,Winter.Floor+1,ice.y+z);
                    Require(land.Get(feet)==Block.Air && land.Get(feet+Vector3Int.up)==Block.Air &&
                        land.Get(feet+Vector3Int.down)!=Block.Air,"Open ice route "+z);
                }
                var skater=new Explorer(land,null);
                skater.State.feet=new Vector3(ice.x+.5f,Winter.Floor+1.01f,ice.y-5.5f);
                skater.State.yaw=0;
                for (int k=0;k<60;k++) skater.Step(Vector3.forward,false,false,1f/60);
                float releaseZ=skater.State.feet.z;
                for (int k=0;k<120;k++) skater.Step(Vector3.zero,false,false,1f/60);
                float coast=skater.State.feet.z-releaseZ;
                Require(coast>3 && coast<4 && skater.Grounded,"Glide and brake on polar ice");
                var sites=land.AddExpeditions();
                land.AddNatureHabitats();
                ValleySurvey.CheckHome(land);
                GuideLowland(valley.MeadowCentre);
                Require(player.State.marked && player.State.markerX==valley.MeadowCentre.x &&
                    player.State.markerZ==valley.MeadowCentre.y,"Meadow waypoint");
                GuideLowland(valley.FishingBank);
                Require(player.State.markerX==valley.FishingBank.x && player.State.markerZ==valley.FishingBank.y,
                    "Fishing waypoint");
                player.State.marked=false;
                Require(sites.Length>0 && sites.Length<=ExpeditionSite.Kinds,"Procedural expedition sites");
                foreach (var site in sites)
                    Require(land.Get(site.chest)==Block.Chest && land.ChestAt(site.chest).expedition==site.kind+1,"Registered expedition chest");
                Require(!new Explorer(land,null).Blocked(land.Spawn),"Landmarks do not obstruct spawn");
                terrain.Stream(valley.Spawn,true);
                Require(terrain.Ready && terrain.Visible<=(2*terrain.StreamRadius+1)*(2*terrain.StreamRadius+1) && terrain.Loaded(valley.StartCell.x,valley.StartCell.y),"Initial streamed mesh");
            }
            catch (Exception ex) { failure=ex.ToString(); }
            if (failure!=null) { Debug.LogError(failure); Application.Quit(1); }
            else { Debug.Log("VALCRAFT WORLDGEN CHECK PASSED"); Application.Quit(0); }
            yield break;
        }
    }
}
