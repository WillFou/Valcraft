using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        readonly Texture2D[] toolIcons=new Texture2D[(int)Tool.Bucket+1];
        readonly List<Vector3Int> workArea=new List<Vector3Int>(27);
        Vector3Int? measureStart;
        Material guideMaterial;
        Mesh guideMesh;
        static readonly Vector3 GuideSize=Vector3.one*1.012f;
        bool zoom;
        Tool Equipped => player.State.equipped;

        void Equip(Tool tool)
        {
            if (tool!=Tool.None && !player.Workshop.Owns(tool)) return;
            player.State.equipped=tool;
            measureStart=null;
            zoom=false;
            eye.fieldOfView=72;
            dirty=true;
            selectionTime=Time.time;
            toastUntil=0;
        }

        string ToolHint()
        {
            var state=player.State;
            switch (Equipped)
            {
                case Tool.Balloon: return state.balloon ? "Ranger le ballon" : "Déployer le ballon";
                case Tool.Hoe: return "Semer • "+Palette.Names[(int)Seed]+"   /   G pour changer";
                case Tool.Scope: return zoom ? "Revenir à la vue normale" : "Zoomer";
                case Tool.Anchor: return "Marquer  •  Maj + clic droit pour revenir";
                case Tool.Tape: return measureStart.HasValue ? "Mesurer jusqu’ici" : "Choisir le premier bloc";
                case Tool.Compass:
                    Vector3Int p=Vector3Int.FloorToInt(state.feet);
                    return $"Départ à {RoundToInt(Vector3.Distance(state.feet,valley.Spawn))} m    •    {p.x}, {p.y}, {p.z}";
                default: return Workshop.ForTool(Equipped).Effect;
            }
        }

        void UseTool(bool shift)
        {
            var state=player.State;
            Block contact=targeting ? valley.Get(hit) : Block.Air;
            switch (Equipped)
            {
                case Tool.None: return;
                case Tool.Hoe: case Tool.Water: case Tool.Bucket:
                    FarmTool(); return;
                case Tool.Balloon:
                    state.riding=state.flying=false;
                    state.balloon=!state.balloon;
                    dirty=true;
                    break;
                case Tool.Scope:
                    zoom=!zoom;
                    eye.fieldOfView=zoom ? 20 : 72;
                    break;
                case Tool.Compass:
                    Vector3 delta=valley.Spawn-state.feet;
                    if (delta.x*delta.x+delta.z*delta.z<.25f) { Notify("Au point de départ"); return; }
                    state.yaw=Atan2(delta.x,delta.z)*Rad2Deg;
                    state.pitch=0;
                    eye.transform.rotation=player.Rotation;
                    Notify("Direction du départ");
                    break;
                case Tool.Tape:
                    if (!targeting) { Notify("Vise un bloc"); return; }
                    if (measureStart.HasValue)
                    {
                        var span=hit-measureStart.Value;
                        Notify($"{span.magnitude:0.0} m   •   {Abs(span.x)} × {Abs(span.y)} × {Abs(span.z)}");
                        measureStart=null;
                    }
                    else { measureStart=hit; Notify("Premier bloc marqué"); }
                    break;
                case Tool.Anchor:
                    if (shift)
                    {
                        if (!state.hasAnchor) { Notify("Marque d’abord ta position"); return; }
                        if (!player.ReturnToAnchor()) { Notify("Retour bloqué par une construction"); return; }
                        eye.transform.position=player.Eyes;
                        Notify("Retour à la balise");
                    }
                    else
                    {
                        state.anchor=state.feet;
                        state.hasAnchor=true;
                        Notify("Position mémorisée");
                    }
                    dirty=true;
                    SaveNow();
                    break;
                default:
                    if (!targeting) { Notify("Vise un bloc"); return; }
                    if (!ApplyArea()) return;
                    break;
            }
            strike=1;
            speaker.pitch=Equipped==Tool.Pick ? .78f : 1.1f;
            speaker.PlayOneShot(Equipped<=Tool.Shears ? ImpactSound(contact) : Equipped<=Tool.Brush ? set : tap);
        }

        static bool Harvestable(Tool tool,Block b)
        {
            switch (tool)
            {
                case Tool.Pick: return Valley.Ore(b) || b==Block.Shale || b==Block.Sunstone || b==Block.Ice || b==Block.Polar || b==Block.Brick;
                case Tool.Spade: return b==Block.Soil || b==Block.Meadow || b==Block.Sand || b==Block.Snow;
                case Tool.Saw: return b==Block.Cedar;
                case Tool.Shears: return b==Block.Pine || b==Block.Blossom;
                default: return false;
            }
        }

        // All cells are decided before any edit. Work in the plane of the face the player hit.
        void PlanArea() => PlanArea(Equipped,player.Selected,hit,adjacent,eye.transform.forward);

        // A guest sends only a tool and a target. The host builds the complete
        // shape using its own raycast, terrain, and protected cells.
        void PlanArea(Tool tool,Block material,Vector3Int hit,Vector3Int adjacent,Vector3 direction)
        {
            workArea.Clear();
            // Keep protected cells in the preview so AreaError rejects the whole stroke before payment.
            bool IncludePlacement(Vector3Int p) => player.CanPlace(p) || valley.InSettlement(p);
            if (tool>=Tool.Mallet && (Valley.Furnishing(material) || tool==Tool.Brush && Valley.Furnishing(valley.Get(hit)))) return;
            if (tool>=Tool.Mallet && (material>Block.Wool && material<=Block.OpenGate || tool==Tool.Brush && valley.Get(hit)==Block.OpenGate)) return;
            Vector3Int normal=adjacent-hit;
            Vector3Int across=normal.x==0 ? Vector3Int.right : Vector3Int.forward;
            Vector3Int along=normal.y==0 ? Vector3Int.up : Vector3Int.forward;
            if (normal.y!=0 && Abs(direction.x)>Abs(direction.z))
                (across,along)=(along,across);
            if (tool<=Tool.Shears && !Harvestable(tool,valley.Get(hit))) return;
            if (tool==Tool.Saw)
            {
                for (int y=hit.y;y>0 && valley.Get(hit.x,y,hit.z)==Block.Cedar;y--)
                    workArea.Add(new Vector3Int(hit.x,y,hit.z));
                for (int y=hit.y+1;y<Valley.Height && valley.Get(hit.x,y,hit.z)==Block.Cedar;y++)
                    workArea.Add(new Vector3Int(hit.x,y,hit.z));
                return;
            }
            if (tool==Tool.Plumb)
            {
                for (int i=0;i<5;i++)
                {
                    var p=adjacent+Vector3Int.up*i;
                    if (!IncludePlacement(p)) break;
                    workArea.Add(p);
                }
                return;
            }
            if (tool==Tool.Mallet)
            {
                for (int i=-2;i<=2;i++)
                    if (IncludePlacement(adjacent+across*i)) workArea.Add(adjacent+across*i);
                return;
            }
            for (int a=-1;a<=1;a++)
            for (int b=-1;b<=1;b++)
            {
                var cell=hit+across*a+along*b;
                if (tool==Tool.Trowel)
                {
                    if (IncludePlacement(cell+normal)) workArea.Add(cell+normal);
                }
                else if (tool==Tool.Brush)
                {
                    if (cell.y>0 && valley.Get(cell)==valley.Get(hit) && valley.Get(cell)!=material &&
                        valley.Get(cell+normal)==Block.Air) workArea.Add(cell);
                }
                else
                {
                    int radius=tool==Tool.Shears ? 1 : 0;
                    for (int c=-radius;c<=radius;c++)
                    {
                        var p=cell+normal*c;
                        if (p.y>0 && Harvestable(tool,valley.Get(p))) workArea.Add(p);
                    }
                }
            }
        }

        void LateUpdate()
        {
            MoveClouds();
            if (lanOptions!=null)
            {
                terrain.Stream(player.State.feet);
                if (!Coop)
                {
                    SyncBasket(lanReady && !lanPaused && mode==ScreenMode.Playing);
                    if (lanReady && !lanPaused) DrawGuide();
                }
                UpdateGraphicsAtmosphere();
                return;
            }
            if (!testing)
            {
                bool title=mode==ScreenMode.Title || mode==ScreenMode.Library || mode==ScreenMode.Create || (mode==ScreenMode.Controls || mode==ScreenMode.Graphics) && previous==ScreenMode.Title;
                terrain.Stream(title?eye.transform.position:player.State.feet);
                UpdateLandingPreload();
            }
            SyncLife();
            UpdateGraphicsAtmosphere();
            if (testing) return;
            if (mode!=ScreenMode.Playing || miningTargetFrame!=Time.frameCount) mining.Cancel();
            if (mode==ScreenMode.Playing)
                breakVisuals.Draw(eye,hit,adjacent-hit,mining.Progress,Min(Time.deltaTime,.05f));
            DrawGuide();
        }

        void DrawGuide()
        {
            if (mode==ScreenMode.Playing && planPreview) { DrawBuildingGuide(); return; }
            if (mining.Hits>0 && !mining.Area) return;
            if (Input.GetMouseButton(0) || mode!=ScreenMode.Playing || !targeting || Equipped==Tool.None || Equipped>Tool.Brush) return;
            PlanArea();
            if (workArea.Count==0) return;
            guideMaterial.color=AreaError()!=null ? Coral : Equipped<=Tool.Shears ? Gold : Mint;
            var settings=new RenderParams(guideMaterial) { camera=eye,
                shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows=false };
            foreach (var p in workArea)
            {
                var matrix=Matrix4x4.TRS((Vector3)p+Vector3.one*.5f,Quaternion.identity,GuideSize);
                Graphics.RenderMesh(settings,guideMesh,0,matrix);
            }
        }

        string AreaError()
        {
            foreach (var cell in workArea) if (valley.IsLocked(cell)) return "Site protégé";
            bool harvesting=Equipped<=Tool.Shears;
            if (workArea.Count==0)
                return harvesting ? "Matériau incompatible" : "Aucun emplacement libre";
            var bag=player.Workshop;
            var material=player.Selected;
            if (!harvesting && !bag.Unlimited(material) && bag.Count(material)<workArea.Count)
                return $"Il faut {workArea.Count} blocs pour cette forme";
            if (Equipped==Tool.Brush)
                foreach (var p in workArea)
                    if (!valley.CanRemove(p)) return "Vide le coffre avant de le remplacer";
            if (Equipped==Tool.Brush && !bag.CanCollect(valley.Get(hit),workArea.Count))
                return "Réserve pleine";
            if (harvesting)
            {
                System.Span<int> counts=stackalloc int[Explorer.Slots+1];
                counts.Clear();
                foreach (var p in workArea)
                {
                    Block block=valley.Get(p);
                    if (!bag.CanCollect(block,++counts[(int)block])) return "Réserve pleine";
                }
            }
            return null;
        }

        bool ApplyArea()
        {
            PlanArea();
            string error=AreaError();
            if (error!=null) { Notify(error); return false; }
            bool harvesting=Equipped<=Tool.Shears;
            var bag=player.Workshop;
            var material=player.Selected;

            var min=workArea[0]; var max=min;
            foreach (var p in workArea)
            {
                if (!harvesting) bag.TakeForPlacement(material);
                if (harvesting || Equipped==Tool.Brush) bag.Collect(valley.Get(p));
                if (harvesting && !testing) breakVisuals.Burst(p,adjacent-hit,valley.Get(p),workArea.Count>12?3:7);
                valley.Set(p,harvesting ? Block.Air : material);
                min=Vector3Int.Min(min,p); max=Vector3Int.Max(max,p);
            }
            if (harvesting || Equipped==Tool.Brush) QuestJournal.Record(player.State,QuestEvent.Harvest,workArea.Count);
            if (!harvesting) QuestJournal.Record(player.State,QuestEvent.Place,workArea.Count);
            terrain.Refresh(min,max);
            player.CheckSelection();
            dirty=true;
            string verb=harvesting ? "récoltés" : Equipped==Tool.Brush ? "remplacés" : "posés";
            Notify(workArea.Count==1 ? "1 bloc modifié" : $"{workArea.Count} blocs {verb}");
            return true;
        }
    }
}
