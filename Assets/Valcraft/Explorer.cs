using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    [System.Serializable]
    public sealed class Progress
    {
        public int version=Valley.GenerationVersion;
        public string worldName;
        public int worldSeed, visited;
        public int[] townCells;
        public bool townTour;
        public int townsSeen,townTrades,townPlans;
        public int caravanSeals,honour;
        public RoadEscort escort;
        public NoirecimeQuest noirecime;
        public int order,lettersDone,objectsDone,petsDone; public bool orderPacked;
        public bool adventureMode, championHome, meadowReady;
        public Change[] changes;
        public Vector3 feet;
        public float yaw, pitch=12;
        public int selection;
        // A positive shortcut is a block id, a negative one is a tool, zero is empty.
        public int[] hotbar;
        [System.NonSerialized] public WorldAtlas atlas;
        public int markerOrigin;
        public bool flying, balloon;
        public float elapsed;
        public Farm farm;
        public SourceTrail route;
        public Logbook sea;
        public MachineGrid machines;
        public Partner guest;
        public SkyQuest heaven;
        public Dragon dragon;
        public Dragon[] companions;
        public int breed;
        public Dragon Active => breed==0 ? dragon : companions[breed-1];
        public bool riding, followDragon;
        public int[] stock;
        public Chest[] chests;
        public int discoveries;
        public QuestProgress quests; // additive, old saves start with an empty journal
        public ExpeditionSite[] expeditions;
        public int[] explored;
        public bool marked;
        public int markerX,markerZ;
        public int tools;
        public Tool equipped;
        public bool hasAnchor;
        public Vector3 anchor;
    }

    public sealed class Explorer
    {
        public const float Eye=1.61f, Radius=.30f, Tall=1.8f;
        public const int Slots=(int)Block.CoralStone;
        readonly Valley world;
        public readonly Progress State;
        public readonly Workshop Workshop;
        // Accumulate in double precision even when Update runs hundreds of times a second.
        double windRemaining;
        public float wind { get=>(float)windRemaining; set=>windRemaining=value; }
        public void AdvanceWind(float dt,bool suspended)
        {
            if (!State.riding) windRemaining=0;
            else if (!suspended && windRemaining>0)
            {
                windRemaining-=dt;
                if (windRemaining<.00001) windRemaining=0;
            }
        }
        public float HorizontalSpeed { get; private set; }
        public bool Grounded { get; private set; }
        public bool OnLadder => world.Get(Vector3Int.FloorToInt(State.feet+Vector3.up*.6f))==Block.Ladder ||
            world.Get(Vector3Int.FloorToInt(State.feet-Vector3.up*.02f))==Block.Ladder;
        public bool Swimming => State.feet.y<world.Waterline(State.feet)-.45f && world.WaterAt(State.feet);
        public Block Selected => (Block)(State.selection+1);
        public Quaternion Rotation => Quaternion.Euler(State.pitch,State.yaw,0);
        public Vector3 Eyes => State.feet+Vector3.up*Eye;
        float fall;
        Vector3 glideVelocity;
        bool gliding;
        public void ClearFall()
        {
            fall=0;
            gliding=false;
            glideVelocity=Vector3.zero;
        }

        public Explorer(Valley valley, Progress save,bool adventure=false)
        {
            world=valley;
            State=save ?? new Progress { feet=valley.Spawn, worldSeed=valley.Seed };
            Workshop=new Workshop(State,adventure);
            State.sea ??= new Logbook();
            State.sea.Normalize();
            State.machines ??= new MachineGrid();
            State.machines.Attach(world);
            State.route ??= new SourceTrail();
            State.route.Restore(valley);
            State.heaven ??= new SkyQuest();
            State.heaven.ResumeIn(valley);
            State.dragon ??= new Dragon();
            System.Array.Resize(ref State.companions,Dragon.Species-1);
            Adoptions.Synchronize(State,world);
            for (int i=0;i<Dragon.Species;i++)
            {
                var dragon=i==0 ? State.dragon : (State.companions[i-1] ??= new Dragon());
                if (world.Get(dragon.roost)!=Block.Roost) dragon.roost=Vector3Int.zero;
                DragonBond.Normalize(dragon);
            }
            if ((uint)State.breed>=Dragon.Species || !State.Active.found) State.breed=0;
            State.riding &= State.Active.Adult;
            if (State.riding) State.flying=State.balloon=false;
            if (adventure) State.flying=false;
            State.balloon &= Workshop.Owns(Tool.Balloon);
            CheckSelection();
            QuickSlots.Initialize(State,Workshop);
            if (Blocked(State.feet)) Home();
        }

        public void CheckSelection()
        {
            if ((uint)State.selection>=Slots || !Workshop.Available(Selected))
                State.selection=Workshop.NextSlot(Slots-1,1);
        }

        public void Home()
        {
            State.feet=world.Spawn;
            if (State.championHome) State.feet=new Vector3(world.MeadowCentre.x+.5f,26.01f,world.MeadowCentre.y-21.5f);
            while (Blocked(State.feet) && State.feet.y<Valley.Height+1)
                State.feet+=Vector3.up;
            State.pitch=12; State.yaw=0; State.riding=State.flying=State.balloon=false; ClearFall();
        }

        public bool ReturnToAnchor()
        {
            if (!State.hasAnchor || Blocked(State.anchor)) return false;
            State.feet=State.anchor;
            ClearFall();
            return true;
        }

        public bool Blocked(Vector3 p)
        {
            if (p.x<Valley.MinCoord+Radius || p.z<Valley.MinCoord+Radius || p.x>Valley.Limit-Radius || p.z>Valley.Limit-Radius ||
                p.y<0 || p.y>Valley.Height+12) return true;
            for (int x=FloorToInt(p.x-Radius);x<=FloorToInt(p.x+Radius);x++)
            for (int z=FloorToInt(p.z-Radius);z<=FloorToInt(p.z+Radius);z++)
            for (int y=FloorToInt(p.y);y<=FloorToInt(p.y+Tall);y++)
                {
                    var cell=new Vector3Int(x,y,z);
                    if (world.MoonBarrier(cell) || world.Devices!=null && world.Devices.Blocks(cell)) return true;
                    Block b=world.Get(cell);
                    if (b==Block.Ladder || world.Passage(cell)) continue;
                    if (b==Block.Stairs)
                    {
                        Vector3 dir=Valley.Facing(world.Style(cell));
                        float edge=Vector3.Dot(p-((Vector3)cell+Vector3.one*.5f),dir)+Radius;
                        if (edge<0 && p.y>=y+.5f) continue;
                    }
                    if (b==Block.Roost && p.y>=y+.5f) continue;
                    if (b==Block.Bed && p.y>=y+.625f) continue;
                    return true;
                }
            return false;
        }

        public bool CanPlace(Vector3Int p)
        {
            if (world.IsLocked(p) || world.MoonBarrier(p)) return false;
            Vector3 f=State.feet;
            return Valley.Inside(p.x,p.y,p.z) && p.y>0 && world.Get(p)==Block.Air &&
                (f.x+Radius<p.x || f.x-Radius>p.x+1 || f.z+Radius<p.z || f.z-Radius>p.z+1 ||
                 f.y+Tall<p.y || f.y>p.y+1);
        }

        bool Move(Vector3 delta,bool walk=false)
        {
            if (delta.sqrMagnitude==0) return true;
            if (!Blocked(State.feet+delta)) { State.feet+=delta; return true; }
            if (walk && fall<=0 && Blocked(State.feet-Vector3.up*.015f))
            {
                var raised=State.feet+Vector3.up*.502f;
                if (!Blocked(raised) && !Blocked(raised+delta))
                {
                    State.feet=raised+delta;
                    return true;
                }
            }
            // Stop within a millimetre of the obstructing face.
            for (int i=0;i<10;i++)
            {
                delta*=.5f;
                if (!Blocked(State.feet+delta)) State.feet+=delta;
            }
            return false;
        }

        public void Step(Vector3 input, bool sprint, bool jump, float dt,Vector3 air=default)
        {
            bool climbing=!State.riding && OnLadder && !State.flying && !State.balloon;
            bool swimming=!State.riding && Swimming && !State.flying && !State.balloon && !climbing;
            float speed=State.riding ? (wind>0 ? 21 : 11) : State.balloon ? 6 : climbing ? 3 : State.flying ? 9 : swimming ? 3.8f : 5.1f;
            Vector3 horizontal=new Vector3(input.x,0,input.z).normalized;
            Vector3 motion=Quaternion.Euler(0,State.yaw,0)*horizontal*(sprint ? speed*1.65f : speed);
            bool walking=!State.riding && !State.balloon && !State.flying && !swimming && !climbing;
            bool standing=walking && Blocked(State.feet-Vector3.up*.015f);
            Block floor=standing ? world.Get(Vector3Int.FloorToInt(State.feet-Vector3.up*.02f)) : Block.Air;
            if (!walking || (standing && floor!=Block.Ice && floor!=Block.Polar)) gliding=false;
            else if (standing) gliding=true;
            if (gliding)
            {
                float rate=Glide.Rate(standing,glideVelocity.sqrMagnitude,motion.sqrMagnitude,Vector3.Dot(glideVelocity,motion));
                motion=Vector3.MoveTowards(glideVelocity,motion,rate*dt);
            }
            glideVelocity=walking ? motion : Vector3.zero;
            if (State.riding) fall=MoveTowards(fall,input.y*(sprint ? 14 : 8),32*dt);
            else if (State.balloon) fall=MoveTowards(fall,input.y*5,18*dt);
            else if (climbing) fall=input.y*4;
            else if (State.flying) fall=input.y*speed;
            else if (swimming) fall=MoveTowards(fall,input.y>0 ? 5 : input.y<0 ? -5 : -.6f,23*dt);
            else if (Grounded && jump) fall=8.5f;
            else fall=Max(-35,fall-24*dt);
            if (swimming && input.y>0 && State.feet.y>=world.Waterline(State.feet)-.73f) fall=8.5f;
            motion.y=fall;
            if (State.riding) motion+=air;
            var before=State.feet;
            int steps=Max(1,CeilToInt(motion.magnitude*dt/.23f));
            Vector3 d=motion*(dt/steps);
            for (int i=0;i<steps;i++)
            {
                bool walk=!State.riding && !State.flying && !State.balloon && !swimming;
                if (!Move(Vector3.right*d.x,walk)) glideVelocity.x=0;
                if (!Move(Vector3.forward*d.z,walk)) glideVelocity.z=0;
                if (!Move(Vector3.up*d.y)) { fall=0; d.y=0; }
            }
            Grounded=Blocked(State.feet-Vector3.up*.015f);
            if (State.riding)
            {
                var displacement=State.feet-before;
                HorizontalSpeed=dt>0 ? Sqrt(displacement.x*displacement.x+displacement.z*displacement.z)/dt : 0;
                float traveled=Vector3.Distance(before,State.feet);
                if (!State.Active.Trained) State.Active.flight=Min(Dragon.Goal,State.Active.flight+traveled);
                DragonBond.Fly(State.Active,traveled);
            }
        }

        // Traverse cell faces in order. The previous cell is the placement target.
        public bool Cast(Vector3 origin, Vector3 dir, out Vector3Int hit, out Vector3Int previous)
        {
            hit=previous=Vector3Int.FloorToInt(origin);
            Vector3 t=new Vector3(), stride=new Vector3();
            var step=Vector3Int.zero;
            for (int i=0;i<3;i++)
            {
                step[i]=dir[i]>0 ? 1 : -1;
                stride[i]=dir[i]==0 ? float.PositiveInfinity : Abs(1/dir[i]);
                t[i]=dir[i]==0 ? float.PositiveInfinity :
                    (hit[i]+(step[i]>0 ? 1 : 0)-origin[i])/dir[i];
            }

            while (world.Get(hit)==Block.Air)
            {
                int i=t.x<t.y ? (t.x<t.z ? 0 : 2) : (t.y<t.z ? 1 : 2);
                if (t[i]>7) return false;
                previous=hit;
                hit[i]+=step[i];
                t[i]+=stride[i];
            }
            return true;
        }
    }
}
