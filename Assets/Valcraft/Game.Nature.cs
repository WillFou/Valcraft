using UnityEngine;
using Unity.Profiling;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        const int NatureWildlifeLimit=4;
        static readonly string[] NatureHabitatNames={"Jardins de cactus","Aiguilles volcaniques","Cristaux de glace","Champignons géants","Jardins de corail"};
        static readonly string[] NatureAnimalNames={"Fennec","Bouquetin","Renard polaire","Cerf enchanté","Tortue","Cerf"};
        sealed class NatureAnimal
        {
            public Transform root,head,tail;
            public Transform[] feet;
            public Vector3 from,to;
            public float move,phase;
            public bool placed;
        }
        readonly NatureAnimal[] natureAnimals=new NatureAnimal[NatureWildlifeLimit];
        int natureAnimalKind=-1,natureSurveyNumber;
        float nextNatureSurvey,natureAnimationTime;
        static readonly ProfilerMarker NatureSurveyMarker=new ProfilerMarker("Valcraft.Nature.Survey");
        Vector3 lastNaturePlayer;
        bool natureWildlifeEnabled=true;

        void HideNatureWildlife()
        {
            foreach (var animal in natureAnimals)
                if (animal!=null && animal.root)
                {
                    if (animal.root.gameObject.activeSelf) animal.root.gameObject.SetActive(false);
                    animal.placed=false;
                }
        }

        void ResetNatureWildlife()
        {
            for (int i=0;i<natureAnimals.Length;i++)
            {
                var animal=natureAnimals[i];
                if (animal!=null && animal.root)
                {
                    animal.root.gameObject.SetActive(false);
                    Destroy(animal.root.gameObject);
                }
                natureAnimals[i]=null;
            }
            natureAnimalKind=-1;
            nextNatureSurvey=0;
            natureSurveyNumber=0;
            natureAnimationTime=0;
            lastNaturePlayer=Vector3.zero;
        }

        NatureAnimal BuildNatureAnimal(int kind,int index)
        {
            bool fox=kind==0 || kind==2, turtle=kind==4;
            int coat=kind==0?0xd9a064:kind==1?0x9b8272:kind==2?0xf0f6ff:kind==3?0x815bab:kind==4?0x668743:0xa66c46;
            int trim=kind==2?0xa9bbc9:kind==3?0xdbc0ef:0xf0d6a5;
            var a=new NatureAnimal { phase=index*2.7f,feet=new Transform[4] };
            a.root=Part(transform,NatureAnimalNames[kind],Vector3.zero);
            a.root.gameObject.SetActive(false);
            float leg=turtle?.17f:fox?.30f:.53f, bodyY=leg+.23f;
            Cube(a.root,coat,0,bodyY,0,turtle?.61f:.43f,.36f,turtle?.80f:.76f);
            if (turtle)
            {
                Cube(a.root,0x44643d,0,bodyY+.20f,-.04f,.72f,.24f,.83f);
                Cube(a.root,0x92ad61,0,bodyY+.34f,-.04f,.48f,.07f,.53f);
            }
            else Cube(a.root,trim,0,bodyY-.12f,.10f,.32f,.16f,.45f);
            a.head=Part(a.root,"Tête",new Vector3(0,bodyY+(turtle?.02f:fox?.13f:.32f),.39f));
            if (!turtle && !fox) Cube(a.root,coat,0,bodyY+.18f,.27f,.25f,.40f,.25f);
            Cube(a.head,coat,0,0,.03f,turtle?.24f:.31f,.29f,.30f);
            Cube(a.head,trim,0,-.055f,.23f,.22f,.17f,.20f);
            Cube(a.head,0x302937,0,-.025f,.34f,.09f,.08f,.055f);
            for (int side=-1;side<=1;side+=2)
            {
                Cube(a.head,0x20242d,side*.157f,.04f,.13f,.04f,.065f,.07f);
                if (!turtle)
                {
                    Cube(a.head,coat,side*.11f,.22f,0,.105f,fox?.31f:.20f,.105f);
                    if (kind==1 || kind==3 || kind==5)
                    {
                        Cube(a.head,trim,side*.11f,.34f,-.055f,.07f,.30f,.075f);
                        if (kind!=1) Cube(a.head,trim,side*.20f,.44f,-.055f,.22f,.07f,.075f);
                    }
                }
            }
            a.tail=Part(a.root,"Queue",new Vector3(0,bodyY,-.38f));
            Cube(a.tail,coat,0,.04f,turtle?-.10f:-.22f,fox?.22f:.12f,fox?.19f:.12f,fox?.46f:.20f);
            if (fox) Cube(a.tail,trim,0,.04f,-.43f,.19f,.17f,.13f);
            for (int i=0;i<4;i++)
            {
                var foot=a.feet[i]=Part(a.root,"Patte",new Vector3((i%2==0?-1:1)*.16f,leg+.03f,i<2?.25f:-.25f));
                Cube(foot,coat,0,-leg*.47f,0,turtle?.17f:.11f,leg,.13f);
            }
            // Decorative, collision-free wildlife. Do not spend extra shadow draws on every limb.
            foreach (var renderer in a.root.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return a;
        }

        static bool NatureGroundBlock(int kind,Block block)
        {
            switch (kind)
            {
                case 0:return block==Block.Sand;
                case 1:return block==Block.Shale;
                case 2:return block==Block.Snow || block==Block.Polar;
                case 4:return block==Block.Sand || block==Block.Meadow;
                default:return block==Block.Meadow || block==Block.Soil;
            }
        }

        bool TryNatureGround(int kind,int x,int z,out Vector3 point)
        {
            point=default;
            if (!Valley.Inside(x,0,z) || valley.Region(x,z)!=(kind==5?-1:kind)) return false;
            int y=valley.GroundTop(x,z);
            if (y<=Valley.Sea || y>=Valley.Height-3) return false;
            var p=new Vector3Int(x,y,z);
            if (!valley.Natural(p) || !NatureGroundBlock(kind,valley.Get(p)) ||
                !valley.Natural(p+Vector3Int.up) || !valley.Natural(p+Vector3Int.up*2) ||
                valley.Get(p+Vector3Int.up)!=Block.Air || valley.Get(p+Vector3Int.up*2)!=Block.Air) return false;
            point=new Vector3(x+.5f,y+1.01f,z+.5f);
            return true;
        }

        void StepNatureWildlife(Vector3 position,float now,float dt)
        {
            if (!natureWildlifeEnabled || mode!=ScreenMode.Playing)
            {
                HideNatureWildlife(); nextNatureSurvey=0; return;
            }
            bool moved=(position-lastNaturePlayer).sqrMagnitude>30*30;
            if (moved) { HideNatureWildlife(); nextNatureSurvey=0; }
            lastNaturePlayer=position;
            if (now>=nextNatureSurvey)
            {
                using var marker=NatureSurveyMarker.Auto();
                nextNatureSurvey=now+.65f;
                natureSurveyNumber++;
                int px=FloorToInt(position.x),pz=FloorToInt(position.z);
                int top=valley.GroundTop(px,pz);
                // No spawning underground, on very high flights or outside the world.
                if (top<=Valley.Sea || position.y<top+.8f || position.y>top+12f)
                { HideNatureWildlife(); return; }
                int kind=valley.Region(px,pz);
                if (kind<0) kind=5;
                if (natureAnimalKind!=kind)
                {
                    ResetNatureWildlife(); natureAnimalKind=kind;
                    lastNaturePlayer=position; nextNatureSurvey=now+.65f;
                    for (int i=0;i<natureAnimals.Length;i++) natureAnimals[i]=BuildNatureAnimal(kind,i);
                }
                for (int i=0;i<natureAnimals.Length;i++)
                {
                    var animal=natureAnimals[i];
                    if (animal.placed)
                    {
                        var here=animal.to;
                        if ((here-position).sqrMagnitude>38*38 ||
                            !TryNatureGround(kind,FloorToInt(here.x),FloorToInt(here.z),out var ground) ||
                            Abs(ground.y-here.y)>.05f ||
                            !TryNatureGround(kind,FloorToInt(animal.from.x),FloorToInt(animal.from.z),out var source) ||
                            Abs(source.y-animal.from.y)>.05f)
                        { animal.placed=false; animal.root.gameObject.SetActive(false); }
                        else if (animal.move>=1 && (here-position).sqrMagnitude>5*5)
                        {
                            int direction=Valley.Hash(natureSurveyNumber+i*31,kind)%4;
                            var shift=Valley.Facing(direction);
                            if (TryNatureGround(kind,FloorToInt(here.x)+shift.x,FloorToInt(here.z)+shift.z,out var target) &&
                                Abs(target.y-here.y)<.05f && NatureSeparated(animal,target))
                            {
                                animal.from=here; animal.to=target; animal.move=0;
                                animal.root.rotation=Quaternion.LookRotation(target-here);
                            }
                        }
                    }
                    if (animal.placed) continue;
                    // At most eight candidates per animal per survey, all within the streamed vicinity.
                    for (int attempt=0;attempt<8;attempt++)
                    {
                        int salt=natureSurveyNumber*37+i*97+attempt;
                        int dx=Valley.Hash(valley.Seed,salt*2)%49-24,dz=Valley.Hash(valley.Seed,salt*2+1)%49-24;
                        if (dx*dx+dz*dz<9*9 || dx*dx+dz*dz>25*25) continue;
                        if (!TryNatureGround(kind,px+dx,pz+dz,out var point) ||
                            Abs(point.y-position.y)>7 || !NatureSeparated(animal,point)) continue;
                        animal.from=animal.to=point; animal.move=1; animal.placed=true;
                        animal.root.SetPositionAndRotation(point,Quaternion.Euler(0,Valley.Hash(px+dx,pz+dz)%360,0));
                        animal.root.gameObject.SetActive(true); break;
                    }
                }
            }
            // The camera may run at hundreds of FPS. Animation need not update every frame.
            natureAnimationTime+=dt;
            if (natureAnimationTime<1f/30f) return;
            dt=Min(natureAnimationTime,.12f);
            natureAnimationTime=0;
            foreach (var animal in natureAnimals)
            {
                if (animal==null || !animal.placed) continue;
                bool walk=animal.move<1;
                animal.move=Min(1,animal.move+dt*(natureAnimalKind==4?.55f:1.2f));
                animal.phase+=dt*(walk?10:2.5f);
                animal.root.position=Vector3.Lerp(animal.from,animal.to,animal.move);
                animal.head.localRotation=Quaternion.Euler(Sin(animal.phase)*7,Sin(animal.phase*.7f)*15,0);
                animal.tail.localRotation=Quaternion.Euler(0,Sin(animal.phase)*19,0);
                for (int i=0;i<animal.feet.Length;i++)
                    animal.feet[i].localRotation=Quaternion.Euler(walk?Sin(animal.phase)*(i==0||i==3?25:-25):0,0,0);
            }
        }

        bool NatureSeparated(NatureAnimal subject,Vector3 target)
        {
            foreach (var other in natureAnimals)
                if (other!=null && other!=subject && other.placed &&
                    ((other.to-target).sqrMagnitude<4 || (other.from-target).sqrMagnitude<4)) return false;
            return true;
        }
    }
}
