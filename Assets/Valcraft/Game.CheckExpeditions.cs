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
        static ExpeditionSite[] CheckExpeditionWorld(Valley land)
        {
            // Old caches must remain byte-for-byte identical, not merely keep their count.
            var old=new Dictionary<long,Change>();
            foreach (var c in land.Changes()) old[c.index]=c;
            var original=land.Chests;
            var originalStock=new int[original.Length][];
            for (int i=0;i<original.Length;i++) originalStock[i]=(int[])original[i].stock.Clone();
            var sites=land.AddExpeditions();
            Require(sites.Length==ExpeditionSite.Kinds,"Six sites for reference seed "+land.Seed);
            Require(land.Chests.Length==original.Length+sites.Length,"One new chest per site");
            foreach (var c in land.Changes())
                if (old.TryGetValue(c.index,out var previous))
                {
                    if (c.block!=previous.block || c.style!=previous.style) throw new InvalidOperationException("Historical edit changed");
                    old.Remove(c.index);
                }
            Require(old.Count==0,"All original cache/treasure edits retained");
            for (int i=0;i<original.Length;i++)
            {
                var c=land.ChestAt(original[i].position);
                Require(c==original[i] && c.expedition==0 && string.Join(",",c.stock)==string.Join(",",originalStock[i]),"Historical chest intact");
            }
            var walker=new Explorer(land,null,true);
            var kinds=new HashSet<int>();
            foreach (var site in sites)
            {
                var p=site.chest-Vector3Int.up;
                Require(site.Valid && kinds.Add(site.kind) && land.Region(p.x,p.z)==site.kind-1,"Valid unique site "+site.kind);
                var loot=land.ChestAt(site.chest);
                Require(loot!=null && loot.expedition==site.kind+1 && !loot.Empty,"Tagged stocked chest "+site.kind);
                int end=land.Relief(p.x,p.z-10)-p.y;
                int last=end;
                for (int z=-10;z<=-1;z++)
                {
                    int level=z>=-4?0:RoundToInt(end*(-z-4)/6f);
                    var feet=new Vector3(p.x+.5f,p.y+level+1.01f,p.z+z+.5f);
                    if (Abs(level-last)>1 || walker.Blocked(feet) || !walker.Blocked(feet-Vector3.up*.03f))
                        throw new InvalidOperationException("Obstructed approach "+site.kind+" at "+z);
                    last=level;
                }
                var origin=new Vector3(p.x+.5f,p.y+1.01f+Explorer.Eye,p.z-1.5f);
                var direction=((Vector3)site.chest+Vector3.one*.5f-origin).normalized;
                Require(walker.Cast(origin,direction,out var aimed,out _) && aimed==site.chest,"Chest can be targeted from entrance "+site.kind);
            }
            return sites;
        }

        IEnumerator CheckExpeditionGame()
        {
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            string path=null;
            try
            {
                Require(ExpeditionSite.Normalize(null).Length==0,"Legacy progress defaults to no expeditions");
                const int seed=20261215;
                var land=new Valley(seed:seed);
                land.AddTreasures(); land.AddCaches();
                var sites=CheckExpeditionWorld(land);
                var repeat=new Valley(seed:seed);
                repeat.AddTreasures(); repeat.AddCaches();
                var again=repeat.AddExpeditions();
                Require(again.Length==sites.Length,"Deterministic count");
                for (int i=0;i<sites.Length;i++) Require(again[i].chest==sites[i].chest,"Deterministic location "+i);
                foreach (int other in new[]{1,1234567})
                {
                    var sample=new Valley(seed:other);
                    sample.AddCaches(); CheckExpeditionWorld(sample);
                }
                var state=new Explorer(land,null,true).State;
                state.expeditions=sites;
                state.adventureMode=true;
                state.worldName="Recette expéditions";
                Directory.CreateDirectory(DirectoryPath);
                path=Path.Combine(DirectoryPath,"aventure-expeditions-check-"+Guid.NewGuid().ToString("N")+".json");
                var file=new LocalSave(path);
                Require(file.Write(state,land),"Write dedicated test slot");
                Require(SwitchWorld(file,state,true,land),"Load dedicated test slot");
                Play();
                foreach (var landmark in Expeditions)
                {
                    var p=landmark.chest;
                    player.State.feet=new Vector3(p.x+.5f,p.y+10,p.z-14.5f);
                    player.State.yaw=0; player.State.pitch=30;
                    terrain.Stream(player.State.feet,true);
                    eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                    UpdateTarget(); Capture("Expeditions-Lieu-"+landmark.kind);
                }
                player.Home();
                player.State.marked=false;
                OpenMap(); RenderPreview();
                ClickMenu(new Vector2(mid+266,457)); RenderPreview();
                Require(mode==ScreenMode.Expeditions && Seals==0,"Journal accessible from map");
                Capture("Expeditions-Carnet");
                var site=Expeditions[1];
                ClickMenu(new Vector2(mid-376+676,170+70+31));
                Require(mode==ScreenMode.Playing && player.State.marked && player.State.markerX==site.chest.x &&
                    player.State.markerZ==site.chest.z-16,"Selected card sets approximate marker");
                var chest=valley.ChestAt(site.chest);
                player.State.feet=(Vector3)site.chest+new Vector3(.5f,30,.5f);
                DiscoverExpeditions();
                Require(!site.discovered,"High flyover not discovered");
                player.State.feet=(Vector3)site.chest+new Vector3(.5f,.01f,-2.5f);
                DiscoverExpeditions();
                Require(site.discovered && !site.collected,"Proximity discovers but does not award");
                Require(!site.Claim(new Chest { position=site.chest,expedition=0 }),"Ordinary chest cannot award seal");
                OpenInventory(chest);
                Require(site.collected && Seals==1 && !chest.Empty,"Opening awards seal and preserves loot");
                Play(); OpenInventory(chest);
                Require(Seals==1 && !site.Claim(chest),"Reopen cannot award a second seal");
                Play();
                // Transfer actual loot via the unchanged inventory logic, then demolish the empty chest.
                for (int id=1;id<chest.stock.Length;id++)
                    if (chest.stock[id]>0) player.Workshop.Transfer(chest,(Block)id,false,true);
                Require(chest.Empty,"All reward items transferable");
                valley.Set(site.chest,Block.Air);
                Require(valley.Get(site.chest)==Block.Air && Seals==1,"Collected seal survives demolition");
                dirty=true; SaveNow();
                var loaded=file.Load();
                Require(loaded!=null && loaded.expeditions.Length==sites.Length,"Additive JSON round-trip");
                Require(SwitchWorld(file,loaded,true),"Reopen expedition world");
                Require(Seals==1 && Expeditions[1].discovered && valley.Get(site.chest)==Block.Air,"No chest or seal respawn on reload");
                Play(); OpenMap(); OpenExpeditions(); RenderPreview(); Capture("Expeditions-Sceau");
                var legacy=new Progress { changes=Array.Empty<Change>(),feet=valley.Spawn,worldSeed=seed };
                var legacyLand=new Valley(seed:seed);
                Require(SwitchWorld(file,legacy,false,legacyLand),"Old world without expedition metadata");
                Require(Expeditions.Length==0 && valley.Chests.Length==0,"No automatic retrofit");
                var corrupted=ExpeditionSite.Normalize(new[]{null,new ExpeditionSite{kind=99,chest=site.chest},site,site});
                Require(corrupted.Length==1 && corrupted[0].collected && corrupted[0].discovered,"Normalize malformed/duplicate records");
                Debug.Log("VALCRAFT EXPEDITIONS CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            finally
            {
                // Do not write again on quit and do not touch any other world files.
                started=false;
                if (path!=null)
                    foreach (string suffix in new[]{"",".tmp",".bak"})
                        try { File.Delete(path+suffix); } catch (IOException ex) { Debug.LogWarning(ex); }
            }
        }
    }
}
