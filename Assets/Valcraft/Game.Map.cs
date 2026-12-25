using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;
using static Valcraft.Valley;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] CompassLabels={"N","E","S","O"};
        const int MapPixels=512;
        readonly Color32[] chart=new Color32[MapPixels*MapPixels];
        Texture2D mapTexture;
        int span,mapLeft,mapBottom,surveyX,surveyZ;
        string regionCaption;
        readonly System.Collections.Generic.List<Outpost> chartSites=new();
        bool nearOuterLimit;
        WorldAtlas AtlasData => player.State.atlas;
        int discovered => AtlasData.Count;
        Rect MapArea => new Rect(mid-380,133,MapPixels,MapPixels);
        bool Explored(int x,int z) => AtlasData.Seen(x,z);

        void ResetMap()
        {
            player.State.atlas ??= WorldAtlas.Read(player.State.explored);
            span=256;
            surveyX=surveyZ=peerSurveyX=peerSurveyZ=-100;
            nearOuterLimit=false;
            pendingMap.Clear();
            queuedMap.Clear();
        }

        // Match the HUD's ground distance. A dragon flying over the target also arrives.
        void CheckArrival()
        {
            var s=player.State;
            if (!s.marked || (Coop && !lanOptions.host)) return;
            if (!Valcraft.Waypoint.Arrived(s,Coop && lanPeerPresent,lanPeerFeet)) return;
            dirty=true;
            if (Coop && ConnectedCoop) LanSend(BeaconPacket());
        }

        int peerSurveyX,peerSurveyZ;
        void Survey()
        {
            SurveyAt(player.State.feet,ref surveyX,ref surveyZ);
            bool edge=surveyX==0 || surveyZ==0 || surveyX==Across-1 || surveyZ==Across-1;
            if (edge && !nearOuterLimit) Notify("Limite du monde   •   Fais demi-tour");
            nearOuterLimit=edge;
        }
        void SurveyAt(Vector3 p,ref int lastX,ref int lastZ)
        {
            int x=(FloorToInt(p.x)-MinCoord)/Chunk,z=(FloorToInt(p.z)-MinCoord)/Chunk;
            if (lastX==x && lastZ==z) return;
            lastX=x; lastZ=z;
            for (int a=Max(0,x-6);a<=Min(Across-1,x+6);a++)
            for (int b=Max(0,z-6);b<=Min(Across-1,z+6);b++)
            {
                if ((a-x)*(a-x)+(b-z)*(b-z)>36 || Explored(a,b)) continue;
                int id=a*Across+b;
                AtlasData.Merge(id>>5,1<<(id&31));
                if (Coop && lanOptions.host) QueueMap(id>>5);
                dirty=true;
            }
        }

        void OpenMap()
        {
            Survey();
            mode=ScreenMode.Map;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            PaintMap();
            SaveNow();
        }

        void ZoomMap()
        {
            span=span==256 ? 768 : span==768 ? OldSize : span==OldSize ? Size : 256;
            PaintMap();
        }

        void Mark(Vector2 point)
        {
            var rect=MapArea;
            var state=player.State;
            state.markerX=Clamp(mapLeft+FloorToInt((point.x-rect.x)*span/MapPixels),MinCoord,Limit-1);
            state.markerZ=Clamp(mapBottom+FloorToInt((rect.yMax-point.y)*span/MapPixels),MinCoord,Limit-1);
            foreach (var site in chartSites)
                if (site.Range(state.markerX,state.markerZ)<=Max(2,6*span/MapPixels))
                {
                    state.markerX=site.x; state.markerZ=site.z;
                    break;
                }
            state.markerOrigin=0; state.marked=dirty=true;
        }

        void GuideLowland(Vector2Int pin)
        {
            var state=player.State;
            state.markerX=pin.x;
            state.markerZ=pin.y;
            state.markerOrigin=0; state.marked=dirty=true;
            Play();
        }

        void MapInput()
        {
            if (MapPressed || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (lanOptions==null && Input.GetKeyDown(KeyCode.R)) { OpenNoirecime(); return; }
            if (lanOptions==null && Input.GetKeyDown(KeyCode.D)) {OpenEscorts();return;}
            if (lanOptions==null && Input.GetKeyDown(KeyCode.P)) {OpenRenown(nearTown>=0?nearTown:townFocus);return;}
            if (lanOptions==null && Input.GetKeyDown(KeyCode.N))
            {
                OpenOrders(player.State.order>0?TownOrders.Place(player.State.order):nearTown>=0?nearTown:townFocus);
                return;
            }
            if (lanOptions==null && Input.GetKeyDown(KeyCode.C)) { OpenTownBook(); return; }
            if (Input.GetKeyDown(KeyCode.G)) { GuideLowland(valley.MeadowCentre); return; }
            if (Input.GetKeyDown(KeyCode.E)) { GuideLowland(valley.FishingBank); return; }
            if (Input.GetKeyDown(KeyCode.L)) { OpenExpeditions(); return; }
            if (Input.GetMouseButtonUp(0))
            {
                var point=overlay.ToUI(Input.mousePosition);
                if (MapArea.Contains(point)) Mark(point);
                else ClickMenu(point);
            }
            if (Input.GetMouseButtonUp(1)) { player.State.marked=false; dirty=true; }
            if (Input.GetKeyDown(KeyCode.Tab)) ZoomMap();
        }

        void PaintMap()
        {
            if (!mapTexture) mapTexture=new Texture2D(MapPixels,MapPixels,TextureFormat.RGBA32,false)
                { filterMode=FilterMode.Point, wrapMode=TextureWrapMode.Clamp };
            var p=player.State.feet;
            mapLeft=Clamp(FloorToInt(p.x)-span/2,MinCoord,Limit-span);
            mapBottom=Clamp(FloorToInt(p.z)-span/2,MinCoord,Limit-span);
            chartSites.Clear();
            if (span==Size)
            {
                PaintAtlas();
                mapTexture.SetPixels32(chart);
                mapTexture.Apply(false);
                return;
            }
            // Use the same 2048-square province for progress throughout a flight.
            // The original map (from -928 to 1119) is province 0,0.
            int rx=(FloorToInt(p.x)-OldMin)>>11, rz=(FloorToInt(p.z)-OldMin)>>11;
            int x0=OldMin+rx*OldSize,z0=OldMin+rz*OldSize,seen=0,total=0;
            for (int x=Max(x0,MinCoord);x<Min(x0+OldSize,Limit);x+=Chunk)
            for (int z=Max(z0,MinCoord);z<Min(z0+OldSize,Limit);z+=Chunk)
            {
                total++;
                if (Explored((x-MinCoord)>>4,(z-MinCoord)>>4)) seen++;
            }
            regionCaption=$"{100f*seen/Max(1,total):0.0} % de la province";
            for (int tx=mapLeft>>9;tx<=(mapLeft+span-1)>>9;tx++)
            for (int tz=mapBottom>>9;tz<=(mapBottom+span-1)>>9;tz++)
                if (valley.FindOutpost(tx*512+256,tz*512+256,128,out var site) &&
                    (uint)(site.x-mapLeft)<span && (uint)(site.z-mapBottom)<span &&
                    Explored((site.x-MinCoord)>>4,(site.z-MinCoord)>>4)) chartSites.Add(site);
            int step=span==256?2:1;
            for (int j=0;j<MapPixels;j+=step)
            {
                int prev=-1;
                for (int i=0;i<MapPixels;i+=step)
                {
                    int x=mapLeft+i*span/MapPixels,z=mapBottom+j*span/MapPixels;
                    Color c;
                    if (!Explored((x-MinCoord)/Chunk,(z-MinCoord)/Chunk))
                    {
                        c=RGB(((x-MinCoord)/32+(z-MinCoord)/32)%2==0?0x19354b:0x1b394f);
                        prev=-1;
                    }
                    else
                    {
                        int h=valley.Relief(x,z,out var shape);
                        c=RGB(h<12?0x166590:h<Sea-1?0x229fc0:h<=18?0xeed590:
                            shape==Landscape.Plain?0x9ac95d:shape==Landscape.ValleyFloor?0x61b582:
                            h<34?0x579760:h<45?0x327e5a:h<53?0xad9b72:h<70?0x8794a2:0xe9f7fe);
                        int biome=valley.Region(x,z);
                        if (biome>=0 && h>=Sea) c=Color.Lerp(c,RGB(BiomeColors[biome]),.63f);
                        float relief=prev<0?1:Clamp(1+(h-prev)*.055f,.73f,1.19f);
                        c*=relief*(.96f+.015f*(Hash(x,z)%5));
                        prev=h;
                    }
                    c.a=1;
                    for (int a=0;a<step;a++)
                    for (int b=0;b<step;b++) chart[(j+b)*MapPixels+i+a]=c;
                }
            }
            mapTexture.SetPixels32(chart);
            mapTexture.Apply(false);
        }

        void PaintAtlas()
        {
            regionCaption=discovered+" secteurs";
            Color32 empty=RGB(0x19354b), grid=RGB(0x234258), known=RGB(0x4ab79d);
            for (int j=0;j<MapPixels;j++)
            for (int i=0;i<MapPixels;i++)
                chart[j*MapPixels+i]=(j%16==0 || i%16==0) ? grid : empty;
            // Each overview pixel summarizes 8 × 8 sectors. Preserve thin flight paths.
            foreach (int word in AtlasData.Keys)
            {
                int mask=AtlasData.Mask(word);
                for (int k=0;k<32;k+=8)
                {
                    if (((mask>>k)&255)==0) continue;
                    int id=word*32+k;
                    chart[(id%Across/8)*MapPixels+id/Across/8]=known;
                }
            }
        }

        Vector2 MarkerDelta => new Vector2(player.State.markerX+.5f-player.State.feet.x,player.State.markerZ+.5f-player.State.feet.z);

        void MapHud()
        {
            if (!shortcutsHidden)
            {
                Frame(20,274,219,35,Glass);
                Frame(26,279,25,25,Mint);
                Text(38,291,"M",16,Ink);
                Text(86,291,"Carte",15,Cream);
                Frame(129,279,25,25,Mint);
                Text(141,291,"L",16,Ink);
                Text(194,291,"Carnet",15,Cream);
            }
            if (!player.State.marked) return;
            var delta=MarkerDelta;
            var state=player.State;
            bool meadow=state.markerX==valley.MeadowCentre.x && state.markerZ==valley.MeadowCentre.y;
            bool bank=state.markerX==valley.FishingBank.x && state.markerZ==valley.FishingBank.y;
            Vector2 headingTarget=delta;
            // On foot near home the straight line crosses the mine. Follow its southern side.
            if (meadow && !state.flying && !state.riding && !state.balloon &&
                state.feet.x<=valley.StartCell.x+8 && state.feet.x>valley.MeadowCentre.x+14 &&
                Abs(state.feet.z-valley.MeadowPath(state.feet.x))<11)
            {
                float nextX=state.feet.x-12;
                headingTarget=new Vector2(-12,valley.MeadowPath(nextX-.5f)+.5f-state.feet.z);
            }
            int goal=lanOptions==null?GuidedMarket():-1;
            if(goal>=0 && !state.flying && !state.balloon && !state.riding)
            {
                int px=FloorToInt(state.feet.x),pz=FloorToInt(state.feet.z);
                var e=valley.StreetAt(px,pz,4,out int d,out _);
                if(e!=null && Abs(e.Level(valley,d)+1-state.feet.y)<5)
                {
                    int dir=e.Towards(goal);
                    var node=dir>0?e.b:e.a;
                    if((dir>0?e.length-d:d)<=3)
                    {
                        foreach(var step in node.lanes)
                            if(step.Other(node).distance[goal]<node.distance[goal]) {e=step;dir=e.Towards(goal);d=dir>0?0:e.length;break;}
                    }
                    int next=Clamp(d+dir*10,0,e.length);
                    if(node!=valley.Roads.gates[goal] || node.distance[goal]+Abs(node.x-px)+Abs(node.z-pz)>4)
                        headingTarget=new Vector2(e.X(next)+.5f-state.feet.x,e.Z(next)+.5f-state.feet.z);
                }
            }
            float angle=DeltaAngle(state.yaw,Atan2(headingTarget.x,headingTarget.y)*Rad2Deg);
            string way=delta.magnitude<5?"Sur place":Abs(angle)<12?"Tout droit":angle>0?"À droite":"À gauche";
            string label=state.order!=0 && state.markerOrigin==3?"Mission":meadow?"Grande prairie":bank?"Étang":"Repère";
            for (int i=0;i<Biomes.Length;i++)
            {
                var point=valley.Landing(i);
                if (player.State.markerX==point.x && player.State.markerZ==point.y) { label=Biomes[i]; break; }
            }
            if (shortcutsHidden)
            {
                HudLine($"{label}   {RoundToInt(delta.magnitude)} m   •   {way}",28,Gold);
                return;
            }
            Frame(mid-168,2,336,20,Glass);
            for (int i=0;i<4;i++)
            {
                float heading=DeltaAngle(player.State.yaw,i*90);
                if (Abs(heading)<79) Text(mid+heading*2,11,CompassLabels[i],13,Cream);
            }
            Box(mid-1,17,2,5,Cream);
            float pinX=mid+Clamp(angle,-80f,80f)*2;
            for (int row=-4;row<=4;row++)
            {
                int radius=4-Abs(row);
                Box(pinX-radius,12+row,2*radius+1,1,Gold);
            }
            Frame(mid-168,62,336,21,Glass);
            Text(mid,72,$"{label}   {RoundToInt(delta.magnitude)} m   •   {way}",14,Gold);
        }

        void DrawMap()
        {
            var s=player.State;
            var rect=MapArea;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(mid-365,95,8,Gold);
            Text(mid-340,94,"LE GRAND MONDE",26,Cream,TextAnchor.MiddleLeft);
            Text(mid+79,95,regionCaption,15,Mint);
            CraftButton(new Rect(mid+217,76,164,37),"Fermer   [M]",MenuAction.Play);
            Box(rect.x-3,rect.y-3,518,518,RGB(0x476780));
            overlay.Rectangle(rect,mapTexture,Color.white);
            for (int i=1;i<8;i++)
            {
                var line=new Color(1,1,1,.085f);
                Box(rect.x+i*64,rect.y,1,512,line);
                Box(rect.x,rect.y+i*64,512,1,line);
            }
            void Pin(float x,float z,Color color,int size)
            {
                float u=rect.x+(x-mapLeft)*512/span,v=rect.yMax-(z-mapBottom)*512/span;
                if (!rect.Contains(new Vector2(u,v))) return;
                u=Clamp(u,rect.x+size+2,rect.xMax-size-2);
                v=Clamp(v,rect.y+size+2,rect.yMax-size-2);
                Box(u-size-2,v-size-2,size*2+4,size*2+4,Ink);
                Box(u-size,v-size,size*2,size*2,color);
            }
            if(lanOptions==null && valley.Roads!=null)
            {
                float S=512f/span;
                foreach(var e in valley.Roads.lanes)
                {
                    float x0=rect.x+(Min(e.a.x,e.b.x)-mapLeft+.5f)*S;
                    float y0=rect.yMax-(Max(e.a.z,e.b.z)-mapBottom+.5f)*S;
                    float x1=Min(x0+(e.eastWest?e.length*S:0)+2,rect.xMax);
                    float y1=Min(y0+(e.eastWest?0:e.length*S)+2,rect.yMax);
                    x0=Max(x0,rect.x); y0=Max(y0,rect.y);
                    if(x1>x0 && y1>y0) Box(x0,y0,x1-x0,y1-y0,RGB(0xcf9252));
                }
                if(span==Size)
                    foreach(var town in valley.Towns) Pin(town.x,town.z,town.Capital?Gold:Mint,town.Capital?4:2);
                foreach(var cart in travellers) Pin(cart.pos.x,cart.pos.z,Gold,3);
            }
            Pin(valley.Spawn.x,valley.Spawn.z,Cream,span==Size?3:6);
            if (span!=Size)
            {
                Pin(valley.Pier.x,valley.Pier.z,RGB(0x54c4ff),6);
                for (int i=0;i<3;i++)
                {
                    var place=valley.Havens[i];
                    if ((s.route.visited & (1<<i))!=0) Pin(place.square.x+.5f,place.square.z+.5f,RGB(0x87ceff),6);
                    if (s.route.Helped(i)) Pin(place.Door.x+.5f,place.Door.z+.5f,s.route.Claimed(i)?Gold:RGB(0xe4acff),5);
                }
                for (int i=0;i<Dragon.Species;i++)
                {
                    var n=Breed(i).roost;
                    if (n.y>0) Pin(n.x+.5f,n.z+.5f,Coral,4);
                }
                foreach (var site in Expeditions)
                    if (site.discovered) Pin(site.chest.x+.5f,site.chest.z+.5f,site.collected?Gold:RGB(0xb9a1ff),4);
                foreach(var town in valley.Towns)
                    if(KnownTown(town.id) || town.Capital) Pin(town.x+.5f,town.z+.5f,RGB(0x87ceff),town.Capital?7:4);
                foreach (var site in chartSites)
                {
                    Color tint=site.kind==Place.Village ? RGB(0x87ceff) :
                        site.kind==Place.Dragon ? Coral : RGB(0xe4acff);
                    Pin(site.x+.5f,site.z+.5f,tint,5);
                    float u=rect.x+(site.x+.5f-mapLeft)*512/span;
                    float v=rect.yMax-(site.z+.5f-mapBottom)*512/span;
                    if (new Rect(u-8,v-8,16,16).Contains(overlay.Pointer))
                    {
                        Frame(rect.center.x-150,rect.yMax-39,300,30,Ink);
                        Text(rect.center.x,rect.yMax-24,FrontNames[(int)site.kind],15,tint);
                    }
                }
            }
            if (lanOptions==null && valley.HasNoirecime) Pin(valley.Noirecime.x+.5f,valley.Noirecime.z+.5f,RGB(0xda93ff),6);
            if (s.marked) Pin(s.markerX+.5f,s.markerZ+.5f,Gold,7);
            if(OnPatrol) Pin(protectedCart.pos.x,protectedCart.pos.z,RGB(0xe4a7ff),7);
            for (int k=5;k>=1;k--)
                Pin(s.feet.x+Sin(s.yaw*Deg2Rad)*k*span/160f,s.feet.z+Cos(s.yaw*Deg2Rad)*k*span/160f,Mint,2);
            Pin(s.feet.x,s.feet.z,Mint,6);
            if (Coop && lanPeerPresent) Pin(lanPeerFeet.x,lanPeerFeet.z,Gold,8);
            Text(rect.x+256,rect.y-12,"N",14,Cream);
            float c=mid+266;
            Frame(c-115,133,230,512,RGB(0x0e2234));
            Text(c,160,span==256?"ALENTOURS":span==768?"RÉGION":span==OldSize?"PROVINCE":"MONDE ENTIER",18,Gold);
            Text(c,186,$"{span} × {span} blocs",span==Size?13:15,Soft);
            Text(c,202,$"Graine {valley.Seed}",13,Soft);
            CraftButton(new Rect(c-100,212,200,40),"Zoom   [Tab]",MenuAction.ZoomMap);
            void KeyRow(float y,Color color,string name)
            {
                Box(c-95,y-6,13,13,color);
                Text(c-70,y,name,16,Cream,TextAnchor.MiddleLeft);
            }
            if(lanOptions==null && valley.Roads!=null)
                CraftButton(new Rect(c-100,256,200,34),OnPatrol?"Mon escorte [D]":"Escortes [D]",MenuAction.Escorts,true,OnPatrol);
            else KeyRow(273,Mint,"Toi");
            if(lanOptions==null)
            {
                CraftButton(new Rect(c-100,295,200,34),"Noirecime [R]",MenuAction.Noirecime,valley.HasNoirecime,true);
                Box(c-95,338,12,12,Mint);
                Text(c-76,344,"Toi",14,Cream,TextAnchor.MiddleLeft);
                Box(c-42,338,12,12,Coral);
                Text(c-24,344,"Nids",14,Cream,TextAnchor.MiddleLeft);
                Box(c+16,338,12,12,OnPatrol?RGB(0xe4a7ff):Cream);
                Text(c+35,344,OnPatrol?"Escorte":"Départ",14,Cream,TextAnchor.MiddleLeft);
            }
            else KeyRow(300,Cream,"Départ   [R]");
            if (Coop)
            {
                KeyRow(327,Gold,"Compagnon");
                KeyRow(354,RGB(0x54c4ff),"Ponton   [P]");
                Text(c,402,"Exploration commune",16,Mint);
                Text(c,433,lanPeerPresent?$"X {FloorToInt(lanPeerFeet.x)}    Z {FloorToInt(lanPeerFeet.z)}":"En solo",16,Gold);
                Text(c,487,"M   Fermer   •   Tab   Zoom",15,Cream);
                Text(c,582,$"X {FloorToInt(s.feet.x)}    Z {FloorToInt(s.feet.z)}",16,Mint);
                return;
            }
            if (lanOptions!=null) KeyRow(327,Coral,"Nids habités");
            KeyRow(365,Gold,s.marked?$"Repère   {RoundToInt(MarkerDelta.magnitude)} m":"Repère");
            KeyRow(386,RGB(0x87ceff),"Missions N   •   Renom P");
            CraftButton(new Rect(c-100,399,200,34),"Cités du Val [C]",MenuAction.Towns,true,true);
            CraftButton(new Rect(c-100,440,200,34),"Expéditions [L]",MenuAction.Expeditions);
            CraftButton(new Rect(c-100,482,200,36),"Effacer le repère",MenuAction.ClearMark,s.marked);
            CraftButton(new Rect(c-100,527,200,40),"Biomes et voyages",MenuAction.Regions,true,true);
            CraftButton(new Rect(c-100,576,99,32),"Prairie [G]",MenuAction.MeadowGuide);
            CraftButton(new Rect(c+4,576,96,32),"Étang [E]",MenuAction.PondGuide);
            Text(c,627,$"X {FloorToInt(s.feet.x)}  Y {FloorToInt(s.feet.y)}  Z {FloorToInt(s.feet.z)}",13,Mint);
        }
    }
}
