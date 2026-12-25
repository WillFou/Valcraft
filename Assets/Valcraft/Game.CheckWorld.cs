using UnityEngine;
using static Valcraft.Valley;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckOldWorlds()
        {
            foreach (var name in new[]{"val-1.json","aventure-1.json"})
            {
                var file=new LocalSave(System.IO.Path.Combine(Application.persistentDataPath,name));
                if (!file.Exists) continue;
                var data=file.Load();
                Require(data!=null,"Read old file "+name);
                var legacy=new Valley(data.changes,data.chests);
                bool same=true;
                foreach (var edit in data.changes)
                {
                    var p=new Vector3Int((int)(edit.index/80/192),(int)(edit.index%80),(int)(edit.index/80%192));
                    if (edit.index<192*192*80)
                        same &= legacy.Get(p)==edit.block && legacy.Style(p)==edit.style;
                }
                foreach (var chest in data.chests ?? System.Array.Empty<Chest>())
                    same &= legacy.ChestAt(chest.position)==chest;
                Require(same,"Read-only migration "+name+" "+data.changes.Length+" edits");
            }
        }

        void CheckWorld()
        {
            var s=player.State;
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-checkLegacyReadOnly")>=0)
                CheckOldWorlds();
            player.Home();
            Equip(Tool.None);
            s.elapsed=90;
            Sky();
            Play();
            Survey();
            int first=discovered;
            OpenMap();
            Capture("Carte");
            Mark(MapArea.center+new Vector2(70,-52));
            Require(first>0 && s.marked && MarkerDelta.x>34 && MarkerDelta.y>25,"Local chart orientation");
            RenderPreview();
            ClickMenu(new Vector2(mid+265,234));
            Require(span==768,"Zoom via map button");
            ZoomMap();
            Mark(new Vector2(MapArea.x+2,MapArea.y+2));
            Require(s.markerX==mapLeft+8 && s.markerZ==mapBottom+span-8,"World chart projection");
            Play();
            Require(Inside(MinCoord,0,MinCoord) && Inside(Limit-1,159,Limit-1) &&
                !Inside(MinCoord-1,0,0) && !Inside(Limit,0,0) && Inside(1,319,1) && !Inside(1,320,1),"65536 square, 320 levels");
            Require(player.Blocked(new Vector3(MinCoord,155,0)) && !player.Blocked(new Vector3(-1,155,-1)) &&
                player.Blocked(new Vector3(0,155,Limit)),"Negative coordinates and boundaries");
            var old=new Valley(new[]{new Change{index=Valley.Index(175,79,13),block=Block.Door,style=2}});
            Require(old.Get(175,79,13)==Block.Door && old.Style(new Vector3Int(175,79,13))==2,"Sector and local slot");
            var p=new Vector3Int(-361,141,-248);
            var roof=new Vector3Int(175,159,13);
            valley.Set(roof,Block.Window,1);
            valley.Set(p,Block.Chest);
            valley.ChestAt(p).stock[(int)Block.Roost]=3;
            valley.Set(p+Vector3Int.right,Block.Stairs,3);
            int baseHeight=valley.Relief(p.x,p.z);
            valley.Set(new Vector3Int(p.x,baseHeight,p.z),Block.Air);
            for (int i=0;i<800;i++) valley.Top(MinCoord+i%80*16,MinCoord+i/80*16);
            Require(valley.Cached<=CacheLimit && valley.Get(p)==Block.Chest && valley.Get(p.x,baseHeight,p.z)==Block.Air &&
                valley.GroundTop(p.x,p.z)==141,"Rebuild evicted terrain with edits");
            void Flight(int x,int y,int z,float yaw,float pitch,string label)
            {
                s.feet=new Vector3(x+.5f,y,z+.5f);
                s.yaw=yaw;
                s.pitch=pitch;
                s.balloon=true;
                toastUntil=selectionTime=-10;
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                UpdateTarget();
                Survey();
                terrain.Stream(s.feet);
                Require(terrain.Loaded(x,z),"Immediate terrain "+label);
                int frames=0;
                double deadline=Time.realtimeSinceStartupAsDouble+120;
                while (!terrain.Ready && Time.realtimeSinceStartupAsDouble<deadline)
                {
                    terrain.Stream(s.feet);
                    frames++;
                    System.Threading.Thread.Sleep(1);
                }
                Debug.Log($"Streaming {label} {frames} passes, {terrain.Visible} sectors");
                bool outside=UnityEngine.Mathf.Max(UnityEngine.Mathf.Abs((x>>4)-(valley.StartCell.x>>4)),
                    UnityEngine.Mathf.Abs((z>>4)-(valley.StartCell.y>>4)))>terrain.StreamRadius+9;
                Require(terrain.Ready && terrain.Visible<=terrain.MaximumSectors &&
                    (!outside || !terrain.Loaded(valley.StartCell.x,valley.StartCell.y)),"Bounded streaming "+label);
                Capture(label);
            }
            for (int x=96;x<=337;x+=8) { s.feet=new Vector3(x,110,48); Survey(); }
            Flight(335,62,54,10,28,"Fleuve");
            for (int z=54;z<940;z+=8) { s.feet=new Vector3(335,135,z); Survey(); }
            Flight(335,54,966,165,32,"Archipel");
            Flight(-271,127,81,20,20,"Cimes");
            Require(!valley.WaterAt(valley.Spawn) && !valley.WaterAt((Vector3)valley.MineEntrance),"Western ocean and dry mine");
            OpenMap();
            Capture("Monde");
            Require(discovered>first && save.Write(s,valley),"Save discoveries");
            var data=save.Load();
            var restored=new Valley(data.changes,data.chests);
            Require(data.marked && data.markerX==s.markerX && data.explored.Length>0 &&
                System.Linq.Enumerable.SequenceEqual(data.explored,s.explored),"Restore map and marker");
            Require(restored.Get(roof)==Block.Window && restored.Get(p)==Block.Chest &&
                restored.ChestAt(p).stock[(int)Block.Roost]==3 && restored.Style(p+Vector3Int.right)==3 &&
                restored.Get(p.x,baseHeight,p.z)==Block.Air,"Reload summit, chest, stairs and excavation");
            player.Home();
            Play();
            terrain.Stream(s.feet);
            Require(terrain.Loaded(valley.StartCell.x,valley.StartCell.y) && !player.Blocked(s.feet),"Return to valley");
        }
    }
}
