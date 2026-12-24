using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    internal enum Occupation { Trader, Baker, Smith, Fisher, Grower, Innkeeper, Guard, Leader, Child, Dog, Cat }
    internal enum Activity { Sleeping, Outbound, Working, Patrol, Playing, Returning }

    internal struct StreetPose
    {
        public Vector3 point;
        public float yaw,walk,speed;
        public Activity task;
        public bool Visible=>task!=Activity.Sleeping;
    }

    internal sealed class Citizen
    {
        public int number,town,house;
        public string name,job;
        public Occupation role;
        public bool Pet=>role==Occupation.Cat || role==Occupation.Dog;
        public Vector3Int[] commute,route;
        public float facing;
        public bool OnDuty=>role==Occupation.Trader || role==Occupation.Guard;
        public Vector3Int Home=>commute[0];
        public Vector3Int Post=>commute[commute.Length-1];
        public float Starts=>role==Occupation.Baker?0:role==Occupation.Child?24:4+number*7%21;
        public float Ends=>role==Occupation.Innkeeper?272:role==Occupation.Child?213:229+number*5%23;

        static StreetPose Follow(Vector3Int[] path,float distance,float speed,Activity task)
        {
            float u=Clamp(distance,0,path.Length-1);
            int i=Min(path.Length-2,FloorToInt(u));
            Vector3 a=path[i],b=path[i+1];
            Vector3 d=b-a;
            return new StreetPose {point=a+d*(u-i),yaw=Atan2(d.x,d.z)*180/PI+(speed<0?180:0),
                walk=speed<0?path.Length-1-u:u,speed=Abs(speed),task=task};
        }

        // Derive the entire schedule from save time. Loading a world or leaving the
        // area does not accumulate simulated time or serialize transient characters.
        public StreetPose At(float elapsed)
        {
            float day=Valley.TownDay.Phase(elapsed);
            float speed=role==Occupation.Child?3.2f:Pet?2.8f:2.05f+number%4*.13f;
            float travel=(commute.Length-1)/speed;
            if (!OnDuty)
            {
                if (day<Starts || day>=Ends+travel)
                    return new StreetPose{point=Home,task=Activity.Sleeping};
                if (day<Starts+travel) return Follow(commute,(day-Starts)*speed,speed,Activity.Outbound);
                if (day>=Ends) return Follow(commute,commute.Length-1-(day-Ends)*speed,-speed,Activity.Returning);
            }
            if (route!=null && route.Length>1)
            {
                float t=OnDuty?day:day-Starts-travel;
                float length=route.Length-1;
                float duration=OnDuty?600:Ends-Starts-travel;
                int laps=Max(1,RoundToInt(duration*(role==Occupation.Guard?1.31f:speed)/(2*length)));
                float period=duration/laps;
                float u=(t/period+(OnDuty?number*.131f:0))%1f;
                bool back=u>=.5f;
                float d=back?(1-u)*2*length:u*2*length;
                return Follow(route,d,(back?-1:1)*2*length/period,
                    role==Occupation.Guard?Activity.Patrol:Activity.Playing);
            }
            return new StreetPose{point=Post,task=Activity.Working,yaw=facing};
        }
    }

    public sealed partial class Valley
    {
        internal sealed class TownDay
        {
            public readonly Town town;
            public readonly List<Citizen> people=new();
            public readonly List<Vector3Int> chimneys=new();
            public readonly List<Vector3Int> windows=new();
            public readonly int population;
            public readonly Vector3Int[] targets=new Vector3Int[2];
            public const int Seconds=600;
            public static float Phase(float elapsed)=>(elapsed+54f)%Seconds;
            public static string Clock(float elapsed)
            {
                int m=(360+FloorToInt(Phase(elapsed)*2.4f))%1440;
                return (m/60).ToString("00")+" h "+(m%60).ToString("00");
            }
            public static bool Lit(float time,int circuit)
            {
                float day=Phase(time);
                return day>284+circuit*6 || day<8+circuit*4;
            }

            static readonly string[] names={"Irisée","Eliott","Cléo","Nino","Mina","Basile","Nora","Marin",
                "Alba","Sacha","Yuna","Théo","Jade","Elio","Fanny","Léon","Rose","Yanis","Agathe",
                "Loup","Louise","Nils","Aïcha","Arthur","Maëlys","Tom","Aline","Émile","Tess","Léo",
                "Anouk","Noé","Lina","Jules","Alix","Gabin","Salomé","Paul","Fleur","Robin"};
            static readonly string[] masc={"Marchand","Boulanger","Forgeron","Pêcheur","Fermier","Aubergiste","Garde","Dirigeant","Enfant","Chien","Chat"};
            static readonly string[] fem={"Marchande","Boulangère","Forgeronne","Pêcheuse","Fermière","Aubergiste","Garde","Dirigeante","Enfant","Chienne","Chatte"};
            static readonly string[] leaders={"Aliénor","Garrick","Naïa"};
            static readonly string[] titles={"Reine de Valéria","Maître des forges","Amirale de Port-Azur"};
            static readonly string[] pets={"Cannelle","Biscotte","Moka","Pistache","Pixel","Plume","Tison","Vanille","Truffe","Chaussette"};
            public TownDay(Valley land,int id)
            {
                town=land.Towns[id];
                var model=land.Model(id);
                var roads=new Streets(land,town);
                var houses=new List<int>();
                for(int i=0;i<model.homes.Count;i++)
                {
                    var h=model.homes[i];
                    if (roads.Access(h.x,h.z)) houses.Add(i);
                    int cx=h.x+h.w-2,cz=h.z+1;
                    int top=model.RoofAt(cx,cz);
                    if(model.Local(cx,top,cz)==Block.Brick && top==h.levels*5+7)
                        chimneys.Add(town.Point(cx,cz,top+1));
                    for (int side=-1;side<=1;side+=2)
                    for (int sign=-1;sign<=1;sign+=2)
                    for (int level=0;level<h.levels;level++)
                    {
                        int y=level*5+3;
                        void Pane(int x,int z)
                        {
                            if(model.Local(x,y,z)==Block.Ice && model.Local(x,y+1,z)==Block.Ice)
                                windows.Add(town.Point(x,z,y));
                        }
                        Pane(h.x+sign*2,h.z+side*h.d);
                        Pane(h.x+side*h.w,h.z+sign*2);
                    }
                }
                if (id==1) for (int s=-1;s<=1;s+=2) for(int j=0;j<4;j++) chimneys.Add(town.Point(s*(32+j),31,24+2*j));
                if (id==5 || id==11) for(int k=-1;k<=1;k++) chimneys.Add(town.Point(k*6,town.Hamlet?15:32,14+2*(k+1)));
                // Worked-in homes may share a family. No doorway is approximated by a straight line.
                int houseTurn=0;
                Citizen Add(Occupation job,Vector3Int post,float yaw=180)
                {
                    int n=people.Count, key=(id*11+7*n)%names.Length;
                    int home=houses.Count>0?houses[(houseTurn++ +id)%houses.Count]:-1;
                    var h=home<0?default:model.homes[home];
                    var p=new Citizen {number=n,town=id,role=job,house=home,facing=yaw,
                        name=names[key],job=((key&1)==0?fem:masc)[(int)job]};
                    if (p.Pet) p.name=pets[(id*3+n)%pets.Length];
                    if (job==Occupation.Leader) {p.name=leaders[id];p.job=titles[id];}
                    p.commute=p.OnDuty || home<0?new[]{post}:roads.Path(town.Point(h.x,h.z),post);
                    people.Add(p);
                    return p;
                }
                for(int i=0;i<town.Shops;i++) Add(Occupation.Trader,town.Counter(i),i%2==0?90:-90);
                if(town.Capital)
                {
                    Add(Occupation.Leader,roads.Spot(0,id==0?46:id==1?17:-38,true));
                    for(int s=-1;s<=1;s+=2)
                    {
                        var start=town.Coast?16:8;
                        var guard=Add(Occupation.Guard,town.Point(start*s,81,11));
                        guard.route=new Vector3Int[34-start];
                        for(int j=0;j<guard.route.Length;j++) guard.route[j]=town.Point((start+j)*s,81,11);
                    }
                }
                else if(!town.Hamlet)
                {
                    var guard=Add(Occupation.Guard,roads.Spot(-3,-16));
                    guard.route=roads.Path(guard.Post,roads.Spot(6,-16));
                }
                int children=town.Capital?3:2;
                for(int i=0;i<children;i++)
                {
                    int z=town.Capital?-10-i:-2-i;
                    int d=town.Capital?8:town.Hamlet?3:4;
                    var child=Add(Occupation.Child,roads.Spot(-d,z,true));
                    child.route=roads.Path(child.Post,roads.Spot(d,z,true));
                }
                int workers=town.Capital?20:town.Hamlet?3:7;
                for(int i=0;i<workers;i++)
                {
                    var role=(Occupation)(1+i%5);
                    if(role==Occupation.Fisher && !town.Coast) role=id==1 || town.RegionId==1?Occupation.Smith:Occupation.Grower;
                    if(town.Hamlet && i==2) role=town.Coast?Occupation.Fisher:Occupation.Grower;
                    int s=i%2==0?-1:1;
                    int x=s*(town.Hamlet?9:town.Capital?15:13),z=i/2*4-2;
                    if (town.Capital && i>=6) {x=s*(22+((i-6)/2)%3*17); z=i<12?1:i<18?-20:21;}
                    if (role==Occupation.Fisher) {x=town.Capital?29*(i/5-2):12;z=town.Quay-(town.Hamlet?4:9);}
                    if (role==Occupation.Grower && (id==3 || id==9)) { x=town.Hamlet?-7:-25;z=town.Hamlet?-5:-24; }
                    if (role==Occupation.Smith && (id==5 || id==11)) {x=i==1?2:-2;z=town.Hamlet?11:28;}
                    Add(role,roads.Spot(x,z,true),role==Occupation.Fisher?180:role==Occupation.Smith && (id==5 || id==11)?180:s<0?90:-90);
                }
                population=people.Count;
                int animals=town.Capital?5:town.Hamlet?2:3;
                for(int j=0;j<animals;j++)
                {
                    int s=j%2==0?1:-1,z=j<2?0:j<4?12:-16;
                    var pet=Add(j%2==0?Occupation.Dog:Occupation.Cat,roads.Spot(s*4,z,true));
                    pet.route=roads.Path(pet.Post,roads.Spot(s*(town.Hamlet?12:town.Capital?25:16),z,true));
                }
                int range=town.Capital?45:town.Hamlet?12:27;
                int lane=id%2==0?1:-1;
                targets[0]=roads.Spot(-lane*range,-range/2,true,true);
                targets[1]=roads.Spot(lane*range,range/2,true,true);
            }
        }
    }
}
