using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        static void CheckBuildingRules()
        {
            Require(BuildingPlans.Catalog.Length==19,"Six plans, seven habitats, three city and three honour plans");
            foreach (var plan in BuildingPlans.Catalog)
            {
                int total=0;
                foreach (int cost in plan.Costs) total+=cost;
                int halves=0;
                foreach (var c in plan.Cells) if ((c.style&Valley.Second)!=0) halves++;
                Require(total==plan.Cells.Length-halves,"Paired furniture cost "+plan.Name);
                for (int rotation=0;rotation<4;rotation++)
                {
                    var origin=new Vector3Int(20,80,40);
                    var bounds=PlanBounds(plan,origin,rotation);
                    var unique=new Dictionary<Vector3Int,PlanCell>();
                    foreach (var c in plan.Cells)
                    {
                        var position=plan.Position(origin,c.local,rotation);
                        Require(bounds.Contains((Vector3)position+Vector3.one*.5f) && unique.TryAdd(position,c),"Unique transformed cell "+plan.Name);
                    }
                    foreach (var c in plan.Cells)
                    {
                        if (c.block!=Block.Door && c.block!=Block.Bed) continue;
                        int style=plan.Style(c,rotation);
                        var offset=Valley.Offset(c.block,style);
                        if ((style&Valley.Second)!=0) offset=-offset;
                        Require(unique.TryGetValue(plan.Position(origin,c.local,rotation)+offset,out var mate) &&
                            mate.block==c.block && plan.Style(mate,rotation)==(style^Valley.Second),"Rotated paired furniture "+rotation);
                    }
                }
                var finite=new Workshop(new Progress(),true);
                Require(!finite.TryTakePlanMaterials(plan.Costs),"Insufficient materials rejected "+plan.Name);
                for (int id=1;id<plan.Costs.Length;id++) for (int n=0;n<plan.Costs[id];n++) finite.Collect((Block)id);
                Require(finite.HasPlanMaterials(plan.Costs) && finite.TryTakePlanMaterials(plan.Costs),"Exact material cost "+plan.Name);
                for (int id=1;id<plan.Costs.Length;id++) Require(finite.Count((Block)id)==0,"Finite stock debited");
                var creative=new Workshop(new Progress(),false);
                Require(creative.TryTakePlanMaterials(plan.Costs) && creative.TryTakePlanMaterials(plan.Costs),
                    "Creative plans available without collecting "+plan.Name);
                for (int id=1;id<plan.Costs.Length;id++)
                    Require(creative.Count((Block)id)==0,"Creative plan does not debit storage");
            }
            for (int facing=0;facing<4;facing++) for (int color=0;color<5;color++)
            {
                int style=facing|Valley.Second;
                int colored=BuildingPlans.WithFabric(style,color);
                Require(BuildingPlans.Fabric(colored)==color && (colored&7)==style,"Fabric preserves direction and paired half");
            }
        }
        void PrepareBuildingPlatform(BuildingPlan plan,Vector3Int origin,int rotation)
        {
            var bounds=PlanBounds(plan,origin,rotation);
            var min=Vector3Int.RoundToInt(bounds.min); var max=Vector3Int.RoundToInt(bounds.max)-Vector3Int.one;
            for (int x=min.x-4;x<=max.x+4;x++) for (int z=min.z-4;z<=max.z+4;z++)
                valley.Set(new Vector3Int(x,origin.y-1,z),Block.Shale);
            player.State.feet=(Vector3)origin+new Vector3(.5f,.01f,.5f)-(Vector3)BuildingPlans.Rotate(new Vector3Int(0,0,3),rotation);
            player.State.yaw=rotation*90; player.State.pitch=16;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
        }
        static bool SameStock(int[] a,int[] b)
        {
            if (a.Length!=b.Length) return false;
            for (int i=0;i<a.Length;i++) if (a[i]!=b[i]) return false;
            return true;
        }
        IEnumerator CheckBuildingGame()
        {
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            string path=null;
            try
            {
                CheckBuildingRules();
                var land=new Valley();
                var state=new Explorer(land,null,true).State;
                state.adventureMode=true;
                state.townPlans=7;
                state.lettersDone=state.objectsDone=state.petsDone=32767;
                Directory.CreateDirectory(DirectoryPath);
                path=Path.Combine(DirectoryPath,"aventure-building-check-"+Guid.NewGuid().ToString("N")+".json");
                var file=new LocalSave(path);
                Require(file.Write(state,land) && SwitchWorld(file,state,true,land),"Isolated construction test world");
                Play();
                var origins=new Vector3Int[BuildingPlans.Catalog.Length];
                Vector3Int bed=default,chair=default;
                int bedStyle=0,chairStyle=0;
                for (int i=0;i<BuildingPlans.Catalog.Length;i++)
                {
                    var plan=BuildingPlans.Catalog[i]; int rotation=i%4;
                    var origin=origins[i]=new Vector3Int(20+i*25,112,25);
                    PrepareBuildingPlatform(plan,origin,rotation);
                    SelectBuilding(i);
                    var bag=player.Workshop;
                    var before=(int[])player.State.stock.Clone();
                    int edits=valley.Changes().Length;
                    Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock) && edits==valley.Changes().Length,"No mutation without materials "+plan.Name);
                    for (int id=1;id<plan.Costs.Length;id++) for (int n=0;n<plan.Costs[id];n++) bag.Collect((Block)id);
                    before=(int[])player.State.stock.Clone();
                    if (i==0)
                    {
                        var ground=origin+Vector3Int.down;
                        valley.Set(ground,Block.Air);
                        Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock),"Missing support rejected before debit");
                        valley.Set(ground,Block.Shale);
                        valley.Set(origin,Block.Chest);
                        var chest=valley.ChestAt(origin); chest.stock[(int)Block.Diamond]=1;
                        Require(!BuildSelectedPlan(origin,rotation) && chest.stock[(int)Block.Diamond]==1 && SameStock(before,player.State.stock),"Existing treasure chest protected");
                        chest.stock[(int)Block.Diamond]=0; valley.Set(origin,Block.Air);
                        var plot=new Plot {ground=ground,crop=Block.Wheat}; plots.Add(plot);
                        Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock),"Crop model protected"); plots.Remove(plot);
                        var animal=new Animal {target=(Vector3)origin+Vector3.one*.5f}; animals.Add(animal);
                        Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock),"Animal destination protected"); animals.Remove(animal);
                        Vector3 feet=player.State.feet; player.State.feet=(Vector3)origin+Vector3.one*.5f;
                        Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock),"Player in footprint protected"); player.State.feet=feet;
                        OpenBuildingCatalog(); RenderPreview();
                        Require(mode==ScreenMode.Building,"Construction catalog opens");
                        Capture("Construction-Catalogue");
                        ClickMenu(new Vector2(mid,595));
                        Require(mode==ScreenMode.Playing && planPreview && !planLocked && planMesh.vertexCount>0,"Preview button enters uncommitted mode");
                        planOrigin=origin; planRotation=rotation; planError=BuildingError(plan,origin,rotation);
                        Require(planError==null,"Green preview at supported location");
                        terrain.Stream(player.State.feet,true);
                        Capture("Construction-Apercu");
                        LeaveBuildingPreview();
                        Require(!planPreview && SameStock(before,player.State.stock),"Cancel leaves stock unchanged");
                        OpenBuildingCatalog(); RenderPreview(); ClickMenu(new Vector2(mid,595));
                        planOrigin=origin; planRotation=rotation; planLocked=true;
                    }
                    Require(BuildSelectedPlan(origin,rotation),"Construct "+plan.Name);
                    Require(!planPreview && !planLocked,"Construction closes preview");
                    for (int id=1;id<plan.Costs.Length;id++) Require(bag.Count((Block)id)==before[id]-plan.Costs[id],"Exact world construction debit");
                    foreach (var c in plan.Cells)
                    {
                        var p=plan.Position(origin,c.local,rotation);
                        Require(valley.Get(p)==c.block && valley.Style(p)==(Valley.Furnishing(c.block)?plan.Style(c,rotation):0),"World geometry and orientation");
                    }
                    before=(int[])player.State.stock.Clone();
                    Require(!BuildSelectedPlan(origin,rotation) && SameStock(before,player.State.stock),"Repeated build cannot overwrite or consume");
                    if (i==0)
                    {
                        bed=plan.Position(origin,new Vector3Int(-1,1,3),rotation);
                        chair=plan.Position(origin,new Vector3Int(1,1,2),rotation);
                        var second=bed+Valley.Offset(Block.Bed,valley.Style(bed));
                        Require(CycleFabric(second) && CycleFabric(bed) && CycleFabric(chair),"Recolor from either bed half and chair");
                        bedStyle=valley.Style(bed); chairStyle=valley.Style(chair);
                        Require(BuildingPlans.Fabric(bedStyle)==2 && valley.Style(second)==(bedStyle|Valley.Second) && BuildingPlans.Fabric(chairStyle)==1,"Both bed halves match and chair has separate color");
                    }
                    // Views from a higher point outside the model show the floor plan and roof.
                    player.State.feet=(Vector3)origin+new Vector3(.5f,7,.5f)-(Vector3)BuildingPlans.Rotate(new Vector3Int(0,0,10),rotation);
                    player.State.yaw=rotation*90; player.State.pitch=25;
                    terrain.Stream(player.State.feet,true); eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                    Capture("Construction-Modele-"+(i+1));
                }
                dirty=true; SaveNow();
                var data=file.Load();
                Require(data!=null && SwitchWorld(file,data,true),"Ordinary save restores constructed world");
                Require(valley.Get(bed)==Block.Bed && valley.Style(bed)==bedStyle && valley.Style(chair)==chairStyle &&
                    valley.Style(bed+Valley.Offset(Block.Bed,bedStyle))==(bedStyle|Valley.Second),"Fabric style round-trip in existing save byte");
                for (int i=0;i<origins.Length;i++) foreach (var c in BuildingPlans.Catalog[i].Cells)
                    Require(valley.Get(BuildingPlans.Catalog[i].Position(origins[i],c.local,i%4))==c.block,"Built geometry persisted");
                Play(); hit=bed+Valley.Offset(Block.Bed,bedStyle);
                Require(Edit(true) && valley.Get(bed)==Block.Air && player.Workshop.Count(Block.Bed)==1,"Colored bed breaks as one object");
                Debug.Log("VALCRAFT BUILDING CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
            finally
            {
                started=false;
                if (path!=null) foreach (string suffix in new[]{"",".tmp",".bak"})
                    try { File.Delete(path+suffix); } catch (IOException ex) { Debug.LogWarning(ex); }
            }
        }
    }
}
