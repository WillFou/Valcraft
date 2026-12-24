using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static void CheckNatureShapes()
        {
            for (int kind=0;kind<5;kind++) for (int seed=0;seed<2;seed++)
            {
                var cells=Valley.NatureShape(kind,seed);
                var pending=new HashSet<Vector3Int>();
                var supported=new HashSet<Vector3Int>();
                foreach (var cell in cells)
                {
                    var p=cell.offset;
                    Require(Abs(p.x)<=3 && Abs(p.z)<=3 && p.y>=1 && p.y<=7 &&
                        cell.block!=Block.Air && cell.block!=Block.Chest && pending.Add(p),"Unique bounded habitat cell "+kind+" "+p);
                    if (p.y==1) supported.Add(p);
                }
                foreach (var p in supported) pending.Remove(p);
                var directions=new[]{Vector3Int.up,Vector3Int.down,Vector3Int.left,Vector3Int.right,Vector3Int.forward,Vector3Int.back};
                bool progress=true;
                while (progress)
                {
                    progress=false;
                    var next=new List<Vector3Int>();
                    foreach (var p in pending)
                        foreach (var d in directions)
                            if (supported.Contains(p+d)) { next.Add(p); break; }
                    foreach (var p in next) { supported.Add(p); pending.Remove(p); progress=true; }
                }
                Require(cells.Length>0 && pending.Count==0,"Each formation is connected to its ground "+kind);
            }
        }

        static Valley CheckNatureWorld(int seed,out Vector3Int[] sites)
        {
            var land=new Valley(seed:seed);
            land.AddCaches(); land.AddExpeditions();
            var before=new Dictionary<long,Change>();
            foreach (var change in land.Changes()) before.Add(change.index,change);
            var oldChests=land.Chests;
            sites=land.AddNatureHabitats();
            var after=land.Changes();
            int[] counts=new int[5];
            int expected=before.Count;
            var positions=new HashSet<Vector3Int>();
            Require(sites.Length>0 && sites.Length<=5*Valley.HabitatLimit,"Reference seed has a bounded nonempty habitat set "+seed);
            foreach (var origin in sites)
            {
                int kind=land.Region(origin.x,origin.z);
                Require(kind>=0 && kind<5 && ++counts[kind]<=Valley.HabitatLimit,"Bounded regional population");
                var cells=Valley.NatureShape(kind,Valley.Hash(origin.x,origin.z));
                expected+=cells.Length;
                foreach (var cell in cells)
                {
                    var p=origin+cell.offset;
                    Require(positions.Add(p) && land.Get(p)==cell.block && !land.Natural(p),"Saved natural formation cell");
                }
            }
            Require(after.Length==expected && land.Chests.Length==oldChests.Length,"No historical edits replaced and no extra chests");
            foreach (var change in after)
                if (before.TryGetValue(change.index,out var old))
                {
                    Require(change.block==old.block && change.style==old.style,"Original edit preserved");
                    before.Remove(change.index);
                }
            Require(before.Count==0,"Every original edit retained");
            foreach (var chest in oldChests) Require(land.ChestAt(chest.position)==chest,"Original chest retained");
            var loaded=new Valley(after,land.Chests,seed);
            foreach (var origin in sites)
                foreach (var cell in Valley.NatureShape(land.Region(origin.x,origin.z),Valley.Hash(origin.x,origin.z)))
                    Require(loaded.Get(origin+cell.offset)==cell.block,"Saved edit reload");
            Require(loaded.Changes().Length==after.Length,"No generation on load");
            return land;
        }

        IEnumerator CheckNatureGame()
        {
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            try
            {
                CheckNatureShapes();
                var land=CheckNatureWorld(20261215,out var sites);
                var repeated=CheckNatureWorld(20261215,out var again);
                Require(sites.Length==again.Length,"Deterministic site count");
                for (int i=0;i<sites.Length;i++) Require(sites[i]==again[i],"Deterministic site position "+i);
                // The old classic world is still the active test world; use its natural meadow.
                Play(); natureWildlifeEnabled=true;
                for (int kind=0;kind<NatureAnimalNames.Length;kind++)
                {
                    var sample=BuildNatureAnimal(kind,0);
                    Require(sample.root && !sample.root.gameObject.activeSelf && sample.head && sample.tail && sample.feet.Length==4,"Complete inactive model "+kind);
                    Require(!NatureGroundBlock(kind,Block.Air) && !NatureGroundBlock(kind,Block.Magma) && !NatureGroundBlock(kind,Block.Planks),"Unsafe ground excluded "+kind);
                    Destroy(sample.root.gameObject);
                }
                Vector3 outdoor=player.State.feet;
                ResetNatureWildlife();
                for (int i=0;i<30;i++) StepNatureWildlife(outdoor,1+i*.7f,.08f);
                int visible=0;
                foreach (var animal in natureAnimals)
                {
                    if (animal==null || !animal.placed) continue;
                    visible++;
                    var p=animal.to;
                    Require(TryNatureGround(5,FloorToInt(p.x),FloorToInt(p.z),out var ground) && Abs(p.y-ground.y)<.05f,"Wildlife grounded on natural terrain");
                    Require(animal.root.gameObject.activeSelf && animal.feet.Length==4,"Active four-legged model");
                }
                Require(visible>0 && visible<=NatureWildlifeLimit,"Bounded visible wildlife in classic meadow");
                StepNatureWildlife(outdoor+Vector3.up*50,30,.08f);
                foreach (var animal in natureAnimals) Require(animal==null || !animal.placed,"High flight hides wildlife");
                natureWildlifeEnabled=false;
                StepNatureWildlife(outdoor,31,.08f);
                foreach (var animal in natureAnimals) Require(animal==null || !animal.placed,"Disable hides wildlife");
                ResetNatureWildlife();
                foreach (var animal in natureAnimals) Require(animal==null,"World reset clears pool");
                Require(land.Seed==repeated.Seed,"Reference seed retained");
                Debug.Log("VALCRAFT NATURE CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            finally { started=false; }
        }
    }
}
