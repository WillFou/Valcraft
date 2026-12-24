using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    [Serializable]
    public sealed class Logbook
    {
        public int[] fish=new int[5];
        public int casts, wrecks;
        public void Normalize()
        {
            Array.Resize(ref fish,5);
            for (int i=0;i<5;i++) fish[i]=Clamp(fish[i],0,9999);
            wrecks&=7;
        }
        public static Block Prize(int kind) =>
            kind==4?Block.Diamond:kind==3?Block.Sapphire:kind==2?Block.Sunstone:kind==1?Block.Wool:Block.Apple;
        public bool Sell(Explorer explorer,int kind)
        {
            if (explorer.State.sea!=this || (uint)kind>=5) return false;
            if (!explorer.Workshop.Adventure) return true;
            if (fish[kind]<=0) return false;
            Block gift=Prize(kind);
            if (!explorer.Workshop.TryGrantQuestReward(explorer.State,gift,1)) return false;
            fish[kind]--;
            explorer.CheckSelection();
            return true;
        }
    }

    public sealed partial class Game
    {
        static readonly string[] FishNames={"Girelle","Poisson-lune","Papillon doré","Raie d’azur","Comète de mer"};
        static readonly string[] FishGifts={"pomme","laine","pierre solaire","saphir","diamant"};
        static readonly int[] FishHues={0xe9573e,0x83dbc9,0xffbb33,0x5386e1,0xc96bea};
        static readonly string[] ShipNames={"L’Alizé","La Vigie","L’Astrolabe"};
        Logbook SeaBook => player.State.sea;
        Transform seaRoot,skiff,floatHook;
        readonly Transform[] shoal=new Transform[24],fishTails=new Transform[24];
        bool sailing;
        float hookTime=-1,biteAt,seaTime;
        Vector3 hookPoint;
        int hooked;
        bool UnderWater => valley.WaterAt(player.Eyes) && player.Eyes.y<valley.Waterline(player.Eyes)-.12f;
        void ResetOcean()
        {
            if (seaRoot) { seaRoot.gameObject.SetActive(false); Destroy(seaRoot.gameObject); }
            seaRoot=skiff=floatHook=null;
            Array.Clear(shoal,0,shoal.Length);
            Array.Clear(fishTails,0,fishTails.Length);
            sailing=false;
            hookTime=-1;
            seaTime=0;
        }
        void EndVoyage()
        {
            sailing=false;
            hookTime=-1;
            if (skiff) skiff.gameObject.SetActive(false);
            if (floatHook) floatHook.gameObject.SetActive(false);
        }

        void GoToSea(int place)
        {
            if (place<0 || place>3) return;
            var p=place==0?valley.Pier:valley.Wrecks[place-1];
            if (place==0)
            {
                var arrival=StandAt(p);
                if (player.Blocked(arrival) || !player.Blocked(arrival-Vector3.up*.03f))
                { Notify("Le ponton est occupé"); return; }
                EndVoyage();
                EndRide();
                player.Home();
                player.State.feet=arrival;
                player.State.yaw=90;
                player.State.marked=false;
                skyDestination=0; guiding=false;
                Play();
                Notify("Avance au bout du quai • F10 pour embarquer");
            }
            else
            {
                var s=player.State;
                s.marked=true; s.markerX=p.x; s.markerZ=p.z;
                s.yaw=Atan2(p.x+.5f-s.feet.x,p.z+.5f-s.feet.z)*Rad2Deg;
                s.pitch=6;
                Play();
                Notify(ShipNames[place-1]+" • au fond de la baie, altitude 9");
            }
            dirty=true;
            SaveNow();
        }

        bool LaunchBoat()
        {
            var s=player.State;
            if (s.riding || s.flying || s.balloon || Abs(s.feet.y-Valley.Sea)>2.6f || RidingMachine) return false;
            var dir=Quaternion.Euler(0,s.yaw,0)*Vector3.forward;
            for (int i=0;i<=10;i++)
            {
                var p=s.feet+dir*(i*.45f);
                p.y=Valley.Sea+.06f;
                if (i>0 && player.Blocked(new Vector3(p.x,Max(p.y,s.feet.y),p.z))) break;
                if (!valley.Navigable(p) || player.Blocked(p)) continue;
                s.feet=p;
                player.ClearFall();
                sailing=true;
                return true;
            }
            return false;
        }
        void Sail(Vector3 input,bool sprint,float dt)
        {
            var s=player.State;
            if (!valley.Navigable(s.feet)) { EndVoyage(); return; }
            Vector3 step=Quaternion.Euler(0,s.yaw,0)*new Vector3(input.x,0,input.z).normalized*(sprint?13:8)*dt;
            int parts=Max(1,CeilToInt(step.magnitude/.23f));
            for (int i=0;i<parts;i++)
            {
                Vector3 p=s.feet+step/parts;
                if (!valley.Navigable(p) || player.Blocked(p)) break;
                s.feet=p;
            }
        }
        void MakeBoat()
        {
            skiff=Part(seaRoot,"La Luciole",Vector3.zero);
            Cube(skiff,0x6a372a,0,-.24f,0,1.52f,.34f,2.85f);
            Cube(skiff,0xd18c52,0,-.05f,0,1.38f,.14f,2.7f);
            for (int s=-1;s<=1;s+=2)
            {
                Cube(skiff,0x944626,s*.8f,.06f,0,.2f,.55f,3.05f);
                Cube(skiff,0xf1ba6d,s*.8f,.37f,0,.22f,.13f,3.12f);
                Cube(skiff,0x217577,s*.906f,.17f,0,.03f,.12f,2.82f);
                Cube(skiff,0xb37440,0,.12f,s*1.48f,1.53f,.52f,.17f);
                Cube(skiff,0x673525,s*.64f,.52f,1.4f,.12f,.67f,.12f);
                Cube(skiff,0xffd66e,s*.64f,.92f,1.4f,.19f,.24f,.19f,true);
                Cube(skiff,0x754421,0,.22f,s*.79f,1.52f,.14f,.29f);
            }
        }
        void FishAction()
        {
            if (hookTime>=0)
            {
                bool success=hookTime>=biteAt && hookTime<=biteAt+2.35f;
                hookTime=-1;
                if (success && (!Adventure || SeaBook.fish[hooked]<9999))
                {
                    if (SeaBook.fish[hooked]<9999) SeaBook.fish[hooked]++;
                    dirty=true;
                    speaker.PlayOneShot(tap);
                    Notify(FishNames[hooked]+" !   •   F1 pour troquer");
                }
                else Notify(success?"Panier plein":"Trop tôt ! Attends que le bouchon plonge.");
                return;
            }
            var s=player.State;
            if (UnderWater || s.riding || s.flying || s.balloon || RidingMachine || Abs(s.feet.y-Valley.Sea)>3)
            { Notify("Pêche à la surface, en barque ou depuis le quai"); return; }
            var direction=Quaternion.Euler(0,s.yaw,0)*Vector3.forward;
            for (int k=6;k>=2;k--)
            {
                var p=s.feet+direction*k;
                if (!valley.Navigable(p)) continue;
                SetHook(p,valley.Detail(FloorToInt(p.x),FloorToInt(p.z)+SeaBook.casts++,75));
                dirty=true;
                return;
            }
            Notify("Regarde vers une étendue d’eau libre");
        }

        static int SpeciesForCast(int roll)
        {
            int n=roll%100;
            return n<40?0:n<70?1:n<88?2:n<97?3:4;
        }
        static float BiteDelay(int roll) => 1.6f+roll%27*.1f;

        void SetHook(Vector3 point,int roll)
        {
            hookPoint=new Vector3(point.x,Valley.Sea,point.z);
            hooked=SpeciesForCast(roll);
            biteAt=BiteDelay(roll);
            hookTime=0;
        }

        void MakeFish(int i,int kind)
        {
            Transform body=shoal[i]=Part(seaRoot,FishNames[kind],Vector3.zero);
            int hue=FishHues[kind];
            Cube(body,hue,0,0,0,.32f,.38f,.76f);
            Cube(body,0xffefd0,0,-.11f,.05f,.33f,.13f,.61f);
            Cube(body,0x234866,0,.14f,-.1f,.09f,.31f,.31f);
            for (int s=-1;s<=1;s+=2)
            {
                Cube(body,0x10253b,s*.166f,.06f,.23f,.04f,.083f,.09f);
                Cube(body,hue,s*(kind==3?.36f:.20f),-.01f,-.06f,kind==3?.61f:.17f,.07f,.32f);
            }
            var fin=fishTails[i]=Part(body,"Nageoire",new Vector3(0,0,-.34f));
            Cube(fin,hue,0,0,-.15f,.14f,.44f,.24f);
            body.localScale=Vector3.one*(kind==3?1.6f:.84f);
        }
        void OceanTick(float dt)
        {
            if (!seaRoot) seaRoot=Part(transform,"La baie des lanternes",Vector3.zero);
            seaTime+=dt;
            if (sailing)
            {
                if (!skiff) MakeBoat();
                skiff.gameObject.SetActive(true);
                skiff.SetPositionAndRotation(player.State.feet+Vector3.up*Sin(seaTime*2.35f)*.052f,
                    Quaternion.Euler(Sin(seaTime*1.8f)*1.6f,player.State.yaw,2.1f*Sin(seaTime*2.11f)));
            }
            if (hookTime>=0)
            {
                if (!floatHook)
                {
                    floatHook=Part(seaRoot,"Bouchon",Vector3.zero);
                    Cube(floatHook,0xff493d,0,0,0,.19f,.27f,.19f,true);
                    Cube(floatHook,0xfffce4,0,.19f,0,.18f,.15f,.18f);
                }
                float prev=hookTime;
                hookTime+=dt;
                if (prev<biteAt && hookTime>=biteAt) speaker.PlayOneShot(tap);
                floatHook.position=hookPoint+Vector3.up*(hookTime>=biteAt?-.28f+Sin(seaTime*18)*.16f:Sin(seaTime*3)*.06f);
                if (hookTime>biteAt+2.35f || (player.State.feet-hookPoint).sqrMagnitude>81 || UnderWater)
                { hookTime=-1; Notify(Coop?"V pour relancer":"La ligne est libre • F12 pour relancer"); }
            }
            if (floatHook) floatHook.gameObject.SetActive(hookTime>=0);
            for (int i=0;i<shoal.Length;i++)
            {
                var wreck=valley.Wrecks[i%3];
                bool close=(player.State.feet-(Vector3)wreck).sqrMagnitude<68*68;
                if (!close) { if (shoal[i]) shoal[i].gameObject.SetActive(false); continue; }
                if (!shoal[i]) MakeFish(i,i%5);
                float t=seaTime*(.22f+.025f*(i%5))+i*2.37f;
                float r=5+i%8;
                var point=(Vector3)wreck+new Vector3(Cos(t)*r,3+Sin(t*2+i)*1.6f,Sin(t)*r);
                var cell=Vector3Int.FloorToInt(point);
                bool clear=valley.Get(cell)==Block.Air && valley.Get(cell+Vector3Int.up)==Block.Air;
                if (shoal[i].gameObject.activeSelf!=clear) shoal[i].gameObject.SetActive(clear);
                shoal[i].SetPositionAndRotation(point,Quaternion.Euler(0,-t*Rad2Deg,Sin(t*2)*8));
                fishTails[i].localRotation=Quaternion.Euler(0,Sin(seaTime*8+i)*34,0);
            }
        }
        void DiscoverWreck(Chest chest)
        {
            int id=valley.WreckAt(chest.position);
            if (id<0 || (SeaBook.wrecks & (1<<id))!=0) return;
            SeaBook.wrecks|=1<<id;
            dirty=true;
            Notify("Trésor de "+ShipNames[id]+" • enregistré dans F1");
        }
    }
}
