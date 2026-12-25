using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        Transform trailRoot;
        readonly Transform[] inhabitants=new Transform[6];
        readonly Transform[] wildEggs=new Transform[2];
        readonly Nestling[] wildGuardians=new Nestling[2];

        void ResetRouteActors()
        {
            if (trailRoot)
            {
                trailRoot.gameObject.SetActive(false);
                Destroy(trailRoot.gameObject);
            }
            System.Array.Clear(inhabitants,0,inhabitants.Length);
            System.Array.Clear(wildEggs,0,wildEggs.Length);
            System.Array.Clear(wildGuardians,0,wildGuardians.Length);
            trailRoot=null;
            ClearWagons();
            LeaveTown();
            ClearFrontier();
            inGrove=false;
        }

        Transform BuildVillager(int id,Vector3 position)
        {
            var root=Part(trailRoot,Locals[id],position);
            bool merchant=id%2==1;
            int tunic=merchant?0x177c80:GlyphColors[id/2];
            int skin=id==1 || id==4?0xbf7850:0xffc28a;
            int hair=id<2?0x643a28:id<4?0x363046:0xaf5629;
            for (int s=-1;s<=1;s+=2)
            {
                Cube(root,0x243650,.15f*s,.25f,0,.26f,.49f,.31f);
                Cube(root,0x50322c,.15f*s,.09f,.04f,.28f,.18f,.39f);
                Cube(root,tunic,.39f*s,.86f,0,.17f,.49f,.3f);
                Cube(root,skin,.39f*s,.56f,0,.16f,.18f,.27f);
                Cube(root,0x2a2335,.14f*s,1.39f,.342f,.085f,.115f,.04f);
                Cube(root,0xffffff,.14f*s,1.43f,.367f,.034f,.036f,.012f,true);
                Cube(root,hair,.326f*s,1.52f,-.04f,.065f,.26f,.55f);
            }
            Cube(root,tunic,0,.8f,0,.63f,.73f,.43f);
            Cube(root,0x6a3926,0,.61f,0,.65f,.14f,.46f);
            Cube(root,0xffcb58,0,.61f,.25f,.16f,.16f,.05f);
            Cube(root,skin,0,1.42f,0,.65f,.59f,.65f);
            Cube(root,0xa4473a,0,1.24f,.337f,.14f,.04f,.035f);
            Cube(root,hair,0,1.7f,0,.69f,.18f,.71f);
            Cube(root,hair,0,1.49f,-.29f,.69f,.52f,.16f);
            if (merchant)
            {
                Cube(root,0xe5a44c,0,1.81f,0,1.05f,.095f,.96f);
                Cube(root,0xffda73,0,1.97f,0,.71f,.24f,.65f);
                Cube(root,tunic,0,1.9f,0,.735f,.085f,.68f);
                Cube(root,0xf5ebca,0,.85f,.24f,.43f,.53f,.04f);
            }
            else
            {
                Cube(root,0xffe6a3,0,1.12f,0,.69f,.14f,.5f);
                Cube(root,0xffd24c,0,2.38f,0,.12f,.35f,.12f,true);
                Cube(root,0xffd24c,0,2.08f,0,.12f,.12f,.12f,true);
            }
            return root;
        }

        void BuildWildPair(int id,Vector3 origin)
        {
            var model=wildGuardians[id]=new Nestling();
            BuildDragon(11+id,out model.body,out model.head,model.wings,model.tail,true);
            model.body.SetParent(trailRoot,false);
            var egg=wildEggs[id]=Part(trailRoot,"Œuf sauvage",origin);
            for (int k=0;k<7;k++)
            {
                float width=1.04f-Abs(k-2.5f)*.18f;
                Cube(egg,Scales[11+id,k==3?3:k%2==0?0:2],0,.1f+k*.18f,0,width,.19f,width,k==3);
            }
            for (int i=0;i<8;i++)
            {
                var branch=Part(egg,"Brindille",Vector3.zero);
                branch.localRotation=Quaternion.Euler(0,45*i,0);
                Cube(branch,0x996340,0,.16f,.74f,.67f,.23f,.16f);
            }
        }

        void AnimateRoute()
        {
            if (lanOptions!=null) return;
            if (!trailRoot) trailRoot=Part(transform,"Route des sources",Vector3.zero);
            FrontierLife();
            AnimateTowns();
            DriveCaravans();
            AnimateNoirecime();
            float time=Time.time;
            for (int i=0;i<inhabitants.Length;i++)
            {
                var p=StandAt(valley.Havens[i/2].Person(i%2));
                var delta=player.State.feet-p;
                if (delta.sqrMagnitude>64*64)
                {
                    if (inhabitants[i]) inhabitants[i].gameObject.SetActive(false);
                    continue;
                }
                if (!inhabitants[i]) inhabitants[i]=BuildVillager(i,p);
                var npc=inhabitants[i];
                if (!npc.gameObject.activeSelf) npc.gameObject.SetActive(true);
                npc.position=p+Vector3.up*(.025f+.025f*Sin(2.4f*time+i));
                float yaw=delta.sqrMagnitude<100?Atan2(delta.x,delta.z)*Rad2Deg:180+Sin(time*.7f+i)*18;
                npc.rotation=Quaternion.Euler(0,yaw,0);
            }
            for (int i=0;i<2;i++)
            {
                Vector3 p=StandAt(valley.Aeries[i]);
                float dist=(player.State.feet-p).sqrMagnitude;
                if (dist>85*85)
                {
                    if (wildEggs[i]) wildEggs[i].gameObject.SetActive(false);
                    if (wildGuardians[i]!=null) wildGuardians[i].body.gameObject.SetActive(false);
                    continue;
                }
                if (wildGuardians[i]==null) BuildWildPair(i,p);
                var model=wildGuardians[i];
                if (!model.body.gameObject.activeSelf) model.body.gameObject.SetActive(true);
                if (wildEggs[i].gameObject.activeSelf==Breed(i+11).found)
                    wildEggs[i].gameObject.SetActive(!Breed(i+11).found);
                float t=.48f*time+i*PI;
                float r=3+Clamp01((Sqrt(dist)-5)/12)*2;
                Vector3 offset=new Vector3(Cos(t)*r,3.8f+Sin(t*2)*.75f,Sin(t)*r);
                model.body.SetPositionAndRotation(p+offset,Quaternion.Euler(-8*Cos(2*t),-t*Rad2Deg,Sin(t)*9));
                model.body.localScale=Vector3.one*1.14f;
                model.head.localRotation=Quaternion.Euler(dist<36?22:5,Sin(t*3)*11,0);
                for (int j=0;j<2;j++) model.wings[j].localRotation=Quaternion.Euler(0,0,(j==0?-1:1)*Sin(time*5.2f)*36);
                for (int j=0;j<5;j++) model.tail[j].localRotation=Quaternion.Euler(4,8+Sin(t*4-j*.57f)*12,0);
            }
        }
    }
}
