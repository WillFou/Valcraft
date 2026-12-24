using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        NatureAnimal aimedWild;
        const int AdoptedLimit=8;
        static Block WildFood(int kind) => kind==0 || kind==2 ? Block.Apple : kind==4 ? Block.Carrot : Block.Wheat;
        static Vector3 FarmAnimalScale(Animal a) => (a.cow ? new Vector3(1.13f,1.18f,1.16f) : Vector3.one)*Lerp(1,.55f,Clamp01(a.baby/90));
        bool FarmGround(Animal a,Vector3 position)
        {
            if (ClearGround(position)) return true;
            if (a.wildKind<=0 || a.wildKind>6) return false;
            var p=Vector3Int.FloorToInt(position);
            return p.y>Valley.Sea && Valley.Inside(p.x,p.y+1,p.z) && valley.Passage(p) && valley.Passage(p+Vector3Int.up) &&
                NatureGroundBlock(a.wildKind-1,valley.Get(p+Vector3Int.down));
        }
        void WaterNearby()
        {
            if (Equipped!=Tool.Water) { Notify("Équipe l’arrosoir (E)"); return; }
            int count=0;
            foreach (var p in plots)
                if (!p.watered && p.crop!=Block.Egg && p.Stage<3 && ((Vector3)p.ground+Vector3.one*.5f-player.State.feet).sqrMagnitude<=9)
                { p.watered=true; DrawPlot(p); count++; }
            Notify(count+" culture(s) arrosée(s)");
        }
        bool Fertilize(Plot plot)
        {
            if (plot==null || !plots.Contains(plot) || plot.fertile || plot.crop==Block.Egg) { Notify("Culture non fertilisable"); return false; }
            if (!player.Workshop.TakeForPlacement(Block.Wheat)) { Notify("Il faut un blé pour fertiliser"); return false; }
            plot.fertile=true; DrawPlot(plot); player.CheckSelection(); dirty=true;
            Notify("Culture fertile • 5 produits par récolte"); return true;
        }
        static bool SameFarmSpecies(Animal a,Animal b) => a.wildKind==0 && b.wildKind==0 && a.hen==b.hen && a.cow==b.cow && a.rabbit==b.rabbit;
        bool BreedFarmAnimals(Animal first)
        {
            if (first==null || !animals.Contains(first) || first.wildKind!=0 || !first.friend || first.baby>0 || first.breedCooldown>0 || !first.body || !first.body.gameObject.activeSelf || animals.Count>=60)
            { Notify("Deux animaux adultes amis et de la place sont nécessaires"); return false; }
            var partner=animals.Find(a=>a!=first && SameFarmSpecies(first,a) && a.friend && a.baby<=0 && a.breedCooldown<=0 && a.body && a.body.gameObject.activeSelf && (a.body.position-first.body.position).sqrMagnitude<=16);
            if (partner==null) { Notify("Approche deux amis de la même espèce"); return false; }
            Vector3 spot=Vector3.zero; bool found=false;
            var baseCell=Vector3Int.FloorToInt(first.body.position);
            for (int x=-2;x<=2 && !found;x++) for (int z=-2;z<=2 && !found;z++)
            {
                var p=(Vector3)(baseCell+new Vector3Int(x,0,z))+new Vector3(.5f,0,.5f);
                if (!ClearGround(p) || (p-player.State.feet).sqrMagnitude<2.25f || animals.Exists(a=>a.body && ((a.body.position-p).sqrMagnitude<1.4f || (a.target-p).sqrMagnitude<1.4f)) || plots.Exists(plot=>plot.ground+Vector3Int.up==Vector3Int.FloorToInt(p))) continue;
                spot=p; found=true;
            }
            if (!found) { Notify("Libère de la place pour le petit"); return false; }
            var costs=new int[Explorer.Slots+1]; costs[(int)first.Food]=2;
            if (!player.Workshop.TryTakePlanMaterials(costs)) { Notify("Il faut deux aliments : "+Palette.Names[(int)first.Food]); return false; }
            var baby=new Animal { cow=first.cow,hen=first.hen,rabbit=first.rabbit,friend=true,baby=90,home=spot,target=spot,position=spot,breedCooldown=120 };
            first.breedCooldown=partner.breedCooldown=120;
            animals.Add(baby); BuildAnimal(baby); player.CheckSelection(); dirty=true;
            Notify("Un nouveau petit est né !"); return true;
        }
        bool AdoptWildlife()
        {
            var wild=aimedWild; int kind=natureAnimalKind;
            if (kind<0 || kind>=NatureAnimalNames.Length || wild==null || !wild.placed || !wild.root || !wild.root.gameObject.activeSelf ||
                (wild.root.position-player.State.feet).sqrMagnitude>36 || animals.Count>=60 || animals.FindAll(a=>a.wildKind>0).Count>=AdoptedLimit)
            { Notify("Adoption impossible ou refuge complet"); return false; }
            var spot=wild.root.position;
            var animal=new Animal { wildKind=kind+1,friend=true,follow=false,home=spot,target=spot,position=spot };
            if (!FarmGround(animal,spot) || animals.Exists(a=>a.body && (a.body.position-spot).sqrMagnitude<1.4f)) { Notify("L’animal doit être sur un sol stable et libre"); return false; }
            if (!player.Workshop.TakeForPlacement(WildFood(kind))) { Notify("Offre : "+Palette.Names[(int)WildFood(kind)]); return false; }
            wild.placed=false; wild.root.gameObject.SetActive(false); aimedWild=null;
            animals.Add(animal); BuildAnimal(animal); player.CheckSelection(); dirty=true;
            Notify(animal.Name+" rejoint ton refuge ! V pour suivre"); return true;
        }
    }
}
