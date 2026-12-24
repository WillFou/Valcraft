using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] DeviceNames={"Démonter","Levier","Engrenage","Porte","Ascenseur","Rail"};
        MachineGrid Grid => player.State.machines;
        int placingDevice;
        Device vehicle,nextRail;
        Transform machinesRoot,cart;
        float liftY;
        bool RidingMachine => vehicle!=null;

        void EndRide()
        {
            if (vehicle!=null && vehicle.kind==Mechanism.Lift && vehicle.moving)
                vehicle.moving.localPosition=Vector3.up*(vehicle.raised?MachineGrid.Rise:0);
            vehicle=nextRail=null;
            if (cart) cart.gameObject.SetActive(false);
            player.ClearFall();
        }
        void ResetMachines()
        {
            EndRide();
            placingDevice=0;
            if (machinesRoot) { machinesRoot.gameObject.SetActive(false); Destroy(machinesRoot.gameObject); }
            cart=machinesRoot=null;
        }
        void SelectDevice(int index)
        {
            placingDevice=index==0?-1:index;
            Equip(Tool.None);
            Play();
        }
        void PlaceDeviceInput()
        {
            targeting=player.Cast(player.Eyes,eye.transform.forward,out hit,out adjacent);
            if (targeting)
            {
                focusBox.SetActive(true);
                focusBox.transform.position=(Vector3)(hit+Vector3Int.up)+Vector3.one*.5f;
            }
            if (!Input.GetMouseButton(1)) waitForRelease=false;
            if (waitForRelease || !Input.GetMouseButtonDown(1)) return;
            Vector3Int p=hit+Vector3Int.up;
            if (!targeting || adjacent!=p) { Notify("Vise le dessus du bloc de support"); return; }
            if (placingDevice<0)
            {
                var d=Grid.At(p);
                if (!Grid.Remove(player,d)) { Notify(d==null?"Aucun mécanisme ici":"Sac plein"); return; }
                if (d.model) Destroy(d.model.gameObject);
            }
            else
            {
                if (RefuseTownEdit(hit)) return;
                var d=new Device { cell=p,kind=(Mechanism)placingDevice,facing=RoundToInt(player.State.yaw/90)&3 };
                if (plots.Exists(plot=>plot.ground==hit) || !Grid.Install(valley,player,d))
                { Notify("Vérifie le sol, l’espace libre, le coût et la limite de 128"); return; }
                if (d.kind==Mechanism.Rail) RebuildTracks(p);
            }
            if (placingDevice<0) RebuildTracks(p);
            speaker.PlayOneShot(set);
            dirty=true;
        }
        void RebuildTracks(Vector3Int p)
        {
            for (int i=0;i<4;i++)
            {
                Device d=Grid.At(p+Valley.Facing(i));
                if (d!=null && d.kind==Mechanism.Rail && d.model)
                { Destroy(d.model.gameObject); d.model=null; }
            }
        }
        Device NearbyMachine()
        {
            Vector3 feet=player.State.feet;
            Device closest=null;
            float score=2.3f*2.3f;
            foreach (var d in Grid.pieces)
            {
                if (d.kind!=Mechanism.Lever && d.kind!=Mechanism.Rail && d.kind!=Mechanism.Lift) continue;
                Vector3 p=StandAt(d.cell)+(d.raised?Vector3.up*MachineGrid.Rise:Vector3.zero);
                float dist=(feet-p).sqrMagnitude;
                if (dist>2.3f*2.3f || Abs(feet.y-p.y)>1.3f) continue;
                if (targeting && hit+Vector3Int.up==d.cell) return d;
                if (dist>score) continue;
                score=dist; closest=d;
            }
            return closest;
        }
        bool UseMachine()
        {
            if (player.State.riding || player.State.balloon) return false;
            Device d=NearbyMachine();
            if (d==null) return false;
            if (d.kind==Mechanism.Lever)
            {
                d.on=!d.on;
                Grid.Resolve();
                Notify(d.on?"Circuit alimenté":"Circuit coupé");
            }
            else
            {
                if (d.kind==Mechanism.Lift && !d.powered)
                { Notify("Relie l’ascenseur à un levier actif"); return true; }
                Vector3 start=StandAt(d.cell)+Vector3.up*(d.raised?MachineGrid.Rise:0);
                for (int i=1;i<=12;i++)
                {
                    if (!player.Blocked(Vector3.Lerp(player.State.feet,start,i/12f))) continue;
                    Notify("Départ encombré");
                    return true;
                }
                if (d.kind==Mechanism.Rail)
                {
                    nextRail=Grid.Track(d,null,eye.transform.forward);
                    if (nextRail==null) { Notify("Pose un deuxième rail à côté"); return true; }
                    MakeCart();
                }
                else liftY=d.raised?MachineGrid.Rise:0;
                d.raised=false;
                player.State.flying=false;
                player.State.feet=start;
                player.ClearFall();
                vehicle=d;
            }
            dirty=true;
            speaker.PlayOneShot(tap);
            return true;
        }
        void RideTick(float dt)
        {
            var s=player.State;
            if (vehicle.kind==Mechanism.Lift)
            {
                // Starting at either end determines direction for the whole trip.
                if (liftY==0 || liftY==MachineGrid.Rise) liftUp=liftY==0;
                int end=liftUp?MachineGrid.Rise:0;
                liftY=MoveTowards(liftY,end,dt*3);
                s.feet=StandAt(vehicle.cell)+Vector3.up*liftY;
                if (vehicle.moving) vehicle.moving.localPosition=Vector3.up*liftY;
                if (liftY==end) { vehicle.raised=liftUp; EndRide(); }
                return;
            }
            Vector3 dir=nextRail.cell-vehicle.cell;
            Vector3 dest=StandAt(nextRail.cell);
            Vector3 move=Vector3.MoveTowards(s.feet,dest,(vehicle.powered||nextRail.powered?12:5)*dt);
            if (player.Blocked(move)) { EndRide(); return; }
            s.feet=move;
            cart.SetPositionAndRotation(move,Quaternion.LookRotation(dir));
            if ((move-dest).sqrMagnitude>.000001f) return;
            Device previous=vehicle;
            vehicle=nextRail;
            nextRail=Grid.Track(vehicle,previous,eye.transform.forward);
            if (nextRail==null) { EndRide(); Notify("Terminus"); }
        }
        bool liftUp;

        void MakeCart()
        {
            if (!machinesRoot) machinesRoot=Part(transform,"Mécanismes",Vector3.zero);
            if (!cart)
            {
                cart=Part(machinesRoot,"Wagonnet",Vector3.zero);
                Cube(cart,0x405266,0,.26f,0,.92f,.16f,1.15f);
                for (int s=-1;s<=1;s+=2)
                {
                    Cube(cart,0xb06837,.44f*s,.49f,0,.09f,.48f,1.1f);
                    Cube(cart,0x618190,0,.5f,.52f*s,.84f,.43f,.09f);
                    for (int t=-1;t<=1;t+=2) Cube(cart,0x202838,.36f*s,.17f,.36f*t,.16f,.29f,.29f);
                }
            }
            cart.position=player.State.feet;
            cart.gameObject.SetActive(true);
        }
        void DeviceModel(Device d)
        {
            var root=d.model=Part(machinesRoot,DeviceNames[(int)d.kind],StandAt(d.cell));
            d.moving=Part(root,"Axe",Vector3.zero);
            if (d.kind!=Mechanism.Rail) root.rotation=Quaternion.Euler(0,d.facing*90,0);
            switch (d.kind)
            {
                case Mechanism.Lever:
                    Cube(root,0x495063,0,.10f,0,.56f,.2f,.68f);
                    Cube(d.moving,0xb5854c,0,.37f,0,.11f,.68f,.12f);
                    Cube(d.moving,0xe85232,0,.72f,0,.21f,.19f,.22f);
                    break;
                case Mechanism.Gear:
                    Cube(root,0x33394d,0,.08f,0,.85f,.15f,.85f);
                    for (int a=0;a<4;a++)
                    {
                        var arm=Part(d.moving,"Dent",Vector3.zero);
                        arm.localRotation=Quaternion.Euler(0,a*45,0);
                        Cube(arm,0xe4a45d,0,.19f,0,.92f,.16f,.16f);
                    }
                    Cube(d.moving,0x94613c,0,.20f,0,.52f,.18f,.52f);
                    break;
                case Mechanism.Gate:
                    for (int side=-1;side<=1;side+=2)
                        Cube(root,0x435266,.46f*side,1,0,.08f,2,.19f);
                    for (int i=0;i<6;i++) Cube(d.moving,i%2==0?0xc58548:0x9d613e,0,.162f+i*.325f,0,.86f,.31f,.15f);
                    break;
                case Mechanism.Lift:
                    for (int side=-1;side<=1;side+=2)
                        Cube(root,0x677381,.45f*side,3,.44f,.09f,6,.1f);
                    Cube(d.moving,0xc98d4a,0,.014f,0,.98f,.07f,.98f);
                    for (int s=-1;s<=1;s+=2) Cube(d.moving,0xfac955,.38f*s,.06f,0,.07f,.035f,.97f);
                    break;
                case Mechanism.Rail:
                    Cube(root,0x674529,0,.035f,0,.97f,.07f,.24f);
                    bool connected=false;
                    for (int a=0;a<4;a++)
                    {
                        if (Grid.At(d.cell+Valley.Facing(a))?.kind!=Mechanism.Rail) continue;
                        connected=true;
                        var rail=Part(root,"Voie",Vector3.zero);
                        rail.localRotation=Quaternion.Euler(0,a*90,0);
                        for (int s=-1;s<=1;s+=2) Cube(rail,0x9badb4,.31f*s,.092f,.25f,.074f,.09f,.52f);
                    }
                    if (!connected) for (int s=-1;s<=1;s+=2) Cube(root,0x9badb4,.31f*s,.092f,0,.074f,.09f,.94f);
                    break;
            }
            d.glow=Part(root,"Signal",Vector3.zero);
            Cube(d.glow,0x62ffbc,0,d.kind==Mechanism.Gear?.33f:.16f,-.21f,.18f,.11f,.13f,true);
        }
        void MachineTick(float dt)
        {
            if (!machinesRoot) machinesRoot=Part(transform,"Mécanismes",Vector3.zero);
            foreach (var d in Grid.pieces)
            {
                if (d.kind==Mechanism.Gate) d.open=d.powered || d.open && MachineGrid.Occupied(d,player.State.feet);
                bool close=(StandAt(d.cell)-player.State.feet).sqrMagnitude<10000;
                if (d.model && d.model.gameObject.activeSelf!=close) d.model.gameObject.SetActive(close);
                if (!close) continue;
                if (!d.model) DeviceModel(d);
                if (d.glow.gameObject.activeSelf!=d.powered) d.glow.gameObject.SetActive(d.powered);
                if (d.kind==Mechanism.Lever) d.moving.localRotation=Quaternion.Euler(d.on?32:-32,0,0);
                if (d.kind==Mechanism.Gear && d.powered) d.moving.Rotate(0,dt*120,0);
                if (d.kind==Mechanism.Gate)
                    d.moving.localScale=new Vector3(1,MoveTowards(d.moving.localScale.y,d.open?.02f:1,dt*5),1);
                if (d.kind==Mechanism.Lift && d!=vehicle)
                    d.moving.localPosition=Vector3.up*(d.raised?MachineGrid.Rise:0);
            }
        }
    }
}
