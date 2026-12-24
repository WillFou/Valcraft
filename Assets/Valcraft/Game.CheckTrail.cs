using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static void WalkMaze(Valley land,int id,bool solved)
        {
            var v=land.Havens[id];
            var pending=new Queue<Vector3Int>();
            var seen=new HashSet<Vector3Int>();
            pending.Enqueue(v.Door);
            var moves=new[]{Vector3Int.left,Vector3Int.right,Vector3Int.forward,Vector3Int.back};
            while (pending.Count>0)
            {
                var cell=pending.Dequeue();
                var offset=cell-v.temple;
                if (offset.x< -10 || offset.x>15 || offset.z< -11 || offset.z>15 ||
                    seen.Contains(cell) || land.Get(cell)!=Block.Air ||
                    land.Get(cell+Vector3Int.up)!=Block.Air || land.Get(cell+Vector3Int.down)==Block.Air) continue;
                seen.Add(cell);
                foreach (var direction in moves) pending.Enqueue(cell+direction);
            }
            // Paths must really be traversable at player height, including the three plinths.
            for (int n=0;n<Labyrinth.Count;n++)
            {
                var p=v.temple+new Vector3Int(Labyrinth.X(n)+1,1,Labyrinth.Z(n));
                if (!seen.Contains(p)) throw new InvalidOperationException("Room unreachable "+land.Seed+"/"+id+"/"+n);
            }
            Require(seen.Contains(v.Vault+Vector3Int.back)==solved && seen.Contains(v.Stash+Vector3Int.left)==solved,
                "Main and secret doors, unlocked="+solved);
        }

        static void ValidateTrailSeed(int seed)
        {
            var land=new Valley(seed:seed);
            var replay=new Valley(seed:seed);
            var explorer=new Explorer(land,null,true);
            var trail=explorer.State.route;
            for (int i=0;i<3;i++)
            {
                var v=land.Havens[i];
                Require(v.square==replay.Havens[i].square && v.temple==replay.Havens[i].temple &&
                    SectorFingerprint(land,v.temple.x&~15,v.temple.z&~15)==
                    SectorFingerprint(replay,v.temple.x&~15,v.temple.z&~15),"Stable temple "+seed+"/"+i);
                for (int role=0;role<2;role++)
                {
                    var stand=StandAt(v.Person(role));
                    Require(!explorer.Blocked(stand) && explorer.Blocked(stand-Vector3.up*.03f) &&
                        !land.WaterAt(stand),"Supported merchant or guide "+role);
                }
                Require(!land.CanRemove(v.Vault) && !land.CanRemove(v.Stash) &&
                    !explorer.CanPlace(v.Door) && !land.ChestAt(v.Vault).Empty && !land.ChestAt(v.Stash).Empty,
                    "No building or empty treasure at the two sealed chambers");
                WalkMaze(land,i,false);
                var order=v.maze.Order;
                var stone=v.Stone(order[0]);
                land.Set(stone,Block.Air);
                Require(land.Get(stone)==Valley.Rune(order[0]) && !trail.Press(land,i,order[0]),"Rune protected before delivery");
                var deal=SourceTrail.Deal(i,0);
                explorer.State.stock[(int)deal.cost]=deal.quantity;
                explorer.State.stock[(int)deal.gift]=9999;
                Require(!trail.Trade(explorer,i,0) && explorer.Workshop.Count(deal.cost)==deal.quantity,"Full bag rollback");
                explorer.State.stock[(int)deal.gift]=0;
                Require(trail.Trade(explorer,i,0) && !trail.Trade(explorer,i,0) &&
                    explorer.Workshop.Count(deal.cost)==0 && explorer.Workshop.Count(deal.gift)==deal.amount,"One delivery per village");
                Require(trail.Press(land,i,order[0]) && !trail.Press(land,i,order[2]) && trail.steps[i]==0,"Wrong rune resets sequence");
                for (int j=0;j<3;j++)
                    Require(trail.Press(land,i,order[j]) && trail.steps[i]==j+1,"Rune progress "+j);
                Require(!trail.Press(land,i,order[0]) && trail.Solved(i),"No resealing");
                WalkMaze(land,i,true);
            }
            for (int i=0;i<land.Vistas.Length;i+=3)
            {
                var fall=land.Vistas[i]; var arch=land.Vistas[i+1]; var cave=land.Vistas[i+2];
                Require(land.Relief(fall.x,fall.z)==fall.y && land.Wet(fall.x,fall.z-4),"Waterfall lip over water");
                Require(land.Get(arch)==Block.Sandstone && land.Get(arch+Vector3Int.down*6)==Block.Air,"Hollow arch");
                Require(land.Get(cave)==Block.Moss && land.Get(cave+Vector3Int.up*12)==Block.Air &&
                    land.Get(cave+Vector3Int.up*20)!=Block.Air,"Crystal cavern clearance");
            }
            foreach (var point in land.Aeries)
                Require(!explorer.Blocked(StandAt(point)) && explorer.Blocked(StandAt(point)-Vector3.up*.03f) &&
                    land.IsLocked(point),"Safe wild nest");
        }

        void CheckTrailPlay()
        {
            Require(Dragon.Species==35 && Races.Length==35 && Effects.Length==35 && DefaultNames.Length==35 &&
                Scales.GetLength(0)==35 && Powers.Length==35,"Thirty-five consistent dragon profiles");
            Play();
            OpenAtlas();
            Capture("026-Route");
            Require(mode==ScreenMode.Atlas && buttons.Exists(b=>b.action==MenuAction.Waypoint && b.index==0),"Route screen buttons");
            bool before=Trail.guidance;
            ClickMenu(new Vector2(mid-247,611));
            Require(Trail.guidance!=before,"Optional help toggle");
            Trail.guidance=true;
            Play();
            Require(!Trail.ReceiveEgg(player,0),"No egg without relic");
            for (int i=0;i<3;i++)
            {
                var v=valley.Havens[i];
                player.State.feet=StandAt(v.Person(0)+Vector3Int.back);
                player.State.yaw=0;
                Play();
                AnimateRoute();
                Require(inhabitants[2*i] && inhabitants[2*i+1],"Both town actors");
                ActHere();
                Require(mode==ScreenMode.Bazaar && marketTown==i && marketRole==0,"Guide interaction");
                var deal=SourceTrail.Deal(i,0);
                player.State.stock[(int)deal.cost]=deal.quantity;
                if (i==0) Capture("026-Mission");
                MakeDeal(0);
                Require(Trail.Helped(i) && CanTravelTrail(i+3),"Mission unlocks temple travel");
                Play();
                player.State.feet=StandAt(v.Person(1)+Vector3Int.back);
                ActHere();
                deal=SourceTrail.Deal(i,1);
                player.State.stock[(int)deal.cost]=deal.quantity;
                int count=player.Workshop.Count(deal.gift);
                MakeDeal(1);
                Require(player.Workshop.Count(deal.gift)==count && player.Workshop.Count(deal.cost)==deal.quantity,
                    "Creative trade leaves physical stock unchanged");
                TravelTrail(3+i);
                Require(mode==ScreenMode.Playing && TrailTarget()==17+i,"Travel to portal");
                OpenInventory(valley.ChestAt(v.Vault));
                Require(mode==ScreenMode.Playing && !Trail.Claimed(i),"No early relic");
                if (i==0) { terrain.Stream(player.State.feet,true); Capture("026-Runes"); }
                foreach (int choice in v.maze.Order)
                {
                    player.State.feet=StandAt(v.Stone(choice)+Vector3Int.left);
                    ActHere();
                }
                Require(Trail.Solved(i),"Context interaction reaches all three runes");
                var chest=valley.ChestAt(v.Vault);
                player.State.feet=StandAt(v.Vault+Vector3Int.back);
                OpenInventory(chest);
                Require(Trail.Claimed(i) && Trail.Total==i+1,"Relic registered");
                Array.Clear(chest.stock,0,chest.stock.Length);
                Play();
                OpenInventory(chest);
                Require(chest.Empty && Trail.Total==i+1,"No duplicate loot");
                player.State.feet=StandAt(v.Stash+Vector3Int.left);
                OpenInventory(valley.ChestAt(v.Stash));
                Play();
                if (i==0) Require(!Trail.ReceiveEgg(player,1),"Second guardian still locked");
            }
            player.State.stock[(int)Block.Apple]=0;
            for (int i=0;i<2;i++)
            {
                TravelTrail(i+6);
                AnimateRoute();
                Require(TrailTarget()==15+i && wildEggs[i] && wildGuardians[i].body,"Guardian reached");
                terrain.Stream(player.State.feet,true);
                Capture(i==0?"026-Sylve":"026-Nacre");
                ActHere();
                ActHere();
                Require(Breed(i+11).found && player.Workshop.Count(Block.Apple)==0,"One egg per wild species");
            }
            AdvanceRefuge(Dragon.HatchTime);
            var pad=Vector3Int.FloorToInt(valley.Spawn)+Vector3Int.back*3;
            site=pad;
            valley.Set(pad,Block.Roost);
            resident=13;
            Require(Missing()!=null,"Crossing needs adult parents");
            for (int i=0;i<2;i++)
            {
                var d=Breed(i+11);
                Require(d.Hatched,"Wild egg hatched");
                d.meals=3;
                d.roost=pad+Vector3Int.right*(i==0?-2:2);
                valley.Set(d.roost,Block.Roost);
            }
            int savedRelics=Trail.relics;
            Trail.relics=3;
            Require(Missing()!=null,"Crossing needs all three relics");
            Trail.relics=savedRelics;
            Require(Missing()==null,"Valid parents and three relics");
            Adopt();
            Require(Breed(13).found && Breed(13).roost==pad,"Zenith egg installed");
            AdvanceRefuge(Dragon.HatchTime);
            var child=Breed(13);
            child.meals=3;
            player.Home();
            terrain.Stream(player.State.feet,true);
            var crop=new Plot { crop=Block.Wheat,ground=Vector3Int.FloorToInt(valley.Spawn)+Vector3Int.down+Vector3Int.left*3 };
            plots.Add(crop);
            chosen=11;
            ChooseDragon();
            UsePower();
            Require(crop.Stage==3 && Drake.recharge>0,"Sylve matures wheat");
            plots.Remove(crop);
            Destroy(crop.model.gameObject);
            chosen=12;
            ChooseDragon();
            player.State.feet=new Vector3(valley.Spawn.x,146.01f,valley.Spawn.z);
            player.State.yaw=0;
            var bridgeOrigin=Vector3Int.FloorToInt(player.State.feet)+Vector3Int.down;
            UsePower();
            Require(valley.Get(bridgeOrigin+Vector3Int.forward*9)==Block.Ice &&
                valley.Get(bridgeOrigin+Vector3Int.forward*10)==Block.Air,"Nacre creates a nine-block starter bridge");
            player.Home();
            chosen=13;
            ChooseDragon();
            ChangePlumage();
            Require(Drake==child && child.crest==1,"Cosmetic per dragon");
            player.State.riding=true;
            child.bond=80;
            UsePower();
            Require(player.wind==24 && child.recharge>0,"Rank four solar flight");
            player.State.riding=false;
            OpenRefuge();
            Capture("026-Refuge");
            string path=Path.Combine(Application.temporaryCachePath,"valcraft-026-"+Guid.NewGuid().ToString("N")+".json");
            try
            {
                var file=new LocalSave(path);
                Require(file.Write(player.State,valley),"Trail save");
                var data=file.Load();
                var copy=new Valley(data.changes,data.chests,data.worldSeed);
                var exp=new Explorer(copy,data,Adventure);
                Require(exp.State.route.Total==3 && exp.State.route.secrets==7 && exp.State.route.deliveries==7 &&
                    exp.State.companions[12].crest==1 && exp.State.companions[12].roost==pad,"Trail reload with family");
                for (int i=0;i<3;i++)
                {
                    WalkMaze(copy,i,true);
                    Require(copy.ChestAt(copy.Havens[i].Vault).Empty && !data.route.Trade(exp,i,0),"No refill or duplicate delivery");
                }
            }
            finally
            {
                foreach (string suffix in new[]{"",".tmp",".bak"}) if (File.Exists(path+suffix)) File.Delete(path+suffix);
            }
        }

        IEnumerator CheckTrailGame()
        {
            for (int i=0;i<4;i++) yield return new WaitForEndOfFrame();
            string failure=null;
            try
            {
                foreach (int seed in new[]{1,-1,42,26021,20261216,int.MinValue,int.MaxValue})
                    ValidateTrailSeed(seed);
                CheckBondRules();
                CheckTrailPlay();
            }
            catch (Exception ex) { failure=ex.ToString(); }
            if (failure!=null) { Debug.LogError(failure); Application.Quit(1); }
            else { Debug.Log("VALCRAFT TRAIL CHECK PASSED"); Application.Quit(0); }
        }
    }
}
