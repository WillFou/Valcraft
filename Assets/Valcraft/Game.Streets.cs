using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class StreetActor
        {
            public Transform root;
            public Transform[] joints;
            public TownFigure figure;
        }
        Valley.TownDay townDay;
        StreetActor[] locals;
        Transform neighbourhood;
        readonly List<Mesh> streetMeshes=new();
        readonly Transform[] shutters=new Transform[4];
        readonly List<Transform> chimneys=new();

        void LeaveTown()
        {
            if (neighbourhood)
            {
                neighbourhood.gameObject.SetActive(false);
                Destroy(neighbourhood.gameObject);
            }
            foreach (var mesh in streetMeshes) if (mesh) Destroy(mesh);
            streetMeshes.Clear();
            chimneys.Clear();
            System.Array.Clear(shutters,0,shutters.Length);
            locals=null; townDay=null; neighbourhood=null; nearTown=-1;
            conversation=-1; orderProps[0]=orderProps[1]=null;
        }
        Mesh StreetMesh(DragonGeometry shape,string label)
        {
            var mesh=JointMesh(shape,label);
            streetMeshes.Add(mesh);
            return mesh;
        }
        void Dress(Transform part,Mesh mesh)
        {
            part.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial=flyerMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        StreetActor BuildLocal(Citizen local)
        {
            var figure=new TownFigure(local);
            var root=Part(neighbourhood,local.name,Vector3.zero);
            root.localScale=Vector3.one*figure.scale;
            var parts=new Transform[figure.pivots.Length];
            for(int j=0;j<parts.Length;j++)
            {
                var joint=parts[j]=Part(root,"Articulation "+j,figure.pivots[j]);
                var shape=new DragonGeometry();
                foreach(var b in figure.boxes) if(b.joint==j)
                    shape.Box(b.center,b.size.x,b.size.y,b.size.z,b.color,false,b.glow);
                Dress(joint,StreetMesh(shape,local.name));
            }
            return new StreetActor{figure=figure,root=root,joints=parts};
        }
        void EnterTown(int id)
        {
            nearTown=id;
            EnsureFlyerMaterial();
            townDay=new Valley.TownDay(valley,id);
            var t=townDay.town;
            neighbourhood=Part(trailRoot,t.Name,Vector3.zero);
            locals=new StreetActor[townDay.people.Count];
            // Four batches light up in succession, without changing the saved blocks.
            var origin=new Vector3(t.x,t.floor,t.z);
            for (int j=0;j<4;j++)
            {
                var glass=new DragonGeometry();
                foreach(var p in townDay.windows)
                {
                    if (WindowCircuit(p)!=j || !valley.Natural(p) || !valley.Natural(p+Vector3Int.up)) continue;
                    glass.Box((Vector3)p-origin+new Vector3(.5f,1,.5f),1.014f,1.98f,1.014f,
                        j%2==0?0xffb451:0xffce73,false,true);
                }
                if(glass.indices.Count==0) continue;
                shutters[j]=Part(neighbourhood,"Fenêtres",origin);
                Dress(shutters[j],StreetMesh(glass,"Fenêtres"));
            }
            if(townDay.chimneys.Count==0) return;
            var puff=new DragonGeometry();
            puff.Box(Vector3.zero,1,.86f,1,0xc0b8b0,false,false);
            puff.Box(new Vector3(.38f,.28f,.12f),.64f,.58f,.78f,0xded5bb,false,false);
            var smoke=StreetMesh(puff,"Fumée");
            foreach(var p in townDay.chimneys)
            {
                if(!valley.Natural(p+Vector3Int.down)) continue;
                var column=Part(neighbourhood,"Cheminée",StandAt(p));
                chimneys.Add(column);
                for(int j=0;j<3;j++) Dress(Part(column,"Volute",Vector3.zero),smoke);
            }
        }

        static int WindowCircuit(Vector3Int p)=>((p.x>>2)+(p.z>>2)+p.y/5)&3;
        void StreetEffects(float time,Vector3 feet)
        {
            for(int i=0;i<shutters.Length;i++)
                if(shutters[i] && shutters[i].gameObject.activeSelf!=Valley.TownDay.Lit(time,i))
                    shutters[i].gameObject.SetActive(!shutters[i].gameObject.activeSelf);
            for(int i=0;i<chimneys.Count;i++)
            {
                var stack=chimneys[i];
                bool close=(stack.position-feet).sqrMagnitude<78*78;
                if(stack.gameObject.activeSelf!=close) stack.gameObject.SetActive(close);
                if(!close) continue;
                for(int j=0;j<3;j++)
                {
                    var q=stack.GetChild(j);
                    float u=Repeat(.245f*time+i*.318f+j/3f,1);
                    q.localPosition=new Vector3((1+.42f*Sin(time+i))*u*u*2,.19f+4.4f*u,.34f*u*Sin(time+u*5));
                    q.localScale=Vector3.one*((.28f+.81f*u)*Clamp01((1-u)*4));
                }
            }
        }

        void AnimateTowns()
        {
            var s=player.State;
            var feet=s.feet;
            int x=FloorToInt(feet.x),z=FloorToInt(feet.z);
            int id=valley.TownAt(x,z);
            if(id>=0 && Abs(feet.y-valley.Towns[id].floor)>108) id=-1;
            if(id!=nearTown)
            {
                LeaveTown();
                if(id>=0) EnterTown(id);
            }
            if(id<0) return;
            var t=townDay.town;
            if(!KnownTown(id) && Abs(feet.y-t.floor)<50 && t.Range(x,z)<=t.Radius)
            {
                s.townsSeen|=1<<id;
                townFocus=id;
                dirty=true;
                Notify(t.Name+"   •   Site protégé   •   F2 pour parler ou troquer");
            }
            StreetEffects(s.elapsed,feet);
            OrderVisual(s);
            int budget=3;
            for(int i=0;i<locals.Length;i++)
            {
                var c=townDay.people[i];
                var pose=c.At(s.elapsed);
                var actor=locals[i];
                Vector3 pos=pose.point+new Vector3(.5f,.01f,.5f);
                Vector3 toPlayer=feet-pos;
                float distance=toPlayer.sqrMagnitude;
                bool active=pose.Visible && distance<90*90;
                if (active)
                {
                    var p=Vector3Int.FloorToInt(pos);
                    active=valley.Passage(p) && valley.Passage(p+Vector3Int.up) && !valley.Passage(p+Vector3Int.down);
                }
                if (!active)
                {
                    if(actor!=null && actor.root.gameObject.activeSelf) actor.root.gameObject.SetActive(false);
                    continue;
                }
                if(actor==null)
                {
                    if (budget<=0 && distance>12*12) continue;
                    actor=locals[i]=BuildLocal(c);
                    budget--;
                }
                bool wake=!actor.root.gameObject.activeSelf;
                if (wake) actor.root.gameObject.SetActive(true);
                if (!testing && !wake && distance>42*42 && (Time.frameCount+i)%3!=0 && actor.root.position!=Vector3.zero) continue;
                float yaw=pose.speed==0 && distance<4*4 ? Atan2(toPlayer.x,toPlayer.z)*Rad2Deg:pose.yaw;
                var rot=Quaternion.Euler(0,yaw,0);
                if (!wake && (actor.root.position-pos).sqrMagnitude<2f)
                    rot=Quaternion.RotateTowards(actor.root.rotation,rot,Time.deltaTime*(distance>42*42?1450:490));
                actor.root.SetPositionAndRotation(pos+Vector3.up*actor.figure.Bob(pose,s.elapsed),rot);
                for(int j=1;j<actor.joints.Length;j++)
                    actor.joints[j].localRotation=Quaternion.Euler(actor.figure.Turn(j,pose,s.elapsed));
            }
        }
    }
}
