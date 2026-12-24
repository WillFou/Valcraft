using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] Biomes={"Désert des dunes","Terres volcaniques","Royaume enneigé","Forêt enchantée","Îles tropicales"};
        static readonly int[] BiomeColors={0xf2bc59,0xff714b,0x88deff,0xd78aff,0x55dfb4};
        static readonly string[] Secrets={
            "Au nord de l’oasis, cherche l’entrée de la pyramide.",
            "Un autel veille au nord-est du cratère.",
            "Au nord du lac gelé, explore la grotte bleue.",
            "Quatre champignons illuminent une clairière.",
            "Une épave dépasse du sable au nord de l’île."
        };
        static readonly int[] Affinities={4,1,2,3,0};
        int destination,lastRegion=-1;
        bool Visited(int id) => (player.State.visited & (1<<id))!=0;
        int CurrentRegion => valley.Region(FloorToInt(player.State.feet.x),FloorToInt(player.State.feet.z));

        void VisitBiome()
        {
            if (valley.Seed==0) return;
            int id=CurrentRegion;
            if (id!=lastRegion)
            {
                lastRegion=id;
                if (id>=0)
                {
                    bool fresh=!Visited(id);
                    player.State.visited|=1<<id;
                    Notify(Biomes[id]+(fresh?"   •   Voyage débloqué !":""));
                    dirty=true;
                }
            }
            Wildlife(id);
        }

        void OpenRegions()
        {
            mode=ScreenMode.Regions;
            if (CurrentRegion>=0) destination=CurrentRegion;
        }

        void RegionsInput()
        {
            if (MapPressed) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.Escape)) { OpenMap(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void Travel()
        {
            var s=player.State;
            var target=valley.Landing(destination);
            if (!Visited(destination))
            {
                s.markerX=target.x;
                s.markerZ=target.y;
                s.marked=true;
                dirty=true;
                Play();
                Notify("Suis le repère doré vers "+Biomes[destination]);
                return;
            }
            for (int i=0;i<=121;i++)
            {
                int x=target.x+(i==0?0:(i-1)%11-5),z=target.y+(i==0?0:(i-1)/11-5);
                int y=valley.GroundTop(x,z);
                var ground=valley.Get(x,y,z);
                if (y<Valley.Sea || ground==Block.Magma || ground==Block.Cactus || ground==Block.Pine ||
                    ground==Block.Blossom || ground==Block.GlowCap || Valley.Furnishing(ground)) continue;
                var point=new Vector3(x+.5f,y+1.01f,z+.5f);
                if (player.Blocked(point)) continue;
                player.Home();
                s.feet=point;
                s.pitch=0;
                s.yaw=Atan2(valley.Centers[destination].x-x,valley.Centers[destination].y-z)*Rad2Deg;
                if (s.markerX==target.x && s.markerZ==target.y) s.marked=false;
                skyDestination=0;
                guiding=false;
                RestDragon();
                Survey();
                VisitBiome();
                dirty=true;
                Play();
                SaveNow();
                return;
            }
            Play();
            Notify("Aucun point d’arrivée libre");
        }

        void DrawRegions()
        {
            float x=mid-376;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(x+12,98,8,Gold);
            Text(x+36,97,"BIOMES ET VOYAGES",26,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+79,78,153,39),"Carte",MenuAction.Map);
            CraftButton(new Rect(mid+241,78,135,39),"Fermer [M]",MenuAction.Play);
            for (int i=0;i<5;i++)
            {
                float y=145+i*87;
                var row=new Rect(x,y,286,75);
                buttons.Add((row,MenuAction.Destination,i));
                if (destination==i) Frame(x-2,y-2,290,79,Gold);
                Frame(x,y,286,75,RGB(row.Contains(overlay.Pointer)?0x35546a:0x0e2234));
                overlay.Rectangle(new Rect(x+10,y+13,49,49),icons[(int)Block.Cactus+i-1],Color.white);
                Text(x+72,y+23,Biomes[i],18,RGB(BiomeColors[i]),TextAnchor.MiddleLeft);
                Text(x+72,y+51,CurrentRegion==i?"Tu es ici":Visited(i)?"Voyage disponible":"À explorer",15,Visited(i)?Mint:Soft,TextAnchor.MiddleLeft);
            }
            var p=valley.Landing(destination);
            float c=mid+154;
            Frame(c-222,145,444,423,RGB(0x0e2234));
            Text(c,180,Biomes[destination],23,RGB(BiomeColors[destination]));
            DragonPortrait(c-55,203,Affinities[destination],4);
            Text(c,329,Races[Affinities[destination]]+"   •   Recharge accélérée",17,Mint);
            Text(c,370,"Ressource   •   "+Names[(int)Block.Cactus+destination],17,Cream);
            Text(c,407,Secrets[destination],15,Gold);
            Text(c,431,NatureHabitatNames[destination]+" • "+NatureAnimalNames[destination],14,Mint);
            Text(c,453,$"Arrivée    X  {p.x}      Z  {p.y}",16,Soft);
            CraftButton(new Rect(c-166,486,332,52),Visited(destination)?"Voyager ici":"Placer un repère",MenuAction.Travel,true,true);
            Text(mid,615,"Rejoins une région une première fois pour débloquer le voyage rapide.",17,Soft);
        }

        readonly Transform[] flock=new Transform[7];
        readonly Transform[,] feathers=new Transform[7,2];
        int flockRegion=-1;
        void Wildlife(int id)
        {
            if (flockRegion!=id)
            {
                flockRegion=id;
                for (int i=0;i<flock.Length;i++)
                {
                    if (flock[i]) { flock[i].gameObject.SetActive(false); Destroy(flock[i].gameObject); }
                    if (id<0) continue;
                    bool insect=id==0 || id==3;
                    int tint=BiomeColors[id];
                    var body=flock[i]=Part(transform,insect?"Papillon":"Oiseau",Vector3.zero);
                    body.localScale=Vector3.one*(insect?.58f:1.15f);
                    Cube(body,insect?0x282245:id==2?0xf9fcff:tint,0,0,0,.24f,.24f,.66f);
                    Cube(body,0xffb33e,0,.01f,.4f,.12f,.09f,.18f);
                    for (int side=0;side<2;side++)
                    {
                        int sign=side*2-1;
                        var wing=feathers[i,side]=Part(body,"Aile",new Vector3(.1f*sign,0,0));
                        Cube(wing,tint,.31f*sign,0,0,.62f,.09f,.38f);
                        Cube(wing,insect?0x6dfcf5:id==4?0xff764c:0x403253,.67f*sign,0,-.08f,.24f,.08f,.29f);
                        Cube(body,0x201c2b,.112f*sign,.05f,.24f,.05f,.05f,.05f);
                    }
                }
            }
            if (id<0) return;
            var origin=valley.Landing(id);
            if ((player.State.feet-new Vector3(origin.x,player.State.feet.y,origin.y)).sqrMagnitude>80*80)
            {
                foreach (var t in flock) t.gameObject.SetActive(false);
                return;
            }
            for (int i=0;i<flock.Length;i++)
            {
                var t=flock[i];
                float a=i*2.7f+wingTime*.054f,r=5+i*1.6f;
                float x=origin.x+Sin(a)*r,z=origin.y+Cos(a)*r;
                float y=Max(17,valley.GroundTop(FloorToInt(x),FloorToInt(z)))+3+Sin(a*5);
                if (t.gameObject.activeSelf && t.position.y>1) y=Max(y-1,MoveTowards(t.position.y,y,Time.deltaTime*6));
                t.gameObject.SetActive(true);
                t.SetPositionAndRotation(new Vector3(x,y,z),Quaternion.Euler(0,90+a*Rad2Deg,0));
                for (int j=0;j<2;j++) feathers[i,j].localRotation=Quaternion.Euler(0,0,(2*j-1)*Sin(wingTime*2+i)*42);
            }
        }
    }
}
