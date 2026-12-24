using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class FishingLine
        {
            public float strike;
            public Vector3 point;
            public int roll;
        }
        readonly FishingLine[] lines={new FishingLine(),new FishingLine()};
        int wreckChoice;
        float awaitingLine;

        LanPacket BeaconPacket()
        {
            var s=player.State;
            return new LanPacket(LanOp.Beacon,s.markerX,s.marked?1:0,s.markerZ);
        }
        void SetBeacon(int index,bool guest)
        {
            var s=player.State;
            s.marked=index!=4;
            s.markerOrigin=index==0 ? (guest?2:1) : 0;
            if (!s.marked) return;
            var at=index==0?Vector3Int.FloorToInt(guest?lanPeerFeet:s.feet):valley.Wrecks[index-1];
            s.markerX=at.x; s.markerZ=at.z;
        }
        void SharedVoyageHud()
        {
            var s=player.State;
            if (s.marked)
            {
                Vector2 v=MarkerDelta;
                float angle=DeltaAngle(s.yaw,Atan2(v.x,v.y)*Rad2Deg);
                string direction=v.magnitude<4?"Sur place":Abs(angle)<12?"Droit devant":angle>0?"À droite":"À gauche";
                string label="Balise commune";
                for (int i=0;i<3;i++)
                    if (s.markerX==valley.Wrecks[i].x && s.markerZ==valley.Wrecks[i].z) label=ShipNames[i];
                string guide=label+"   •   "+RoundToInt(v.magnitude)+" m   •   "+direction;
                if (shortcutsHidden) HudLine(guide,98);
                else Banner(202,guide+"   •   Suppr   Effacer");
            }
            if (hookTime>=0) Banner(267,hookTime>=biteAt?"Ça mord !   V   Ferrer":"Attends que le bouchon plonge…");
            else if (!shortcutsHidden && !s.marked && !player.State.riding) Banner(202,"N   Balise commune    •    F1   Épaves    •    V   Pêcher");
        }

        // Slots are fixed by the connection, the guest never chooses the catch or the clock.
        bool SharedFishing(Order action,bool guest,Workshop bag,Progress owner)
        {
            var line=lines[guest?1:0];
            float now=Time.unscaledTime;
            Vector3 feet=guest?lanPeerFeet:player.State.feet;
            if (action==Order.Cast)
            {
                if (Abs(feet.y-Valley.Sea)>3 || feet.y+Explorer.Eye<Valley.Sea-.12f || player.Blocked(feet)) return false;
                float yaw=guest?lanPeerYaw:player.State.yaw;
                Vector3 dir=Quaternion.Euler(0,yaw,0)*Vector3.forward;
                for (int k=6;k>=2;k--)
                {
                    Vector3 p=feet+dir*k;
                    if (!valley.Navigable(p)) continue;
                    int draw=guest?partner.casts++:SeaBook.casts++;
                    line.roll=valley.Detail(FloorToInt(p.x),FloorToInt(p.z)+draw,75);
                    line.strike=now+BiteDelay(line.roll);
                    line.point=new Vector3(p.x,Valley.Sea,p.z);
                    var start=new LanPacket(LanOp.Line,RoundToInt(p.x*1000),0,RoundToInt(p.z*1000),line.roll);
                    return guest?LanSend(start):ApplyLine(start);
                }
                return false;
            }
            bool valid=line.strike>0 && now>=line.strike && now<=line.strike+2.55f &&
                feet.y+Explorer.Eye>=Valley.Sea-.12f && (feet-line.point).sqrMagnitude<=81 && valley.Navigable(line.point);
            line.strike=0;
            Block gift=Logbook.Prize(SpeciesForCast(line.roll));
            bool taken=valid && bag.TryGrantQuestReward(owner,gift,1);
            if (taken)
            {
                if (!guest) player.CheckSelection();
                if (ConnectedCoop) LanSend(BagPacket(guest,(int)gift));
            }
            var end=new LanPacket(LanOp.Line,0,taken?1:2,0,line.roll);
            return guest?LanSend(end):ApplyLine(end);
        }
        bool ApplyLine(LanPacket p)
        {
            awaitingLine=0;
            if (p.a<0 || (uint)p.y>2) return false;
            if (p.y==0)
            {
                Vector3 point=new Vector3(p.x*.001f,Valley.Sea,p.z*.001f);
                if (!Valley.Inside(FloorToInt(point.x),Valley.Sea,FloorToInt(point.z))) return false;
                SetHook(point,p.a);
            }
            else
            {
                hookTime=-1;
                int kind=SpeciesForCast(p.a);
                Notify(p.y==1?FishNames[kind]+"   •   +1 "+FishGifts[kind]:"Prise manquée ou sac plein");
            }
            return true;
        }
    }
}
