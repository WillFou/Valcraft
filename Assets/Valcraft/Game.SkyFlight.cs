using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform courseRoot, hoop, young, youngHead, pads, rainbowRoot, gateEcho;
        float echoLife;
        readonly Transform[] youngFins=new Transform[2], youngTail=new Transform[5], crystals=new Transform[3];
        readonly Transform[] rainbow=new Transform[7];
        int babyKind=-1, sounded=-1, answer=-1;
        float songClock=-1, flashLeft;
        bool playingSong,needHint;
        static readonly string[] NoteNames={"Gauche","Haut","Droite"};
        static readonly int[] Notes={0x4fe6fb,0xffd25c,0xfa76bc};
        readonly AudioClip[] calls=new AudioClip[3];

        void ResetTraversal()
        {
            ResetSeven();
            gateColour=-1; colourCrown=null;
            if (courseRoot) { courseRoot.gameObject.SetActive(false); Destroy(courseRoot.gameObject); }
            courseRoot=hoop=young=youngHead=pads=rainbowRoot=gateEcho=null;
            echoLife=0;
            babyKind=answer=sounded=-1;
            flashLeft=0; songClock=-1;
            oldChart=playingSong=needHint=false;
        }

        void Chime(int index)
        {
            if (!calls[index]) calls[index]=Tone(index==0?440:index==1?554:659,.50f,.008f);
            speaker.PlayOneShot(calls[index]);
        }

        // P at the centre only. Environment powers still work away from the task.
        bool TravelPower()
        {
            var q=QuestSky;
            var s=player.State;
            if (!q.opened || !RouteActive || !q.AtHeart(valley,s.feet)) return false;
            if (q.FlyingTrial)
            {
                Notify(FlightHint());
                return true;
            }
            if (!q.Listening && !q.Rescue)
            {
                if (IrisPending && !q.CanReceiveIris(s)) { Notify(FlightHint()); return true; }
                return false;
            }
            oldChart=false;
            skyTrack=CurrentLeg;
            if (!s.riding || s.breed!=q.Pilot)
            {
                Notify("Entrée puis Espace   •   Appelle "+Races[q.Pilot]+".");
                return true;
            }
            if (q.Listening)
            {
                playingSong=true; songClock=0; sounded=-1; answer=-1; needHint=false;
                return true;
            }
            if (q.RescueBaby(valley,s.breed,s.riding,Drake.Adult,s.feet))
            {
                DragonBond.Power(Drake,s.breed);
                Chime(2);
                Adoptions.Synchronize(s,valley);
                if (q.rescues==7) BeginReunion();
                else
                {
                    Notify(DefaultNames[Dragon.FirstRescue+q.rescues-1]+" rejoint ta famille !   •   U puis Les Sept");
                    toastUntil=Time.time+4;
                }
                skyTrack=q.rescues<7?CurrentLeg:-1;
                dirty=true;
                SaveNow();
            }
            return true;
        }

        const float Beat=.86f;
        int Sounding => playingSong && songClock>=0 && songClock%Beat<.66f && FloorToInt(songClock/Beat)<QuestSky.SongLength
            ? QuestSky.Cue(valley,FloorToInt(songClock/Beat)) : -1;
        bool InSong => FollowingRoute && QuestSky.Listening && player.State.riding &&
            player.State.breed==QuestSky.Lead && QuestSky.AtHeart(valley,player.State.feet);

        void TickSong(float dt)
        {
            var q=QuestSky;
            if (!InSong)
            {
                songClock=-1; playingSong=false; needHint=false;
                return;
            }
            flashLeft=Max(0,flashLeft-dt);
            if (playingSong)
            {
                int index=FloorToInt(songClock/Beat);
                if (index>=q.SongLength) { playingSong=false; return; }
                if (index!=sounded) { sounded=index; Chime(q.Cue(valley,index)); }
                songClock+=dt;
                return;
            }
            if (songClock<0) return;
            int pressed=Input.GetKeyDown(KeyCode.LeftArrow)?0:Input.GetKeyDown(KeyCode.UpArrow)?1:
                Input.GetKeyDown(KeyCode.RightArrow)?2:-1;
            if (pressed<0) return;
            if (!q.Sing(valley,player.State.breed,player.State.riding,Drake.Adult,player.State.feet,pressed))
            {
                needHint=true;
                speaker.PlayOneShot(set);
                return;
            }
            answer=pressed; flashLeft=.36f; needHint=false; Chime(pressed);
            dirty=true;
            if (!q.Listening)
            {
                songClock=-1;
                Notify(q.Mission?"Un dragon te parle   •   Entrée pour le carnet de l’île":q.Rescue?"Le petit t’a entendu !   •   Appelle "+Races[q.Pilot]+" pour le guider.":
                    "Le sanctuaire s’éveille !   •   Appelle "+Races[q.Pilot]+".");
            }
            SaveNow();
        }

        void SongHud()
        {
            var q=QuestSky;
            int lit=Sounding;
            string message;
            if (playingSong) message="Écoute   •   "+Min(q.SongLength,1+FloorToInt(songClock/Beat))+" / "+q.SongLength;
            else if (songClock<0) message="P   •   Écoute le chant et regarde les trois lumières";
            else message="À toi   •   Flèches du clavier   "+q.echoes+" / "+q.SongLength+"    •    P pour réécouter";
            HudLine(message,166,Gold);
            if (q.Reverse || q.Mirror)
                HudLine(q.Reverse?"Retour   •   Rejoue les notes de la dernière à la première.":"Miroir   •   Échange Gauche et Droite. Haut reste en haut.",134,Cream);
            if (!playingSong && needHint) lit=q.Note(valley,q.echoes);
            else if (!playingSong && flashLeft>0) lit=answer;
            for (int j=0;j<3;j++)
            {
                float x=mid+112*(j-1);
                var color=RGB(Notes[j]);
                Frame(x-52,193,104,lit==j?41:35,lit==j?color:Glass);
                Box(x-50,193,100,3,color);
                Text(x,212,NoteNames[j],lit==j?19:16,lit==j?Ink:Cream);
            }
            if (needHint && lit>=0) HudLine("Essaie la flèche "+NoteNames[lit],258,Mint);
        }

        void TickTraversal(float dt)
        {
            var q=QuestSky;
            var s=player.State;
            if (!q.opened) return;
            if (!courseRoot) courseRoot=Part(transform,"Grandes traversées",Vector3.zero);
            if (q.FlyingTrial && q.Fly(valley,s.breed,s.riding,Drake.Adult,s.feet))
            {
                if (hoop && hoop.gameObject.activeSelf) BeginGateEcho();
                if (q.Realms && !q.Rescue && q.colours>0) RingBell(q.colours-1);
                else Chime((q.gates+q.escort+q.relay)%3);
                if (q.Listening) Notify("Approche du cœur de l’île et joue son chant avec P.");
                else if (q.Pilot!=s.breed || !q.FlyingTrial) Notify(FlightHint());
                dirty=true;
                SaveNow();
            }
            if (echoLife>0)
            {
                echoLife=Max(0,echoLife-dt);
                gateEcho.localScale=Vector3.one*(1.9f-echoLife);
                gateEcho.Rotate(0,0,dt*64);
                gateEcho.gameObject.SetActive(echoLife>0);
            }
            TickSong(dt);
            DrawGate();
            DrawSongStones();
            if (q.Realms && !q.Rescue && (q.colours>0 || rainbowRoot)) MoveRainbow();
            if (q.Rescue)
            {
                MoveYoung(dt);
                MoveRainbow();
                TickSeven(dt);
            }
        }

        void BeginGateEcho()
        {
            if (!gateEcho)
            {
                gateEcho=Part(courseRoot,"Éclats",Vector3.zero);
                for (int i=0;i<24;i++)
                {
                    float a=PI*i/12;
                    Cube(gateEcho,Spectrum[i%8],11*Sin(a),11*Cos(a),0,.64f,.64f,.64f,true);
                }
            }
            echoLife=.9f;
            gateEcho.gameObject.SetActive(true);
            gateEcho.SetPositionAndRotation(hoop.position,hoop.rotation);
        }

        void DrawGate()
        {
            var q=QuestSky;
            bool show=FollowingRoute && q.FlyingTrial;
            if (!show) { if (hoop) hoop.gameObject.SetActive(false); return; }
            if (!hoop)
            {
                hoop=Part(courseRoot,"Courant de vol",Vector3.zero);
                for (int i=0;i<48;i++)
                {
                    float a=PI*i/24;
                    float x=RoundToInt(11*Sin(a)),y=RoundToInt(11*Cos(a));
                    Cube(hoop,i%6==0?0xfff9d1:i%3==0?0x7aeaf9:0xffbd46,x,y,0,1.58f,1.58f,1.34f,true);
                    if (i%6==0) Cube(hoop,0xffdc70,x*1.25f,y*1.25f,0,.92f,.92f,.92f,true);
                }
                var block=new MaterialPropertyBlock();
                block.SetFloat("_ValFlightGate",1);
                block.SetFloat("_ValCreatureEmission",1);
                foreach (var piece in hoop.GetComponentsInChildren<MeshRenderer>())
                {
                    piece.SetPropertyBlock(block);
                    piece.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                }
            }
            PrismGate();
            hoop.gameObject.SetActive(true);
            hoop.position=q.Target(valley);
            Vector3 delta=player.State.feet-hoop.position;
            if (delta.sqrMagnitude>1)
                hoop.rotation=Quaternion.LookRotation(delta)*Quaternion.Euler(0,0,heartbeat*12);
        }

        void DrawSongStones()
        {
            var q=QuestSky;
            bool show=FollowingRoute && q.OnRoad && !q.FlyingTrial && (q.Listening || q.Rescue);
            if (!show) { if (pads) pads.gameObject.SetActive(false); return; }
            if (!pads)
            {
                pads=Part(courseRoot,"Pierres de chant",Vector3.zero);
                for (int j=0;j<3;j++)
                {
                    var stone=crystals[j]=Part(pads,NoteNames[j],Vector3.zero);
                    Cube(stone,0x293d5d,0,0,0,1.3f,.6f,1.3f);
                    for (int k=-2;k<=2;k++)
                    {
                        float size=1.35f-.43f*Abs(k);
                        Cube(stone,Notes[j],0,1.8f+k*.52f,0,size,.53f,size,true);
                    }
                }
            }
            pads.gameObject.SetActive(true);
            pads.position=q.Heart(valley)-Vector3.up*3;
            pads.rotation=Quaternion.Euler(0,player.State.yaw,0);
            for (int j=0;j<3;j++)
            {
                var stone=crystals[j];
                stone.localPosition=new Vector3((j-1)*3.2f,Sin(heartbeat*2+j)*.31f,4);
                stone.localRotation=Quaternion.Euler(0,heartbeat*53,0);
                stone.localScale=Vector3.one*(j==Sounding?1.7f:.77f);
            }
        }

        // Only the current rescue has a wild hatchling. Adopted dragons use their own roost.
        void MoveYoung(float dt)
        {
            var q=QuestSky;
            var s=player.State;
            int visible=-1;
            bool follow=q.OnRoad && !q.InFlight && !q.Listening && FollowingRoute &&
                (s.feet-q.Heart(valley)).sqrMagnitude<260*260;
            if (follow) visible=q.Leg;
            else if (s.feet.y>185)
                for (int i=0;i<7;i++)
                    if ((i==q.Leg && !q.InFlight) &&
                        (s.feet-(Vector3)valley.Destination(i)).sqrMagnitude<105*105) { visible=i; break; }
            if (visible!=babyKind)
            {
                if (young) { young.gameObject.SetActive(false); Destroy(young.gameObject); }
                young=youngHead=null;
                babyKind=visible;
                if (visible<0) return;
                BuildDragon(Dragon.FirstRescue+visible,out young,out youngHead,youngFins,youngTail,true);
                young.SetParent(courseRoot,false);
                young.localScale=Vector3.one*.81f;
                young.position=(Vector3)valley.Destination(visible)+new Vector3(.5f,4,.5f);
            }
            if (visible<0) return;
            float a=heartbeat*.75f;
            Vector3 dest=follow?s.feet+Quaternion.Euler(0,s.yaw,0)*new Vector3(2.6f,1.6f+Sin(a*3)*.4f,-.5f):
                (Vector3)valley.Destination(visible)+new Vector3(.5f+Sin(a)*3,5+Sin(a*3),.5f+Cos(a)*3);
            var d=dest-young.position;
            young.position=Vector3.Lerp(young.position,dest,1-Exp(-dt*5));
            if (d.sqrMagnitude>.04f)
                young.rotation=Quaternion.Slerp(young.rotation,Quaternion.LookRotation(d),1-Exp(-dt*7));
            youngHead.localRotation=Quaternion.Euler(Sin(a*4)*7,Cos(a)*16,0);
            for (int k=0;k<2;k++)
                youngFins[k].localRotation=Quaternion.Euler(0,0,(k==0?-1:1)*Sin(heartbeat*7)*35);
            for (int k=0;k<5;k++) youngTail[k].localRotation=Quaternion.Euler(0,Sin(5*a-.5f*k)*11,0);
        }

        void MoveRainbow()
        {
            var s=player.State;
            int count=QuestSky.Rescue?QuestSky.rescues:QuestSky.colours;
            if (count==0 || !s.riding || s.breed!=10)
            {
                if (rainbowRoot) rainbowRoot.gameObject.SetActive(false);
                return;
            }
            if (!rainbowRoot)
            {
                rainbowRoot=Part(courseRoot,"Sillage d’Arc-en-ciel",Vector3.zero);
                for (int j=0;j<7;j++)
                {
                    var strand=rainbow[j]=Part(rainbowRoot,"Couleur "+(j+1),Vector3.zero);
                    for (int k=0;k<7;k++)
                    {
                        float size=.135f-k*.012f;
                        for (int side=-1;side<=1;side+=2)
                            Cube(strand,Spectrum[j],side*(1.21f+.14f*j+.04f*k),-.22f-.13f*k,-1-.46f*k,size,size,.32f,true);
                    }
                }
            }
            rainbowRoot.gameObject.SetActive(true);
            rainbowRoot.position=s.feet;
            rainbowRoot.rotation=Quaternion.Euler(0,s.yaw,0);
            for (int j=0;j<7;j++)
            {
                rainbow[j].gameObject.SetActive(j<count);
                rainbow[j].localPosition=new Vector3(0,Sin(heartbeat*4-j*.26f)*.13f,0);
            }
        }
    }
}
