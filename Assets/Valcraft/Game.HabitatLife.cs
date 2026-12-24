using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        sealed class NestDisplay
        {
            public Transform root;
            public readonly Transform[] sparks=new Transform[9];
            public Transform pond;
            public Mesh water;
            public Material surface;
            public uint revision;
            public ulong low,high;
        }

        void ClearDisplay(NestDisplay fx)
        {
            if (fx==null) return;
            if (fx.root) { fx.root.gameObject.SetActive(false); Destroy(fx.root.gameObject); }
            if (fx.water) Destroy(fx.water);
            if (fx.surface) Destroy(fx.surface);
        }

        NestDisplay BuildDisplay(Vector3Int p,HavenType kind)
        {
            var fx=new NestDisplay();
            fx.root=Part(transform,DragonHabitat.Titles[(int)kind],(Vector3)p+new Vector3(.5f,1,.5f));
            for(int j=0;j<fx.sparks.Length;j++)
            {
                var s=fx.sparks[j]=Part(fx.root,"Éclat",Vector3.zero);
                int tone=HomeTints[(int)kind];
                switch(kind)
                {
                    case HavenType.Garden:
                        Cube(s,j%3==0?0xffdda1:j%3==1?0xffa4c7:0xffe6f4,0,0,0,.12f,.034f,.19f);
                        Cube(s,0xffcb50,0,.019f,.09f,.05f,.04f,.05f,true);
                        break;
                    case HavenType.Glacier:
                        Cube(s,0xe8feff,0,0,0,.045f,.24f,.04f,true);
                        Cube(s,tone,0,0,0,.24f,.045f,.04f,true);
                        break;
                    case HavenType.Volcano:
                        Cube(s,j%3==0?0xff532a:0xffb343,0,0,0,.13f,.24f,.13f,true);
                        Cube(s,0xffed88,0,-.08f,0,.15f,.09f,.15f,true);
                        break;
                    case HavenType.Spire:
                        Cube(s,j%2==0?0xfffbb2:0xb8fcff,0,0,0,.055f,.066f,.52f,true);
                        break;
                    case HavenType.Lagoon:
                        Cube(s,0x4ab4d4,0,0,0,.16f,.16f,.16f);
                        Cube(s,0xcbfff8,.04f,.056f,-.076f,.059f,.058f,.034f,true);
                        break;
                    case HavenType.Moon:
                        Cube(s,0xffedbf,0,0,0,.052f,.32f,.048f,true);
                        Cube(s,tone,0,0,0,.2f,.046f,.06f,true);
                        break;
                    case HavenType.Temple:
                        Cube(s,j%2==0?0x9fe5ff:0xcca6ff,0,0,0,.16f,.28f,.16f,true);
                        Cube(s,0xfff0b5,0,0,0,.18f,.051f,.18f,true);
                        break;
                }
            }
            if (kind==HavenType.Lagoon) RefreshPool(fx,p);
            return fx;
        }

        // A thin animated pool rests on the exposed coral tiles. This cosmetic water
        // does not change the valley's water table, flood buildings or affect swimming.
        void RefreshPool(NestDisplay fx,Vector3Int nest)
        {
            fx.revision=valley.EditVersion;
            ulong low=0,high=0;
            for(int z=-3;z<=3;z++) for(int x=-3;x<=3;x++)
            {
                var cell=nest+new Vector3Int(x,0,z);
                ulong bit=1UL<<((z+3)*7+x+3);
                if (valley.Get(cell)==Block.CoralStone && valley.Get(cell+Vector3Int.up)==Block.Air) high|=bit;
                else if (valley.Get(cell)==Block.Air && valley.Get(cell-Vector3Int.up)==Block.CoralStone) low|=bit;
            }
            if (fx.low==low && fx.high==high) return;
            fx.low=low; fx.high=high;
            if (fx.pond) { fx.pond.gameObject.SetActive(false); Destroy(fx.pond.gameObject); }
            if (fx.water) fx.water.Clear();
            if ((low|high)==0) return;
            var root=fx.pond=Part(fx.root,"Miroir d’eau",Vector3.zero);
            if (!fx.water) fx.water=new Mesh {name="Corail et nénuphars"};
            if (!fx.surface) fx.surface=new Material(Resources.Load<Shader>("TidalGlass"));
            var vertices=new List<Vector3>();
            var faces=new List<int>();
            int lilies=0;
            for(int j=0;j<49;j++)
            {
                if (((low|high)&(1UL<<j))==0) continue;
                float x=j%7-3,z=j/7-3,h=(high&(1UL<<j))==0?-.92f:.08f;
                int first=vertices.Count;
                vertices.Add(new Vector3(x-.5f,h,z-.5f)); vertices.Add(new Vector3(x-.5f,h,z+.5f));
                vertices.Add(new Vector3(x+.5f,h,z+.5f)); vertices.Add(new Vector3(x+.5f,h,z-.5f));
                faces.Add(first);faces.Add(first+1);faces.Add(first+2);
                faces.Add(first);faces.Add(first+2);faces.Add(first+3);
                if (j%5!=1 || lilies++>=5) continue;
                Cube(root,0x52b47d,x,h+.02f,z,.54f,.04f,.46f);
                Cube(root,0x70c685,x,h+.021f,z,.39f,.04f,.62f);
                Cube(root,0xffbce7,x,h+.088f,z,.21f,.1f,.21f);
                Cube(root,0xffda73,x,h+.15f,z,.1f,.07f,.1f,true);
            }
            fx.water.SetVertices(vertices); fx.water.SetTriangles(faces,0);
            root.gameObject.AddComponent<MeshFilter>().sharedMesh=fx.water;
            root.gameObject.AddComponent<MeshRenderer>().sharedMaterial=fx.surface;
        }

        void AnimateHome(int id,Nestling model,float time,float distance)
        {
            var d=Breed(id);
            var kind=DragonHabitat.Favorite(id);
            bool visit=mode==ScreenMode.HabitatVisit && resident==id;
            bool awake=!Night || kind==HavenType.Moon || visit;
            bool show=distance<32*32 || visit;
            if (!show || !InspectHome(id,d.roost).Ready(kind))
            {
                if (model.display!=null) model.display.root.gameObject.SetActive(false);
                return;
            }
            var fx=model.display ??= BuildDisplay(d.roost,kind);
            if (!fx.root.gameObject.activeSelf) fx.root.gameObject.SetActive(true);
            if (kind==HavenType.Lagoon && fx.revision!=valley.EditVersion) RefreshPool(fx,d.roost);
            if (awake)
            {
                float beat=Sin(time*2.35f), rise=.5f+.5f*Sin(time*1.72f);
                float nod=0,yaw=0,bank=0,lift=0,flap=0;
                switch(kind)
                {
                    case HavenType.Garden: nod=17*Max(0,beat); yaw=Sin(time*1.3f)*24; bank=beat*6; break;
                    case HavenType.Glacier: bank=beat*10; lift=.19f*rise; flap=13*Sin(time*3); break;
                    case HavenType.Volcano: nod=-24*rise; flap=rise*23; break;
                    case HavenType.Spire: lift=rise*.74f; bank=beat*14; flap=Sin(time*9)*30; break;
                    case HavenType.Lagoon: nod=beat*18; lift=.15f*rise; yaw=18*Cos(time); break;
                    case HavenType.Moon: nod=-19-8*rise; yaw=29*Sin(time*.87f); lift=.26f*rise; break;
                    case HavenType.Temple: yaw=beat*12; flap=-22*rise; lift=.34f*rise; break;
                }
                model.head.localRotation*=Quaternion.Euler(nod,yaw,0);
                model.body.localRotation*=Quaternion.Euler(0,0,bank);
                if (lift>0)
                {
                    // Absolute target avoids accumulating the offset during interpolation.
                    float y=fx.root.position.y+.18f+lift;
                    var p=model.body.position;
                    if (y>p.y && !player.Blocked(new Vector3(p.x,y,p.z))) model.body.position=new Vector3(p.x,y,p.z);
                }
                for(int w=0;w<2;w++) model.wings[w].localRotation*=Quaternion.Euler(0,0,w==0?-flap:flap);
            }
            for(int j=0;j<fx.sparks.Length;j++)
            {
                float u=Repeat(j*.618f+time*(kind==HavenType.Volcano?.87f:.33f),1);
                float a=j*PI*2/9+time*.71f;
                float radius=1.02f+.62f*(j%3)*.5f;
                float size=Sin(u*PI)*.88f+.1f;
                float spin=180*u;
                var point=new Vector3(Sin(a)*radius,.42f+u*1.4f,Cos(a)*radius);
                switch(kind)
                {
                    case HavenType.Garden: point.y=2.1f*(1-u); spin+=time*88; break;
                    case HavenType.Glacier: point.y=1.88f*(1-u); point.x+=Sin(time*3+j)*.22f; break;
                    case HavenType.Volcano:
                        point=new Vector3(Sin(2.4f*j)*(1.1f-u*.37f),2.1f*u-.23f,Cos(2.4f*j)*(1.1f-u*.37f));
                        spin=0; size*=1-u*.68f; break;
                    case HavenType.Spire:
                        a+=time*1.68f;
                        point=new Vector3(Sin(a)*1.58f,1.8f*u,Cos(a)*1.58f);
                        break;
                    case HavenType.Lagoon:
                        point.y=2.2f*u-.59f; point.x+=Sin(time*2+j)*.18f; size*=.4f+u;break;
                    case HavenType.Moon:
                        point=new Vector3(Sin(a)*1.64f,1.37f+Cos(a)*.75f,Cos(a)*1.44f);
                        spin=0; size=.59f+.23f*Sin(time*4+j);break;
                    case HavenType.Temple:
                        point.y=.75f+Sin(time*2+j*1.41f)*.38f;size=.81f;spin=45;break;
                }
                var spark=fx.sparks[j];
                spark.localPosition=point;
                spark.localRotation=kind==HavenType.Spire ? Quaternion.Euler(0,a*Rad2Deg+90,0) :
                    Quaternion.Euler(0,a*Rad2Deg,spin);
                spark.localScale=Vector3.one*size*(awake?1:.45f);
            }
        }
    }
}
