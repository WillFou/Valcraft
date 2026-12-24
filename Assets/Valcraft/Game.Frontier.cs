using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] FrontNames={"","Hameau des confins","Dédale des confins","Sanctuaire des astres","Territoire sauvage"};
        Transform farActors;
        Nestling wandering;
        Transform[] settlers;
        Vector2Int activeSite;
        bool inGrove;
        void ClearFrontier()
        {
            if (farActors) { farActors.gameObject.SetActive(false); Destroy(farActors.gameObject); }
            farActors=null;
            wandering=null;
            settlers=null;
        }

        void FrontierLife()
        {
            var feet=player.State.feet;
            int x=FloorToInt(feet.x),z=FloorToInt(feet.z);
            bool grove=valley.MoonGrove(x,z);
            if (grove && !inGrove) Notify("Forêt des lunes   •   Clairière luminescente");
            inGrove=grove;
            if (!valley.FindOutpost(x,z,115,out var p))
            {
                if (farActors) ClearFrontier();
                return;
            }
            var origin=new Vector3(p.x+.5f,p.y+1,p.z+.5f);
            if (!farActors || activeSite.x!=p.x || activeSite.y!=p.z)
            {
                ClearFrontier();
                activeSite=new Vector2Int(p.x,p.z);
                farActors=Part(transform,"Voyage",Vector3.zero);
                Notify(FrontNames[(int)p.kind]+"   •   X "+p.x+"   Z "+p.z);
                if (p.kind==Valley.Place.Dragon)
                {
                    wandering=new Nestling();
                    BuildDragon(1+(p.style/4)%12,out wandering.body,out wandering.head,wandering.wings,wandering.tail,true);
                    wandering.body.SetParent(farActors,false);
                    wandering.body.localScale=Vector3.one*1.7f;
                }
                if (p.kind==Valley.Place.Village)
                {
                    settlers=new Transform[2];
                    for (int k=0;k<2;k++)
                    {
                        settlers[k]=BuildVillager(k+2*((p.style/4)%3),origin);
                        settlers[k].SetParent(farActors,false);
                    }
                }
            }
            float t=Time.time;
            if (settlers!=null)
            {
                for (int i=0;i<2;i++)
                {
                    Vector3 spot=origin+new Vector3(i==0?-2:2,0,0);
                    var cell=Vector3Int.FloorToInt(spot);
                    bool clear=valley.Passage(cell) && valley.Passage(cell+Vector3Int.up) && !valley.Passage(cell+Vector3Int.down);
                    if (settlers[i].gameObject.activeSelf!=clear) settlers[i].gameObject.SetActive(clear);
                    Vector3 offset=feet-spot;
                    settlers[i].SetPositionAndRotation(spot+Vector3.up*(.022f+.022f*Sin(t*2+i)),
                        Quaternion.Euler(0,Atan2(offset.x,offset.z)*Rad2Deg,0));
                }
            }
            if (wandering==null) return;
            float a=t*.38f;
            Vector3 delta=new Vector3(Cos(a)*14,10+Sin(a*2)*2,Sin(a)*14);
            wandering.body.SetPositionAndRotation(origin+delta,Quaternion.Euler(-8*Cos(2*a),-a*Rad2Deg,12));
            wandering.head.localRotation=Quaternion.Euler(12,Sin(a*3)*13,0);
            for (int i=0;i<2;i++) wandering.wings[i].localRotation=Quaternion.Euler(0,0,(1-2*i)*Sin(t*4.5f)*33);
            for (int i=0;i<5;i++) wandering.tail[i].localRotation=Quaternion.Euler(4,8+Sin(a*4-i*.62f)*10,0);
        }
    }
}
