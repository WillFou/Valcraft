using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const float PortalDuration=2.25f, ReunionDuration=9;
        static readonly int SevenLight=Shader.PropertyToID("_ValSevenLight");
        sealed class Wingmate
        {
            public readonly Nestling model=new();
            public TrailRenderer ribbon;
            public float groundProbe;
            public Vector3 perch;
            public bool resting;
            public int crest;
        }
        readonly Wingmate[] wingmates=new Wingmate[7];
        Transform flightGroup, portalRing, originStatue;
        Material ribbonMaterial;
        bool squadCalled;
        float reunion,portalClock,groupTime,roll,rollDelay;
        int lastChord;

        void ResetSeven()
        {
            squadCalled=false;
            reunion=portalClock=roll=rollDelay=groupTime=0;
            portalRow=1;
            Shader.SetGlobalFloat(SevenLight,0);
            flightGroup=portalRing=originStatue=null;
            for (int i=0;i<7;i++) wingmates[i]=null;
        }

        void BeginReunion()
        {
            if (!SevenUnlocked || !OnRainbow) return;
            reunion=ReunionDuration;
            squadCalled=true;
            lastChord=-1;
            toastUntil=0;
            player.State.pitch=-10;
            QuestSky.guardianSeen=true;
            dirty=true;
        }

        void BeginPortal(int index)
        {
            if (!SevenUnlocked || !OnRainbow || portalClock>0 ||
                !Adoptions.Destination(player.State,valley,index,out _)) return;
            portalRow=index;
            reunion=0;
            portalClock=PortalDuration;
            // Hide the same individuals at their nests while the world clock is suspended.
            AdvanceRefuge(0);
            player.State.pitch=-11;
            Play();
            Chime(0);
        }

        void CancelPortal()
        {
            portalClock=0;
            if (portalRing) portalRing.gameObject.SetActive(false);
            Shader.SetGlobalFloat(SevenLight,0);
            Notify("Passage annulé.");
        }

        void CrossPortal()
        {
            if (portalRing) portalRing.gameObject.SetActive(false);
            var s=player.State;
            if (!OnRainbow || !Adoptions.Arrival(s,valley,player,portalRow,out var p))
            {
                Notify("Arrivée bloquée. Choisis une autre destination.");
                return;
            }
            s.feet=p;
            s.yaw=0;
            s.pitch=portalRow==1?-22:portalRow==0?10:39;
            player.ClearFall();
            player.wind=sight=0;
            skyDestination=0;
            skyTrack=-1;
            guiding=false;
            oldChart=false;
            firstFlight=false;
            groupTime=roll=0;
            foreach (var mate in wingmates) if (mate!=null) mate.ribbon.Clear();
            if (flightGroup) flightGroup.gameObject.SetActive(false);
            PoseDragon();
            terrain.Stream(p);
            Chime(2);
            dirty=true;
            SaveNow();
            Notify(save.Error ?? (portalRow==1?"Île des Origines   •   Ton terrain est à droite de l’arbre.":PortalName(portalRow)));
            toastUntil=Time.time+3;
        }

        Wingmate CreateWingmate(int i)
        {
            var mate=wingmates[i]=new Wingmate();
            var model=mate.model;
            mate.crest=Breed(Dragon.FirstRescue+i).crest;
            BuildFlyer(Dragon.FirstRescue+i,model);
            model.body.SetParent(flightGroup,false);
            var tip=Part(model.tail[4],"Ruban",new Vector3(0,0,-.3f));
            var trail=mate.ribbon=tip.gameObject.AddComponent<TrailRenderer>();
            if (!ribbonMaterial) ribbonMaterial=new Material(Resources.Load<Shader>("SevenTrail"));
            trail.sharedMaterial=ribbonMaterial;
            trail.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows=false;
            trail.time=.72f;
            trail.minVertexDistance=.13f;
            trail.startWidth=.27f;
            trail.endWidth=.025f;
            Color color=RGB(Spectrum[i]);
            trail.startColor=Color.Lerp(color,Color.white,.22f);
            color.a=0;
            trail.endColor=color;
            trail.emitting=false;
            return mate;
        }

        // Probe at 5 Hz while grounded. The flock can settle on uneven steps and banks.
        bool FindPerch(Vector3 point,out Vector3 perch)
        {
            var p=Vector3Int.FloorToInt(point);
            for (int y=Min(Valley.Height-1,p.y+4);y>=Max(1,p.y-6);y--)
            {
                if (valley.Get(p.x,y,p.z)==Block.Air) continue;
                perch=new Vector3(p.x+.5f,y+1.01f,p.z+.5f);
                if (!valley.WaterAt(perch) && !player.Blocked(perch)) return true;
            }
            perch=point;
            return false;
        }

        void MoveWingmate(int i,float dt,Quaternion heading,bool landed,bool reset)
        {
            var mate=wingmates[i];
            if (mate!=null && mate.crest!=Breed(Dragon.FirstRescue+i).crest)
            {
                mate.model.body.gameObject.SetActive(false);
                Destroy(mate.model.body.gameObject);
                mate=null;
                reset=true;
            }
            mate ??= CreateWingmate(i);
            var m=mate.model;
            var body=m.body;
            var s=player.State;
            float size=.53f+.1f*Breed(Dragon.FirstRescue+i).meals;
            float beat=groupTime*(6.9f-.15f*i)+i*1.7f;
            float a=i*2*PI/7;
            bool circle=portalClock>0 || reunion>0;
            int side=i-3, rank=Abs(side);
            float bank=0;
            Vector3 offset;
            if (portalClock>0)
            {
                float angle=a+(PortalDuration-portalClock)*2.65f;
                offset=new Vector3(5*Cos(angle),4.8f+4.4f*Sin(angle),6);
                bank=22*Sin(angle);
            }
            else if (reunion>0)
            {
                float elapsed=ReunionDuration-reunion;
                float angle=a+elapsed*.83f;
                float reach=SmoothStep(1,0,(elapsed-i*.13f)/3.3f);
                float r=7.6f+reach*46;
                offset=new Vector3(Sin(angle)*r,3+1.15f*Sin(angle*2)+reach*14,Cos(angle)*r+reach*23);
                bank=-20;
            }
            else if (landed)
                offset=new Vector3(5.5f*Sin(a),0,5.5f*Cos(a));
            else
            {
                float flourish=Clamp01((1.55f-roll-.055f*rank)/1.28f);
                float turn=roll>0?2*PI*SmoothStep(0,1,flourish):0;
                float sign=side<0?-1:1;
                offset=new Vector3(side*3.1f+sign*Sin(turn)*.7f,
                    1.6f+rank*.45f+Sin(beat*.41f)*.38f+(1-Cos(turn))*1.65f,5-rank*3.1f);
                bank=-sign*turn*Rad2Deg;
            }

            var goal=s.feet+heading*offset;
            if(!circle && EscortWing(i,ref goal)) {circle=true; landed=false;}
            mate.groundProbe-=dt;
            if (landed && !circle)
            {
                if (reset || mate.groundProbe<=0)
                {
                    mate.resting=FindPerch(goal,out mate.perch);
                    mate.groundProbe=.2f;
                }
                goal=mate.resting?mate.perch+Vector3.up*(size*.75f):goal+Vector3.up*1.6f;
            }
            else mate.resting=false;
            if (!mate.resting && !circle && goal.y<Valley.Height)
                for (int k=0;k<5 && player.Blocked(goal-Vector3.up*.45f);k++) goal+=Vector3.up;
            bool snap=reset || (body.position-goal).sqrMagnitude>110*110;
            Vector3 delta=goal-body.position;
            body.position=snap?goal:Vector3.Lerp(body.position,goal,1-Exp(-dt*(circle?7:5.8f)));
            Vector3 flatFacing=heading*Vector3.forward;
            if (circle && delta.sqrMagnitude>.005f) flatFacing=delta.normalized;
            else if (landed) flatFacing=new Vector3(s.feet.x-body.position.x,0,s.feet.z-body.position.z);
            if (flatFacing.sqrMagnitude<.001f) flatFacing=Vector3.forward;
            var face=Quaternion.LookRotation(flatFacing)*Quaternion.Euler(0,0,bank);
            body.rotation=snap?face:Quaternion.Slerp(body.rotation,face,1-Exp(-dt*12));
            body.localScale=Vector3.one*size;
            float fold=mate.resting && delta.sqrMagnitude<.25f?1:0;
            m.activity=MoveTowards(m.activity,fold,dt*3);
            float flap=Lerp(34*Sin(beat),-48+3*Sin(beat*.25f),m.activity);
            m.head.localRotation=Quaternion.Euler(Sin(beat*.62f)*5,Sin(beat*.3f)*13,0);
            for (int j=0;j<2;j++) m.wings[j].localRotation=Quaternion.Euler(0,0,j==0?-flap:flap);
            for (int j=0;j<5;j++) m.tail[j].localRotation=Quaternion.Euler(2,Sin(beat*.7f-j*.52f)*11,0);
            if (snap) mate.ribbon.Clear();
            mate.ribbon.emitting=!landed || circle;
        }

        void ShowRing(Quaternion heading)
        {
            if (!portalRing)
            {
                portalRing=Part(courseRoot,"Portail arc-en-ciel",Vector3.zero);
                for (int i=0;i<56;i++)
                {
                    float angle=i*2*PI/56;
                    var piece=Part(portalRing,"Arche",new Vector3(4*Sin(angle),4*Cos(angle),0));
                    piece.localRotation=Quaternion.Euler(0,0,-angle*Rad2Deg);
                    Cube(piece,Spectrum[i/8],0,0,0,.49f,.31f,.37f,true);
                    if (i%2==0) Cube(piece,0xffefbb,0,.43f,0,.13f,.13f,.13f,true);
                }
            }
            portalRing.gameObject.SetActive(true);
            float t=PortalDuration-portalClock;
            portalRing.localScale=Vector3.one*SmoothStep(.04f,1,t/1.35f);
            portalRing.SetPositionAndRotation(player.State.feet+heading*new Vector3(0,4.8f,6.1f),heading*Quaternion.Euler(0,0,t*106));
        }

        void OriginMonument()
        {
            var p=(Vector3)valley.Origins+new Vector3(-22.5f,4.56f,.5f);
            bool near=(p-player.State.feet).sqrMagnitude<112*112;
            if (near && !originStatue)
            {
                BuildDragon(10,out originStatue,out var head,new Transform[2],new Transform[5],true);
                originStatue.SetParent(courseRoot,false);
                originStatue.name="Statue d’Arc-en-ciel";
                originStatue.localScale=Vector3.one*2.35f;
                originStatue.SetPositionAndRotation(p,Quaternion.Euler(0,129,0));
                head.localRotation=Quaternion.Euler(-14,0,0);
                if (!paints.TryGetValue(0xffdb82,out var gold))
                    paints[0xffdb82]=gold=new Material(Resources.Load<Shader>("Creature")) { color=RGB(0xffdb82) };
                foreach (var piece in originStatue.GetComponentsInChildren<MeshRenderer>())
                {
                    bool color=false;
                    foreach (var tone in Spectrum)
                        if (paints.TryGetValue(tone,out var paint) && piece.sharedMaterial==paint) {color=true; break;}
                    if (color || paints.TryGetValue(0x181e3b,out var pupil) && piece.sharedMaterial==pupil ||
                        paints.TryGetValue(0xffffff,out var spark) && piece.sharedMaterial==spark) continue;
                    piece.sharedMaterial=gold;
                }
            }
            if (originStatue) originStatue.gameObject.SetActive(near);
        }

        void TickSeven(float dt)
        {
            if (!SevenUnlocked) return;
            if (!courseRoot) courseRoot=Part(transform,"Grandes traversées",Vector3.zero);
            if (!QuestSky.guardianSeen && OnRainbow && portalClock==0) BeginReunion();
            if (player.State.breed!=10 || player.State.flying || player.State.balloon || sailing || RidingMachine)
            {
                squadCalled=false;
                reunion=0;
            }
            OriginMonument();
            if (reunion>0)
            {
                reunion=Max(0,reunion-dt);
                int chord=Min(6,FloorToInt((ReunionDuration-reunion)/.62f));
                if (chord!=lastChord) { Chime(chord%3); lastChord=chord; }
            }
            if (portalClock>0)
            {
                portalClock=Max(0,portalClock-dt);
                if (portalClock==0)
                {
                    CrossPortal();
                    OriginMonument();
                }
            }
            float strength=Min(1,Min(reunion,ReunionDuration-reunion)*.8f);
            Shader.SetGlobalFloat(SevenLight,Max(strength,Sin(PI*portalClock/PortalDuration)));
            if (portalClock==0 && portalRing) portalRing.gameObject.SetActive(false);
            if (!SevenOut)
            {
                if (flightGroup) flightGroup.gameObject.SetActive(false);
                return;
            }
            bool reset=!flightGroup || !flightGroup.gameObject.activeSelf;
            if (!flightGroup) flightGroup=Part(courseRoot,"L’Envol des Sept",Vector3.zero);
            if (reset) { groupTime=roll=rollDelay=0; flightGroup.gameObject.SetActive(true); }
            var heading=Quaternion.Euler(0,player.State.yaw,0);
            bool landed=!player.State.riding || player.Grounded && player.Blocked(player.State.feet-Vector3.up*.03f);
            groupTime+=dt;
            rollDelay=Max(0,rollDelay-dt);
            roll=Max(0,roll-dt);
            if (!landed && reunion==0 && portalClock==0 && rollDelay==0 &&
                (player.wind>0 || Input.GetKey(KeyCode.LeftShift) && (Input.GetKey(KeyCode.Z) || Input.GetKey(KeyCode.W))))
            {
                roll=1.55f; rollDelay=5.5f;
            }
            if (portalClock>0) ShowRing(heading);
            for (int i=0;i<7;i++) MoveWingmate(i,dt,heading,landed,reset);
        }

        void SevenHud()
        {
            if (portalClock>0)
            {
                HudLine("Passage vers "+PortalName(portalRow)+"   •   Échap pour annuler",112,Gold);
                return;
            }
            if (reunion<=0) return;
            if (reunion>5) { HudLine("Les sept couleurs se réunissent…",102,Cream); return; }
            Frame(mid-337,59,674,105,Glass);
            for (int i=0;i<7;i++) Box(mid-336+i*96,59,96,4,RGB(Spectrum[i]));
            Text(mid,90,"GARDIEN DES SEPT",26,Gold);
            Text(mid,120,"Tu les as tous sauvés. Désormais, ils voleront à tes côtés.",17,Cream);
            Text(mid,145,"V   •   Escadrille       G   •   Portail vers l’île des Origines",16,Mint);
        }
    }
}
