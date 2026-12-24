using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        int planIndex,planRotation;
        bool planPreview,planLocked;
        Vector3Int? planOrigin;
        string planError;
        Mesh planMesh;
        Material planMaterial;
        bool PlanLearned=>planIndex>=BuildingPlans.FirstHonour?TownHonours.GuildPlan(player.State,planIndex):
            planIndex<BuildingPlans.FirstTown || TownMarket.Learned(player.State,planIndex-BuildingPlans.FirstTown);
        BuildingPlan SelectedPlan => BuildingPlans.Catalog[planIndex];

        void OpenBuildingCatalog()
        {
            if (player.State.riding || player.State.balloon) { Notify("Descends de ta monture pour construire"); return; }
            CancelBuildingPreview();
            mode=ScreenMode.Building;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }
        void BuildingMenuInput()
        {
            if (Input.GetKeyDown(KeyCode.O) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.RightArrow)) SelectBuilding(planIndex<6?6:planIndex<13?13:0);
            if (Input.GetKeyDown(KeyCode.LeftArrow)) SelectBuilding(planIndex<6?13:planIndex<13?0:6);
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void SelectBuilding(int index)
        {
            if ((uint)index<BuildingPlans.Catalog.Length) planIndex=index;
        }
        void StartBuildingPreview()
        {
            if (!PlanLearned || mode!=ScreenMode.Building || player.State.riding || player.State.balloon) return;
            planRotation=RoundToInt(player.State.yaw/90f)&3;
            planOrigin=null; planLocked=false; planPreview=true;
            planError="Vise le dessus d’un bloc sur un terrain plat";
            MakePlanMesh(SelectedPlan);
            Play();
            focusBox.SetActive(false);
        }
        void CancelBuildingPreview()
        {
            planPreview=planLocked=false;
            planOrigin=null; planError=null;
        }
        void LeaveBuildingPreview()
        {
            CancelBuildingPreview();
            waitForRelease=true;
            nextPlacement=Time.time+.2f;
        }

        static Bounds PlanBounds(BuildingPlan plan,Vector3Int origin,int rotation)
        {
            var a=plan.Position(origin,new Vector3Int(-plan.Width/2,0,0),rotation);
            var b=plan.Position(origin,new Vector3Int(plan.Width/2,plan.Height-1,plan.Depth-1),rotation);
            Vector3 min=Vector3Int.Min(a,b),max=(Vector3)Vector3Int.Max(a,b)+Vector3.one;
            return new Bounds((min+max)*.5f,max-min);
        }
        static bool PlanTouches(Bounds bounds,Transform model,float size)
        {
            return model && model.gameObject.activeInHierarchy && bounds.Intersects(new Bounds(model.position,Vector3.one*size));
        }
        string BuildingError(BuildingPlan plan,Vector3Int origin,int rotation)
        {
            if (player.State.riding || player.State.balloon) return "Descends de ta monture";
            if (((Vector3)origin+Vector3.one*.5f-player.Eyes).sqrMagnitude>8.5f*8.5f) return "Rapproche-toi du repère";
            var bounds=PlanBounds(plan,origin,rotation);
            var min=Vector3Int.RoundToInt(bounds.min);
            var max=Vector3Int.RoundToInt(bounds.max)-Vector3Int.one;
            if (min.y<=0 || !Valley.Inside(min.x,min.y,min.z) || !Valley.Inside(max.x,max.y,max.z)) return "Hors des limites du monde";
            if (bounds.Intersects(new Bounds(player.State.feet+Vector3.up*(Explorer.Tall*.5f),new Vector3(Explorer.Radius*2,Explorer.Tall,Explorer.Radius*2))))
                return "Recule : tu es dans le chantier";
            for (int x=min.x;x<=max.x;x++) for (int z=min.z;z<=max.z;z++)
            {
                if (valley.InSettlement(new Vector3Int(x,min.y,z))) return TownProtection;
                if (min.y<Valley.Sea && valley.WaterAt(new Vector3(x,min.y,z))) return "Choisis un terrain hors de l’eau";
                if (!BuildingPlans.Support(valley.Get(x,min.y-1,z))) return "Il faut un sol plat et solide";
                // Also preserve empty rooms/doorways: never enclose an existing building, chest or crop.
                for (int y=min.y;y<=max.y;y++) if (valley.Get(x,y,z)!=Block.Air) return "Un bloc occupe le chantier";
            }
            foreach (var plot in plots)
            {
                var cell=plot.ground+Vector3Int.up;
                if (cell.x>=min.x && cell.x<=max.x && cell.y>=min.y && cell.y<=max.y && cell.z>=min.z && cell.z<=max.z)
                    return "Un potager occupe le chantier";
            }
            foreach (var a in animals)
                if (PlanTouches(bounds,a.body,1.3f) || bounds.Intersects(new Bounds(a.target,Vector3.one))) return "Un animal est dans le chantier";
            if (PlanTouches(bounds,wyrm,3f) || PlanTouches(bounds,nest,2f)) return "Un dragon ou un œuf est dans le chantier";
            foreach (var r in residents)
                if (r!=null && (PlanTouches(bounds,r.body,3f) || PlanTouches(bounds,r.egg,1.5f))) return "Un dragon est dans le chantier";
            if (guardians!=null) foreach (var guardian in guardians)
                if (PlanTouches(bounds,guardian,3f)) return "Laisse de la place au sanctuaire";
            foreach (var c in plan.Cells)
            {
                var p=plan.Position(origin,c.local,rotation);
                if (!player.CanPlace(p) || !valley.CanRemove(p)) return "Un bloc ne peut pas être posé";
            }
            if (!player.Workshop.HasPlanMaterials(plan.Costs)) return "Matériaux manquants • O pour la liste";
            return null;
        }
        bool BuildSelectedPlan(Vector3Int origin,int rotation)
        {
            if (!PlanLearned) return false;
            var plan=SelectedPlan;
            string error=BuildingError(plan,origin,rotation);
            if (error!=null) { planError=error; Notify(error); return false; }
            // Single synchronous command: the full world/stock preflight precedes any debit or write.
            if (!player.Workshop.TryTakePlanMaterials(plan.Costs)) { planError="Matériaux manquants"; return false; }
            foreach (var c in plan.Cells) valley.Set(plan.Position(origin,c.local,rotation),c.block,plan.Style(c,rotation));
            var bounds=PlanBounds(plan,origin,rotation);
            QuestJournal.Record(player.State,QuestEvent.Plan);
            dirty=true;
            player.CheckSelection();
            LeaveBuildingPreview();
            terrain.Refresh(Vector3Int.RoundToInt(bounds.min),Vector3Int.RoundToInt(bounds.max)-Vector3Int.one);
            SaveNow();
            speaker.pitch=1.1f; speaker.PlayOneShot(set,.9f);
            Notify(planIndex>=BuildingPlans.FirstHome && planIndex<BuildingPlans.FirstTown ?
                "Habitat construit !   •   Clic droit sur le nid pour installer un dragon." : plan.Name+" construit !");
            return true;
        }
        static readonly string[] FabricNames={"Rouge","Or","Vert","Bleu","Prune"};
        bool CycleFabric(Vector3Int p)
        {
            var block=valley.Get(p);
            if ((block==Block.Bed || block==Block.Chair || block==Block.Pavers) && RefuseTownEdit(p)) return true;
            if (block==Block.Pavers && Adoptions.Unlocked(player.State) && !valley.IsLocked(p))
            {
                int current=valley.Style(p);
                int tone=!Valley.Prism(current) ? 0 : current-Valley.PrismStart+1;
                valley.Set(p,block,tone==7 ? 0 : Valley.PrismStart+tone);
                terrain.Refresh(p);
                dirty=true;
                Notify(tone==7 ? "Pavés taillés" : "Pavés d’aurore   •   "+Races[Dragon.FirstRescue+tone]);
                return true;
            }
            if (block!=Block.Bed && block!=Block.Chair) return false;
            int style=valley.Style(p);
            if (block==Block.Bed && (style&Valley.Second)!=0) p-=Valley.Offset(block,style);
            style=valley.Style(p);
            if (valley.Get(p)!=block || (style&Valley.Second)!=0) return false;
            var offset=Valley.Offset(block,style);
            if (offset!=Vector3Int.zero && (RefuseTownEdit(p) || RefuseTownEdit(p+offset))) return true;
            if (offset!=Vector3Int.zero && (valley.Get(p+offset)!=block || valley.Style(p+offset)!=(style|Valley.Second))) return false;
            int color=(BuildingPlans.Fabric(style)+1)%FabricNames.Length;
            int next=BuildingPlans.WithFabric(style,color);
            valley.Set(p,block,next);
            if (offset!=Vector3Int.zero) valley.Set(p+offset,block,next|Valley.Second);
            dirty=true;
            terrain.Refresh(Vector3Int.Min(p,p+offset),Vector3Int.Max(p,p+offset));
            Notify("Tissu : "+FabricNames[color]);
            return true;
        }
        void BuildingInput()
        {
            focusBox.SetActive(false);
            if (!planLocked)
            {
                planOrigin=player.Cast(player.Eyes,eye.transform.forward,out var surface,out var air) && air==surface+Vector3Int.up
                    ? (Vector3Int?)air : null;
            }
            if (Input.GetKeyDown(KeyCode.N)) planRotation=(planRotation+1)&3;
            if (Input.GetMouseButtonDown(0) && !waitForRelease)
            {
                if (planLocked) { planLocked=false; planOrigin=null; }
                else { LeaveBuildingPreview(); Notify("Plan annulé"); return; }
                waitForRelease=true;
            }
            planError=planOrigin.HasValue ? BuildingError(SelectedPlan,planOrigin.Value,planRotation) : "Vise le dessus d’un bloc sur un terrain plat";
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1)) waitForRelease=false;
            if (!waitForRelease && Input.GetMouseButtonDown(1) && !planLocked)
            {
                if (planOrigin.HasValue && planError==null) { planLocked=true; waitForRelease=true; }
                else Notify(planError ?? "Choisis un emplacement");
            }
            else if (planLocked && planOrigin.HasValue && !waitForRelease &&
                (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter)))
                BuildSelectedPlan(planOrigin.Value,planRotation);
        }

        // The entire ghost is one mesh: only outward cell faces, with UVs for a translucent edge guide.
        void MakePlanMesh(BuildingPlan plan)
        {
            if (!planMesh) planMesh=new Mesh { name="Plan de construction" }; else planMesh.Clear();
            if (!planMaterial) planMaterial=new Material(Resources.Load<Shader>("PlanGuide"));
            var occupied=new HashSet<Vector3Int>();
            foreach (var c in plan.Cells) occupied.Add(c.local);
            var vertices=new List<Vector3>(); var uv=new List<Vector2>(); var indices=new List<int>();
            var normals=new[]{Vector3Int.right,Vector3Int.left,Vector3Int.up,Vector3Int.down,Vector3Int.forward,Vector3Int.back};
            foreach (var c in plan.Cells) foreach (var n in normals)
            {
                if (occupied.Contains(c.local+n)) continue;
                Vector3 normal=n;
                Vector3 u=n.x==0 ? Vector3.right : Vector3.forward;
                Vector3 v=n.y==0 ? Vector3.up : Vector3.forward;
                if (Vector3.Dot(Vector3.Cross(u,v),normal)<0) u=-u;
                Vector3 center=(Vector3)c.local+normal*.504f;
                u*=.5f; v*=.5f;
                int start=vertices.Count;
                vertices.Add(center-u-v); vertices.Add(center+u-v); vertices.Add(center+u+v); vertices.Add(center-u+v);
                uv.Add(Vector2.zero); uv.Add(Vector2.right); uv.Add(Vector2.one); uv.Add(Vector2.up);
                indices.Add(start); indices.Add(start+1); indices.Add(start+2); indices.Add(start); indices.Add(start+2); indices.Add(start+3);
            }
            planMesh.SetVertices(vertices); planMesh.SetUVs(0,uv); planMesh.SetTriangles(indices,0); planMesh.RecalculateBounds();
        }
        void DrawBuildingGuide()
        {
            if (!planPreview || !planOrigin.HasValue || !planMesh || !planMaterial) return;
            planMaterial.color=planError!=null ? Coral : planLocked ? Gold : Mint;
            var settings=new RenderParams(planMaterial) { camera=eye,
                shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off, receiveShadows=false };
            Graphics.RenderMesh(settings,planMesh,0,Matrix4x4.TRS((Vector3)planOrigin.Value+Vector3.one*.5f,
                Quaternion.Euler(0,planRotation*90f,0),Vector3.one));
        }
        void ReleaseBuilding()
        {
            if (planMesh) Destroy(planMesh);
            if (planMaterial) Destroy(planMaterial);
        }
        void DrawBuildingCatalog()
        {
            var plan=SelectedPlan; var bag=player.Workshop;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(mid-366,97,8,Gold);
            Text(mid-342,96,"PLANS DE CONSTRUCTION",25,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+242,77,136,39),"Retour [O]",MenuAction.Play);
            Box(mid-376,130,752,2,RGB(0x35546a));
            bool town=planIndex>=BuildingPlans.FirstTown;
            bool homes=!town && planIndex>=BuildingPlans.FirstHome;
            for (int n=0;n<3;n++)
            {
                var tab=new Rect(mid-376+n*104,142,99,36);
                CraftButton(tab,n==0?"Bâtiments":n==1?"Habitats":"Cités",MenuAction.PlanGroup,true,(town?2:homes?1:0)==n);
                buttons[buttons.Count-1]=(tab,MenuAction.PlanGroup,n==0?0:n==1?BuildingPlans.FirstHome:BuildingPlans.FirstTown);
            }
            int first=town?BuildingPlans.FirstTown:homes?BuildingPlans.FirstHome:0;
            int end=town?BuildingPlans.Catalog.Length:homes?BuildingPlans.FirstTown:BuildingPlans.FirstHome;
            for(int i=first;i<end;i++)
            {
                var model=BuildingPlans.Catalog[i]; float y=190+(i-first)*(homes?53:61);
                CraftButton(new Rect(mid-376,y,304,homes?44:49),model.Name,MenuAction.BuildingSelect,true,i==planIndex);
                var button=buttons[buttons.Count-1]; buttons[buttons.Count-1]=(button.bounds,button.action,i);
            }
            float left=mid-52,right=mid+376;
            Frame(left,168,428,395,RGB(0x0e2234));
            Text(left+14,189,plan.Description,16,Gold,TextAnchor.MiddleLeft);
            Text(left+14,213,$"{plan.Width} × {plan.Depth} × {plan.Height} blocs   •   Emprise au sol",15,Soft,TextAnchor.MiddleLeft);
            Text(left+14,239,"MATÉRIAUX",16,Mint,TextAnchor.MiddleLeft);
            Text(right-14,239,"DANS LE SAC / BESOIN",13,Soft,TextAnchor.MiddleRight);
            int row=0;
            for (int id=1;id<plan.Costs.Length;id++) if (plan.Costs[id]>0)
            {
                var block=(Block)id; int count=plan.Costs[id]; bool free=bag.Unlimited(block);
                float y=263+row++*24;
                overlay.Rectangle(new Rect(left+14,y-10,20,20),icons[id-1],Color.white);
                Text(left+42,y,Names[id],15,Cream,TextAnchor.MiddleLeft);
                Text(right-14,y,free?$"Illimité / {count}":$"{bag.Count(block)} / {count}",15,free || bag.Count(block)>=count ? Mint : Coral,TextAnchor.MiddleRight);
            }
            bool enough=bag.HasPlanMaterials(plan.Costs);
            CraftButton(new Rect(mid-376,574,752,43),PlanLearned?"PRÉVISUALISER EN 3D":planIndex>=BuildingPlans.FirstHonour?"70 de réputation à "+Valley.TownNames[planIndex-16]:"Plan à apprendre au marché de "+Valley.TownNames[planIndex-13],MenuAction.BuildingPreview,PlanLearned,true);
            Text(mid,638,!PlanLearned?"Carte [M] puis Cités [C] ou Réputation [P].":enough?"Vise un sol plat • aucun bloc existant ne sera remplacé":"Tu peux voir le plan, mais il manque des matériaux. Atelier [E]",16,enough?Soft:Coral);
        }
        void DrawBuildingHud()
        {
            if (shortcutsHidden)
            {
                DrawReticle();
                HudLine(SelectedPlan.Name+"   •   "+(planRotation*90)+"°   [N]   •   Échap pour annuler",28);
                HudLine(planError ?? (Time.time<toastUntil ? toast : planLocked ?
                    "Entrée pour construire   •   Clic gauche pour déplacer" : "Clic droit pour fixer le plan"),664);
                return;
            }
            Frame(mid-320,24,640,94,Glass);
            Text(mid,43,SelectedPlan.Name+"  •  "+(planLocked?"REPÈRE FIXÉ":"PRÉVISUALISATION"),20,Gold);
            Text(mid,72,planError ?? (planLocked?"Emplacement valide • Entrée pour construire":"Emplacement valide • Clic droit pour fixer"),17,planError!=null?Coral:Mint);
            Text(mid,99,"Rotation [N] : "+(planRotation*90)+"°   •   Catalogue [O]",15,Cream);
            Box(mid-9,359,18,2,Color.white); Box(mid-1,351,2,18,Color.white);
            if (Time.time<toastUntil) Banner(145,toast);
            Banner(662,planLocked?"Entrée : construire  •  Clic gauche : déplacer  •  Échap : annuler":"Clic droit : fixer le plan  •  Échap : annuler");
        }
    }
}
