using UnityEngine;
using System.Collections.Generic;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        const float DayLength=Valley.TownDay.Seconds;
        float daylight;
        AudioSource breeze, birds, crickets;
        enum Soundscape { Wind, Nature, Quiet }
        Soundscape ambience;

        void CycleAmbience()
        {
            ambience=(Soundscape)(((int)ambience+1)%3);
            if (!testing)
            {
                PlayerPrefs.SetInt("ValcraftAmbience",(int)ambience);
                PlayerPrefs.Save();
            }
        }
        Transform basket, gondola;
        readonly Dictionary<int,Material> paints=new();
        List<Animal> animals=new();
        [System.Serializable]
        public sealed class Animal
        {
            [System.NonSerialized] public Transform body,head;
            [System.NonSerialized] public Transform[] legs;
            public Vector3 position;
            public bool cow,rabbit,friend,follow;
            public float cooldown,baby,breedCooldown;
            public int wildKind; // 0 = historic domestic animal, 1..6 = adopted wildlife
            public string Name => wildKind>0 && wildKind<=NatureAnimalNames.Length ? NatureAnimalNames[wildKind-1] :
                baby>0 ? (cow?"Veau":rabbit?"Lapereau":hen?"Poussin":"Agneau") : cow ? "Vache" : rabbit ? "Lapin" : hen ? "Poule" : "Mouton";
            public Block Food => rabbit ? Block.Carrot : Block.Wheat;
            public Vector3 home,target;
            public float rest,phase;
            public bool hen;
        }

        Transform Part(Transform parent,string label,Vector3 position)
        {
            var t=new GameObject(label).transform;
            t.SetParent(parent,false);
            t.localPosition=position;
            return t;
        }

        void Cube(Transform root,int color,float x,float y,float z,float w,float h,float depth,bool emissive=false)
        {
            if (assemblingFlyer)
            {
                RecordCube(root,color,x,y,z,w,h,depth,emissive);
                return;
            }
            var obj=GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(obj.GetComponent<Collider>());
            obj.transform.SetParent(root,false);
            obj.transform.localPosition=new Vector3(x,y,z);
            obj.transform.localScale=new Vector3(w,h,depth);
            bool scales=paintingBreed>=0 && !emissive && (color==Jade || color==LightJade) && Min(w,Min(h,depth))>=.20f;
            if (paintingBreed>=0) color=BreedColor(color,paintingBreed);
            if (!paints.TryGetValue(color,out var paint))
                paints[color]=paint=new Material(Resources.Load<Shader>("Creature")) { color=Palette.RGB(color) };
            var renderer=obj.GetComponent<Renderer>();
            renderer.sharedMaterial=paint;
            if (emissive || scales)
            {
                var properties=new MaterialPropertyBlock();
                if (emissive) properties.SetFloat("_ValCreatureEmission",1f);
                if (scales) properties.SetFloat("_ValCreatureDetail",1f);
                renderer.SetPropertyBlock(properties);
            }
        }

        void InitLife()
        {
            basket=Part(transform,"Montgolfière",Vector3.zero);
            basket.gameObject.SetActive(false);
            gondola=Part(basket,"Nacelle",Vector3.zero);
            for (int i=-1;i<=1;i+=2)
            {
                // Leave a viewing port through the front and floor, with a continuous timber frame.
                Cube(gondola,0x84452d,i*.655f,.49f,.82f,.35f,.8f,.08f);
                Cube(gondola,0x693829,i*.655f,.05f,0,.35f,.1f,1.65f);
                Cube(gondola,0xd3873d,i*.675f,.91f,.82f,.45f,.11f,.15f);
                Cube(gondola,0xf7b64a,i*.48f,.49f,.82f,.065f,.83f,.11f);
                Cube(gondola,0xd3873d,i*.48f,.1f,.15f,.065f,.08f,1.36f);
                Cube(gondola,0xb35e2f,i*.82f,.49f,0,.08f,.8f,1.6f);
                Cube(gondola,0xf7b64a,i*.82f,.91f,0,.15f,.11f,1.6f);
                for (int j=-1;j<=1;j+=2)
                    Cube(basket,0x996039,i*.8f,2.1f,j*.8f,.045f,2.6f,.045f);
            }
            Cube(gondola,0x693829,0,.05f,-.67f,.96f,.1f,.31f);
            Cube(gondola,0xd3873d,0,.1f,-.52f,.96f,.08f,.065f);
            Cube(gondola,0x84452d,0,.49f,-.82f,1.7f,.8f,.08f);
            Cube(gondola,0xd3873d,0,.91f,-.82f,1.8f,.11f,.15f);
            Cube(basket,0xffbc41,0,3.35f,0,1.75f,.24f,1.75f);
            int[] stripes={0xd53547,0xffdf96,0x169c99,0xffdf96,0xd53547};
            for (int row=0;row<7;row++)
            {
                float width=5.1f-Abs(row-3)*Abs(row-3)*.33f;
                for (int j=-2;j<=2;j++)
                    Cube(basket,stripes[j+2],j*width/5,3.8f+row*.72f,0,width/5,.72f,width*(1-.09f*j*j));
            }
            if (!testing) ambience=(Soundscape)Clamp(PlayerPrefs.GetInt("ValcraftAmbience",0),0,2);
            breeze=Ambience(0);
            birds=Ambience(1);
            crickets=Ambience(2);
            ResetLife();
        }

        // Soft filtered wind and short, enveloped calls. No audio files required.
        AudioSource Ambience(int kind)
        {
            const int rate=22050;
            var samples=new float[rate*18];
            var random=new System.Random(135+kind);
            float noise=0;
            for (int i=0;i<samples.Length;i++)
            {
                float t=i/(float)rate;
                if (kind==0)
                {
                    noise=Lerp(noise,(float)random.NextDouble()*2-1,.04f);
                    samples[i]=noise*(.45f+.21f*Sin(t*1.7f)+.13f*Sin(t*.7f));
                }
                else
                {
                    float period=kind==1 ? 4.3f : 1.8f;
                    float beat=t%period, u=beat%(kind==1 ? .23f : .115f);
                    float duration=kind==1 ? .17f : .065f;
                    if (beat< (kind==1 ? .67f : .45f) && u<duration)
                    {
                        float hz=kind==1 ? 1500+220*Sin(Floor(t/period)*5)+1700*u : 3380;
                        samples[i]=.11f*Sin(2*PI*u*hz)*Pow(Sin(PI*u/duration),2);
                    }
                }
                samples[i]*=Clamp01(Min(t,18-t)*4);
            }
            var source=eye.gameObject.AddComponent<AudioSource>();
            source.clip=AudioClip.Create("Ambiance "+kind,samples.Length,1,rate,false);
            source.clip.SetData(samples,0);
            source.loop=true;
            source.volume=0;
            source.Play();
            return source;
        }

        void ResetLife()
        {
            ResetOcean();
            ResetMachines();
            Wildlife(-1);
            ResetNatureWildlife();
            ResetRouteActors();
            destination=0;
            lastRegion=-1;
            ClearResidents();
            ResetKingdom();
            ResetDragon();
            foreach (var a in animals) Destroy(a.body.gameObject);
            FarmData.plots ??= new List<Plot>();
            FarmData.herd ??= new List<Animal>();
            ResetPlots();
            animals=FarmData.herd;
            if (FarmData.started)
            {
                foreach (var a in animals)
                {
                    BuildAnimal(a);
                    a.body.position=a.position;
                }
                Sky();
                return;
            }
            FarmData.started=true;
            foreach (var offset in new[]{new Vector2Int(4,6),new Vector2Int(-3,6),new Vector2Int(-8,0),
                new Vector2Int(8,3),new Vector2Int(0,-8),new Vector2Int(-5,-5)})
            for (int i=0;i<4;i++)
            {
                var a=new Animal { hen=i==1,cow=i==2,rabbit=i==3,phase=animals.Count*2.7f };
                if (!FindMeadow(valley.StartCell+offset,a)) continue;
                BuildAnimal(a);
                animals.Add(a);
            }
            Sky();
        }

        bool FindMeadow(Vector2Int site,Animal a)
        {
            for (int k=0;k<100;k++)
            {
                int x=site.x+k%10-4,z=site.y+k/10-4;
                if (k==0) { x=site.x; z=site.y; }
                if (!Valley.Inside(x,0,z)) continue;
                int y=valley.GroundTop(x,z);
                var p=new Vector3(x+.5f,y+1,z+.5f);
                if (y<=Valley.Sea || (a.wildKind>0 ? !FarmGround(a,p) : valley.Get(x,y,z)!=Block.Meadow) ||
                    animals.Exists(other=>other!=a && (other.home-p).sqrMagnitude<4)) continue;
                a.position=a.home=a.target=p;
                return true;
            }
            return false;
        }

        void BuildAnimal(Animal a)
        {
            if (a.wildKind>0 && a.wildKind<=NatureAnimalNames.Length)
            {
                var wild=BuildNatureAnimal(a.wildKind-1,0);
                a.body=wild.root; a.head=wild.head; a.legs=wild.feet;
                a.body.position=a.home; a.body.gameObject.SetActive(true);
                return;
            }
            bool hen=a.hen;
            var b=a.body=Part(transform,a.Name,a.home);
            b.localRotation=Quaternion.Euler(0,200+a.phase*17,0);
            var head=a.head=Part(b,"Tête",new Vector3(0,hen?.64f:.92f,hen?.22f:.48f));
            b.localScale=FarmAnimalScale(a);
            if (a.rabbit) { Rabbit(a); return; }
            int wool=hen ? 0xffe7ac : 0xfff9ea;
            if (hen)
            {
                Cube(b,wool,0,.38f,0,.43f,.39f,.55f);
                Cube(b,0xf2bc73,0,.53f,-.3f,.33f,.25f,.18f);
                Cube(head,wool,0,0,0,.32f,.37f,.32f);
                Cube(head,0xe64239,0,.23f,0,.105f,.13f,.23f);
                Cube(head,0xe64239,0,-.16f,.16f,.12f,.15f,.09f);
                Cube(head,0xffa520,0,-.04f,.22f,.19f,.095f,.14f);
            }
            else
            {
                if (a.cow)
                {
                    for (int s=-1;s<=1;s+=2)
                    {
                        Cube(b,0x52383a,s*.398f,.74f,.18f,.035f,.43f,.36f);
                        Cube(b,0x52383a,s*.398f,.91f,-.27f,.035f,.31f,.29f);
                        Cube(head,0xf5c778,s*.23f,.38f,0,.09f,.18f,.1f);
                    }
                    Cube(b,0xf19d99,0,.36f,-.15f,.4f,.19f,.4f);
                }
                Cube(b,wool,0,.72f,0,.79f,.69f,1.03f);
                Cube(b,0xf3ebd8,0,.81f,-.54f,.25f,.25f,.18f);
                Cube(head,0x503b42,0,-.07f,0,.51f,.47f,.44f);
                Cube(head,wool,0,.2f,0,.61f,.22f,.53f);
                Cube(head,0xba7f74,0,-.19f,.24f,.28f,.15f,.11f);
            }
            for (int s=-1;s<=1;s+=2)
            {
                if (hen) Cube(b,0xe9a456,s*.225f,.39f,0,.08f,.24f,.36f);
                else Cube(head,0x755356,s*.32f,.04f,0,.2f,.14f,.19f);
                float eyeSize=hen?.055f:.084f;
                Cube(head,hen ? 0x201c2b : 0xffffff,s*(hen?.107f:.145f),.03f,hen?.16f:.22f,eyeSize,eyeSize,.025f);
                if (!hen) Cube(head,0x201c2b,s*.134f,.02f,.237f,.05f,.06f,.02f);
            }
            a.legs=new Transform[hen?2:4];
            for (int i=0;i<a.legs.Length;i++)
            {
                var leg=a.legs[i]=Part(b,"Patte",new Vector3((i%2*2-1)*(hen?.12f:.23f),hen?.22f:.42f,hen?0:i<2?.31f:-.31f));
                if (hen) Cube(leg,0xe68c23,0,-.11f,0,.055f,.22f,.06f);
                else Cube(leg,0x544048,0,-.21f,0,.17f,.42f,.17f);
            }
        }

        bool ClearGround(Vector3 p)
        {
            var c=Vector3Int.FloorToInt(p);
            var baseBlock=valley.Get(c+Vector3Int.down);
            return valley.Passage(c) && valley.Passage(c+Vector3Int.up) &&
                (baseBlock==Block.Meadow || baseBlock==Block.Soil || baseBlock==Block.Planks || baseBlock==Block.Parquet);
        }

        void AdvanceLife(float dt)
        {
            player.State.elapsed=Repeat(player.State.elapsed+dt,DayLength);
            Sky();
            GrowPlots(dt);
            foreach (var a in animals)
            {
                a.cooldown=Max(0,a.cooldown-dt);
                a.breedCooldown=Max(0,a.breedCooldown-dt);
                if (a.baby>0)
                {
                    a.baby=Max(0,a.baby-dt);
                    a.body.localScale=FarmAnimalScale(a);
                }
                Vector3 p=a.body.position;
                if (FarmGround(a,p) && !a.body.gameObject.activeSelf) a.body.gameObject.SetActive(true);
                if (!FarmGround(a,p) && (p==a.target || !FarmGround(a,a.target)))
                {
                    var site=new Vector2Int((int)a.home.x,(int)a.home.z);
                    bool found = FindMeadow(site, a);
                    a.body.gameObject.SetActive(found);
                    if (found) a.body.position=a.home;
                    continue;
                }
                bool following=Following(a);
                if (p==a.target && ((a.rest-=dt)<=0 || following))
                {
                    ChooseStep(a,following);
                    a.rest=Random.Range(.3f,2.1f);
                }
                if (!FarmGround(a,a.target)) a.target=new Vector3(Floor(p.x)+.5f,p.y,Floor(p.z)+.5f);
                bool walk=p!=a.target;
                if (walk)
                {
                    a.body.rotation=Quaternion.RotateTowards(a.body.rotation,Quaternion.LookRotation(a.target-p),dt*360);
                    a.body.position=Vector3.MoveTowards(p,a.target,dt*(following?4.8f:a.hen||a.rabbit?1.1f:.79f));
                }
                a.position=a.body.position;
                a.phase+=dt*(walk?11:3);
                a.head.localRotation=Quaternion.Euler(walk?0:Max(0,Sin(a.phase))*34,Sin(a.phase*.6f)*12,0);
                for (int i=0;i<a.legs.Length;i++)
                    a.legs[i].localRotation=Quaternion.Euler(walk?Sin(a.phase)*(i==0||i==3?24:-24):0,0,0);
            }
        }

        void Sky()
        {
            float angle=(player.State.elapsed/DayLength+.09f)*PI*2;
            Vector3 sun=new Vector3(-Cos(angle)*.8f,Sin(angle),Cos(angle)*.6f);
            daylight=SmoothStep(0,1,(sun.y+.24f)/.51f);
            Shader.SetGlobalVector("_ValSun",sun);
            Shader.SetGlobalVector("_ValLight",new Vector4(Lerp(.31f,1,daylight),Lerp(.42f,1,daylight),Lerp(.66f,1,daylight),daylight));
            RenderSettings.sun.transform.rotation=Quaternion.LookRotation(sun.y<0 ? sun : -sun);
        }

        void SyncBasket(bool playing)
        {
            basket.gameObject.SetActive(playing && player.State.balloon);
            if (basket.gameObject.activeSelf)
                basket.SetPositionAndRotation(player.State.feet,Quaternion.Euler(0,player.State.yaw,0));
        }

        void SyncLife()
        {
            bool playing=mode==ScreenMode.Playing;
            if (!testing) StepNatureWildlife(player.State.feet,Time.unscaledTime,Min(Time.unscaledDeltaTime,.08f));
            SyncBasket(playing);
            bool calls=playing && ambience==Soundscape.Nature;
            breeze.volume=playing && ambience!=Soundscape.Quiet ? (player.State.balloon || player.State.riding ? .36f : .16f) : 0;
            birds.volume=calls ? daylight*.17f : 0;
            crickets.volume=calls ? (1-daylight)*.12f : 0;
        }
    }
}
