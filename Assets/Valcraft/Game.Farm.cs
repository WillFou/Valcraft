using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Valcraft
{
    [System.Serializable]
    public sealed class Farm
    {
        public bool started;
        public int seed;
        public List<Game.Animal> herd=new();
        public List<Plot> plots=new();
    }

    [System.Serializable]
    public sealed class Plot
    {
        public Vector3Int ground;
        public Block crop;
        public float age;
        public bool watered,mature,fertile; // additive, old plots retain the original behavior
        public float Duration => crop==Block.Apple ? 90 : crop==Block.Egg ? 25 : 45;
        public int Stage => Min(3,(int)(3*age/Duration));
        [System.NonSerialized] public Transform model;
    }

    public sealed partial class Game
    {
        Farm FarmData => player.State.farm ??= new Farm();
        Block Seed => (Block)((int)Block.Wheat+FarmData.seed);
        List<Plot> plots=new();
        Plot aimedPlot;
        Animal aimedPet;
        static readonly Vector3[] Directions={ Vector3.left,Vector3.right,Vector3.forward,Vector3.back };

        void ResetPlots()
        {
            aimedPet=null;
            aimedPlot=null;
            aimedWild=null;
            foreach (var p in plots) if (p.model) { p.model.gameObject.SetActive(false); Destroy(p.model.gameObject); }
            plots=FarmData.plots;
            foreach (var p in plots) DrawPlot(p);
        }

        void Rabbit(Animal a)
        {
            var b=a.body;
            var h=a.head;
            h.localPosition=new Vector3(0,.47f,.24f);
            Cube(b,0xcf9162,0,.29f,0,.44f,.38f,.57f);
            Cube(b,0xfff2d9,0,.33f,-.32f,.2f,.19f,.17f);
            Cube(h,0xe8b07e,0,0,0,.41f,.36f,.35f);
            Cube(h,0xf07884,0,-.055f,.19f,.085f,.06f,.045f);
            foreach (int s in new[]{-1,1})
            {
                Cube(h,0xd78e58,.12f*s,.32f,0,.125f,.42f,.11f);
                Cube(h,0xffb7ac,.12f*s,.33f,.056f,.062f,.29f,.02f);
                Cube(h,0x231e32,.13f*s,.04f,.18f,.06f,.085f,.03f);
            }
            a.legs=new Transform[4];
            for (int i=0;i<4;i++)
            {
                var leg=a.legs[i]=Part(b,"Patte",new Vector3(i%2==0?.14f:-.14f,.17f,i<2?.18f:-.19f));
                Cube(leg,0xffe6c1,0,-.08f,0,.13f,.16f,.19f);
            }
        }

        bool Following(Animal a) => a.follow || a.rabbit && Equipped==Tool.None &&
            player.Selected==Block.Carrot && player.Workshop.Available(Block.Carrot) &&
            (a.body.position-player.State.feet).sqrMagnitude<100;

        void ChooseStep(Animal a,bool follow)
        {
            var p=a.body.position;
            float best=(p-player.State.feet).sqrMagnitude;
            if (follow && best<2.1f) return;
            int first=Random.Range(0,4);
            for (int i=0;i<4;i++)
            {
                var next=p+Directions[(first+i)%4];
                if (!FarmGround(a,next))
                {
                    if (!follow) continue;
                    if (FarmGround(a,next+Vector3.up) && valley.Get(Vector3Int.FloorToInt(p)+Vector3Int.up*2)==Block.Air)
                        next+=Vector3.up;
                    else if (FarmGround(a,next-Vector3.up) && valley.Get(Vector3Int.FloorToInt(next)+Vector3Int.up)==Block.Air)
                        next-=Vector3.up;
                    else continue;
                }
                if (animals.Exists(other=>other!=a && (other.target-next).sqrMagnitude<.9f) ||
                    plots.Exists(patch=>patch.ground+Vector3Int.up==Vector3Int.FloorToInt(next))) continue;
                if (!follow)
                {
                    if ((next-a.home).sqrMagnitude<36) { a.target=next; return; }
                    continue;
                }
                float distance=(next-player.State.feet).sqrMagnitude;
                if (distance>=best || distance<.5f) continue;
                best=distance;
                a.target=a.home=next;
            }
        }

        void DrawPlot(Plot p)
        {
            if (p.model) { p.model.gameObject.SetActive(false); Destroy(p.model.gameObject); }
            var root=p.model=Part(transform,Palette.Names[(int)p.crop],(Vector3)p.ground+new Vector3(.5f,1,.5f));
            int stage=p.Stage;
            if (p.fertile) for (int i=-1;i<=1;i++) Cube(root,0xe5cc77,i*.28f,.09f,-.35f,.08f,.035f,.08f);
            Cube(root,p.watered?0x50342b:0x82422b,0,.035f,0,.96f,.07f,.96f);
            for (int i=-1;i<=1;i++) Cube(root,p.watered?0x705048:0xa86239,i*.29f,.08f,0,.21f,.045f,.91f);
            if (p.crop==Block.Egg)
            {
                Cube(root,0xe9a63c,0,.14f,0,.65f,.14f,.62f);
                Cube(root,0xfff2da,0,.3f,0,.26f,.31f,.26f);
                Cube(root,0xfff6df,0,.47f,0,.19f,.08f,.19f);
                return;
            }
            if (p.crop==Block.Apple)
            {
                int size=p.mature ? 3 : stage;
                float h=.45f+size*.48f;
                Cube(root,0x80492e,0,h/2,0,.21f,h,.21f);
                float w=.52f+size*.3f;
                Cube(root,0x3c9451,0,h,0,w,w*.65f,w);
                Cube(root,0x71bf47,0,h+w*.41f,0,w*.66f,w*.28f,w*.66f);
                if (stage==3)
                    for (int s=-1;s<=1;s+=2)
                    {
                        Cube(root,0xff3531,.3f*s,h-.16f,.7f*s,.27f,.27f,.23f);
                        Cube(root,0xd82734,.7f*s,h+.13f,-.29f*s,.23f,.27f,.27f);
                    }
                return;
            }
            for (int i=-1;i<=1;i++)
            for (int j=-1;j<=1;j++)
            {
                float x=i*.29f,z=j*.29f;
                float height=.19f+.16f*stage+.035f*(i+j);
                Cube(root,stage==3 && p.crop==Block.Wheat ? 0xf2bc34 : 0x579b30,x,height/2+.1f,z,.055f,height,.055f);
                Cube(root,stage==3 && p.crop==Block.Wheat ? 0xffdc58 : 0x86d745,x,height+.06f,z,.18f,.12f,.09f);
                if (stage==3 && p.crop!=Block.Wheat)
                    Cube(root,p.crop==Block.Tomato ? 0xff3426 : 0xff8325,x,p.crop==Block.Tomato?.5f:.2f,z,.2f,.23f,.2f);
            }
        }

        bool Soil(Vector3Int c) => valley.Get(c)==Block.Meadow || valley.Get(c)==Block.Soil;

        void GrowPlots(float dt)
        {
            for (int i=plots.Count-1;i>=0;i--)
            {
                var p=plots[i];
                if (!Soil(p.ground) || valley.Get(p.ground+Vector3Int.up)!=Block.Air)
                {
                    Destroy(p.model.gameObject);
                    plots.RemoveAt(i);
                    continue;
                }
                int old=p.Stage;
                p.age=Min(p.Duration,p.age+dt*(p.watered?2:1));
                if (p.crop==Block.Egg && p.Stage==3)
                {
                    if (animals.Count>=60) continue;
                    Vector3 pos=(Vector3)p.ground+new Vector3(.5f,1,.5f);
                    var chick=new Animal {position=pos,home=pos,target=pos,hen=true,baby=90};
                    animals.Add(chick);
                    BuildAnimal(chick);
                    Destroy(p.model.gameObject);
                    plots.RemoveAt(i);
                    Notify("Un poussin vient de naître !");
                }
                else if (old!=p.Stage) DrawPlot(p);
            }
        }

        void TargetFarm()
        {
            aimedPet=null;
            aimedPlot=null;
            var ray=new Ray(player.Eyes,eye.transform.forward);
            float reach=5;
            if (targeting && new Bounds((Vector3)hit+Vector3.one*.5f,Vector3.one).IntersectRay(ray,out float wall))
                reach=Min(reach,wall+.02f);
            foreach (var p in plots)
            {
                float h=p.crop==Block.Apple ? .8f+(p.mature?3:p.Stage)*.6f : .45f+p.Stage*.14f;
                var center=(Vector3)p.ground+new Vector3(.5f,1+h/2,.5f);
                if (new Bounds(center,new Vector3(.96f,h,.96f)).IntersectRay(ray,out float t) && t<=reach)
                { reach=t; aimedPlot=p; }
            }
            foreach (var a in animals)
            {
                if (!a.body.gameObject.activeSelf) continue;
                float h=a.baby>0?.55f:a.hen||a.rabbit?.95f:a.cow?1.6f:1.26f;
                var bounds=new Bounds(a.body.position+Vector3.up*h*.5f,new Vector3(h*.87f,h,h*.87f));
                if (bounds.IntersectRay(ray,out float t) && t<reach)
                { reach=t; aimedPet=a; aimedPlot=null; }
            }
            aimedWild=null;
            if (aimedPet==null && aimedPlot==null)
                foreach (var wild in natureAnimals)
                    if (wild!=null && wild.placed && wild.root && wild.root.gameObject.activeSelf &&
                        new Bounds(wild.root.position+Vector3.up*.65f,new Vector3(.9f,1.3f,1.2f)).IntersectRay(ray,out float distance) && distance<reach)
                    { reach=distance; aimedWild=wild; }
            TargetDragon(ray,reach);
        }

        string FarmHint()
        {
            if (aimedPet!=null)
            {
                var a=aimedPet;
                if (a.baby>0) return a.Name;
                if (a.wildKind>0) return a.Name+" • V pour suivre / rester";
                string action=!a.friend ? (a.rabbit?"Clic droit • Donner une carotte":"Clic droit • Donner du blé") :
                    a.hen && a.cooldown<=0 ? "Prendre un œuf" :
                    a.cow && a.cooldown<=0 && Equipped!=Tool.Bucket ? "Équipe le seau" :
                    !a.hen && !a.cow && !a.rabbit && a.cooldown<=0 && Equipped!=Tool.Shears ? "Équipe les cisailles" :
                    a.cooldown>0 ? $"Prêt dans {CeilToInt(a.cooldown)} s" : a.rabbit ? "Ami" : a.cow ? "Traire" : "Tondre";
                return a.Name+" • "+action+(a.friend ? (a.follow?" • V rester":" • V suivre")+" • F6 reproduction":"");
            }
            if (aimedPlot!=null)
            {
                var p=aimedPlot;
                return Palette.Names[(int)p.crop]+" • "+(p.Stage==3 ? "Clic droit pour récolter" :
                    FloorToInt(100*p.age/p.Duration)+" %"+(p.watered?" • Arrosé":""))+(p.crop==Block.Egg?"":p.fertile?" • Fertile":" • F6 fertiliser");
            }
            if (aimedWild!=null && natureAnimalKind>=0) return NatureAnimalNames[natureAnimalKind]+" • F9 adopter ("+Palette.Names[(int)WildFood(natureAnimalKind)]+")";
            if (targeting && (valley.Get(hit)==Block.Gate || valley.Get(hit)==Block.OpenGate)) return "Portillon • Clic droit";
            return null;
        }

        void FarmTool()
        {
            if (Equipped!=Tool.Hoe) { Notify(Equipped==Tool.Water?"Vise une pousse":"Vise une vache"); return; }
            Plant(Seed);
        }

        void Plant(Block crop)
        {
            if (targeting && RefuseTownEdit(hit)) return;
            if (!targeting || valley.IsLocked(hit) || !Soil(hit) || adjacent!=hit+Vector3Int.up || valley.Get(adjacent)!=Block.Air ||
                plots.Exists(p=>p.ground==hit)) { Notify("Vise le dessus d’un bloc de prairie ou de terre"); return; }
            if (crop==Block.Apple && (hit.y+3>=Valley.Height || valley.Get(hit+Vector3Int.up*2)!=Block.Air || valley.Get(hit+Vector3Int.up*3)!=Block.Air))
            { Notify("Laisse de la place au pommier"); return; }
            if (crop==Block.Egg)
            {
                if (animals.Count+plots.FindAll(p=>p.crop==Block.Egg).Count>=60) { Notify("Poulailler complet"); return; }
                if (!player.Workshop.TakeForPlacement(crop)) return;
                player.CheckSelection();
            }
            var plot=new Plot {ground=hit,crop=crop};
            plots.Add(plot);
            DrawPlot(plot);
            Notify(crop==Block.Egg?"Un poussin dans 25 secondes !":"Planté • "+Palette.Names[(int)crop]);
        }

        bool Give(Block product,int amount)
        {
            var bag=player.Workshop;
            if (!bag.CanCollect(product,amount)) { Notify("Sac plein"); return false; }
            for (int i=0;i<amount;i++) bag.Collect(product);
            player.CheckSelection();
            Notify(Adventure ? "+"+amount+"  "+Palette.Names[(int)product] : Palette.Names[(int)product]+"   •   Illimité");
            return true;
        }

        void Tend(Plot p)
        {
            if (p.crop==Block.Egg) { Notify("Le poussin grandit dans son œuf"); return; }
            if (p.Stage==3)
            {
                if (!Give(p.crop,p.fertile?5:3)) return;
                if (p.crop==Block.Apple || p.crop==Block.Tomato && p.fertile) { p.age=p.crop==Block.Apple?60:15; p.mature=true; p.watered=false; DrawPlot(p); }
                else { Destroy(p.model.gameObject); plots.Remove(p); }
            }
            else if (Equipped==Tool.Water)
            {
                p.watered=true; DrawPlot(p); Notify("Croissance deux fois plus rapide !");
            }
            else Notify("Laisse pousser ou utilise l’arrosoir");
        }

        void PetAction(Animal a)
        {
            if (a.baby>0) { Notify("Le petit grandit"); return; }
            if (a.wildKind>0) { ToggleFollow(a); return; }
            if (!a.friend)
            {
                Block food=a.Food;
                if (!a.rabbit && !player.Workshop.Available(food))
                    food=player.Workshop.Available(Block.Tomato) ? Block.Tomato : Block.Apple;
                if (!player.Workshop.TakeForPlacement(food))
                { Notify("Récolte d’abord • "+Palette.Names[(int)a.Food]); return; }
                player.CheckSelection();
                a.friend=a.follow=true;
                a.cooldown=a.hen?15:0;
                Notify("Nouvel ami ! V pour lui dire de rester");
                return;
            }
            if (a.rabbit) { ToggleFollow(a); return; }
            if (a.cooldown>0) { Notify("Reviens dans quelques secondes"); return; }
            if (!a.hen && Equipped!=(a.cow?Tool.Bucket:Tool.Shears))
            { Notify(a.cow?"Équipe le seau":"Équipe les cisailles"); return; }
            if (Give(a.hen?Block.Egg:a.cow?Block.Milk:Block.Wool,a.hen||a.cow?1:3)) a.cooldown=30;
        }

        void ToggleFollow(Animal a)
        {
            if (!a.friend) { Notify("Nourris cet animal pour devenir son ami"); return; }
            a.follow=!a.follow;
            a.home=a.target;
            Notify(a.follow?"Il te suit !":"Il reste dans les environs");
        }

        bool FarmClick(bool shift)
        {
            if (shift) return false;
            if (aimedPet!=null) PetAction(aimedPet);
            else if (aimedPlot!=null) Tend(aimedPlot);
            else if (targeting && (valley.Get(hit)==Block.Gate || valley.Get(hit)==Block.OpenGate))
            {
                bool close=valley.Get(hit)==Block.OpenGate;
                var gate=new Bounds((Vector3)hit+Vector3.one*.5f,Vector3.one);
                if (close && (gate.Intersects(new Bounds(player.State.feet+Vector3.up*.9f,new Vector3(.6f,1.8f,.6f))) ||
                    animals.Exists(a=>gate.Contains(a.body.position) || gate.Contains(a.target))))
                { Notify("Le passage est occupé"); return true; }
                if (!valley.TogglePassage(hit)) { Notify("Passage bloqué"); return true; }
                terrain.Refresh(hit);
            }
            else if (targeting && valley.Get(hit)>=Block.Door) return false;
            else if (Equipped==Tool.None && player.Selected==Block.Egg) Plant(Block.Egg);
            else return false;
            return true;
        }
    }
}
