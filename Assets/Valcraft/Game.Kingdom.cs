using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        const int EternalBreed=20, GrandFlightDuration=30;
        bool followingCart;
        bool GrandFlightActive=>player.State.riding && player.State.breed==EternalBreed && player.wind>0;

        static readonly string[] Races={"Aurore","Braise","Givre","Astral","Sirocco","Blizzard","Comète","Obsidienne","Éclipse","Boréal","Arc-en-ciel","Sylve","Nacré","Zénith",
            "Floréal","Cristal","Solaris","Fulgur","Brume céleste","Sélène","Éternel",
            "Rosée","Hélianthe","Orage","Ondine","Opaline","Comélia","Iris",
            "Coquelicot","Mandarine","Pollen","Trèfle","Lagon","Saphir","Violette","Chapard"};
        static readonly string[] DefaultNames={"Azur","Flamme","Flocon","Cosmos","Biscotte","Brume","Nova","Onyx","Luna","Polaire","Prisme","Saule","Opale","Hélios",
            "Pétale","Quartz","Midi","Éclair","Nuée","Lune","Astre",
            "Perle","Tournesol","Tonnerre","Rivage","Voile","Aube","Iris",
            "Ruban","Zeste","Pipo","Mousse","Bulle","Plume","Prune","Chapard"};
        static readonly string[] Powers={"Vent des cimes","Aimant de feu","Pont de glace","Vue des étoiles",
            "Vent de feu","Route polaire","Longue-vue","Cœur de lave","Nuit ardente","Boussole de glace","Printemps","Floraison","Chemin de nacre","Aube céleste",
            "Verger fleuri","Prisme de gel","Rayon solaire","Éclair bleu","Brise des brumes","Clair de lune","Grand envol",
            "Roseraie","Récolte dorée","Coup de foudre","Arche marine","Miroir des cimes","Traînée d’étoiles","Sept couleurs",
            "Feu follet","Élan ambré","Champ doré","Bois en fleur","Écume","Voie polaire","Nuit violette","Flair des cités"};
        static readonly string[] Effects={
            "En selle, accélère pendant 6 secondes.",
            "Récolte les gemmes naturelles à 5 blocs de toi.",
            "Crée un pont de 7 blocs devant tes pieds.",
            "Révèle les gemmes derrière les murs pendant 12 s.",
            "En selle, accélère pendant 10 secondes.",
            "Crée un grand pont de 12 blocs de glace.",
            "Repère les gemmes à 32 blocs pendant 18 s.",
            "Attire les gemmes dans un rayon de 8 blocs.",
            "Attire les gemmes et révèle les filons restants.",
            "Crée un pont et repère les gemmes proches.",
            "Fait mûrir le potager et accélère le vol.",
            "Cultures mûres dans un rayon de 10 à 28 m.",
            "Pont de 9 à 18 blocs et vision des gemmes.",
            "P à 150 m en selle pour ouvrir le ciel.",
            "Fait mûrir les cultures dans un rayon de 32 m.","Un pont de 16 blocs de glace.","Attire les gemmes proches à 12 m.",
            "Vol rapide pendant 18 secondes.","Vol rapide et vue des filons à 36 m.","Révèle les gemmes à 48 m.",
            $"Vol horizontal accéléré pendant {GrandFlightDuration} s.","Fait mûrir les cultures à 40 m.","Cultures à 28 m et accélération.",
            "Attire les gemmes à 14 m.","Un pont de 20 blocs de glace.","Un pont et une vue des filons à 40 m.",
            "Vol rapide et vue des filons à 48 m.","Cultures, vision et vol pendant 32 secondes.",
            "Attire les gemmes dans un rayon de 9 m.","Accélère en vol pendant 15 secondes.",
            "Fait mûrir les cultures à 24 m.","Arrose et fait pousser les cultures proches.",
            "Crée un pont de glace de 12 blocs.","Un pont et une vue des filons à 40 m.",
            "Révèle les gemmes à 48 m pendant 24 s.",
            "P indique une capitale. Relance pour changer de ville."
        };
        static readonly int[,] Scales={
            {Jade,Deep,LightJade,Butter,Amber},
            {0xe64b2a,0x542441,0xff9061,0xffdf55,0xff811a},
            {0x4989eb,0x1d377a,0x85eaff,0xd4ffff,0x75cfff},
            {0x9545d9,0x341e68,0xec99ff,0xff9ddb,0x664aee},
            {0xf2762d,0x76293f,0xffcb72,0xffe26b,0x21daca},
            {0x16a8d7,0x234680,0xb7ffff,0xeafaff,0x24eea8},
            {0x7373fb,0x29205b,0xb6abff,0x6ffff7,0xffbb60},
            {0x663950,0x241d3f,0xff8151,0x8ae6ff,0xff4626},
            {0xb82d68,0x3f1b58,0xff91c3,0xffc241,0x996afa},
            {0x5452b1,0x17284e,0x76ffc8,0x72d9ff,0xe789ff},
            {0xffeef3,0x423276,0x80eaff,0xffde68,0xff7587},
            {0x299969,0x184044,0x94ef89,0xffec94,0xec6a58},
            {0x79c4e6,0x463d87,0xffc7ea,0xebffff,0x85facb},
            {0x743f97,0x392460,0xff9967,0xffea92,0xff6a69},
            {0xf276ab,0x823966,0xffcaec,0xffedb5,0x53deb1},
            {0x66c4ed,0x3447a2,0xdfffff,0xcdabff,0xdce9ff},
            {0xfb8136,0x932933,0xffdd66,0xfff9bd,0xff3932},
            {0x5857ca,0x232558,0xc3b9ff,0xffef69,0x67eafb},
            {0x65bcb9,0x26546e,0xd1fff5,0xe3f6ff,0x80e5ee},
            {0x9670e2,0x392469,0xddd4ff,0xffeda8,0x76b7ee},
            {0xffeeaf,0x61428a,0xfffcf4,0xffbf32,0xc290ff},
            {0x68dcd6,0x326692,0xdafde7,0xfabcf1,0x4ab499},
            {0xf9bd29,0x905028,0xffec8f,0xff903a,0xfffbe0},
            {0x363f6c,0x141837,0x828cf3,0xffcb43,0xff7270},
            {0x2aaecc,0x16627a,0x79f0db,0xd2efff,0x66f5af},
            {0xcdacd6,0x5e4169,0xf6e4ff,0x84fcd9,0xc481ec},
            {0x945288,0x3c3453,0xffa8cc,0xffe491,0xfa7559},
            {0xbee9ff,0x3f3c82,0xfff5ff,0xffd576,0xf691ff},
            {0xe83755,0x641939,0xff9fa6,0xffe6c1,0xff6375},
            {0xfd7831,0x8c331d,0xffc885,0xffefb5,0xffab29},
            {0xffcf29,0x924e19,0xffed92,0xfff9d1,0xff972b},
            {0x61bb41,0x155f51,0xb7f294,0xfff3be,0x1af293},
            {0x13c9b3,0x165474,0x91ffef,0xeaffeb,0x57ece6},
            {0x3989e4,0x25297b,0x9fdfff,0xe8edff,0x67aaff},
            {0x9656dc,0x461e73,0xebadff,0xffedff,0xe992fa},
            {0x483364,0x251d41,0xd78ce9,0xc661da,0xffbe38}
        };
        static int BreedColor(int color,int breed)
        {
            for (int i=0;i<5;i++) if (color==Scales[0,i]) return Scales[breed,i];
            return color;
        }

        static readonly int[] Spectrum={0xff4b66,0xff8733,0xffda30,0x62db57,0x15dfbf,0x49aaff,0x884bde,0xff72ce};
        int paintingBreed=-1;
        int chosen,skyDestination;
        float sight;
        readonly Vector3Int?[] veins=new Vector3Int?[4];
        Dragon Breed(int index) => index==0 ? player.State.dragon : player.State.companions[index-1];
        Block Jewel(int index) => (Block)((int)Block.Ruby+index-1);
        Vector3 Sanctuary(int index) => (Vector3)valley.Shrines[index]+new Vector3(.5f,1.3f,.5f);
        bool AtShrine(int index) => Vector3.Distance(player.State.feet,Sanctuary(index))<7;
        Block Offering()
        {
            if (chosen==0 || chosen>3) return Block.Air;
            if (player.Workshop.Available(Jewel(chosen))) return Jewel(chosen);
            return player.Workshop.Available(Block.Diamond) ? Block.Diamond : Block.Air;
        }

        Transform[] guardians;
        void MakeGuardians()
        {
            guardians=new Transform[4];
            for (int i=1;i<=3;i++)
            {
                var root=guardians[i]=Part(transform,"Gardien de "+Races[i],Sanctuary(i)+Vector3.up*1.52f);
                Cube(root,Scales[i,0],0,0,0,1.22f,.92f,.89f);
                Cube(root,Scales[i,2],0,-.17f,-.53f,.78f,.36f,.42f);
                Cube(root,Scales[i,3],0,-.39f,-.46f,.78f,.12f,.4f);
                for (int s=-1;s<=1;s+=2)
                {
                    Cube(root,Scales[i,1],s*.415f,.11f,-.46f,.31f,.37f,.09f);
                    Cube(root,0xffcb54,s*.415f,.11f,-.516f,.225f,.29f,.04f);
                    Cube(root,0x211638,s*.38f,.12f,-.544f,.1f,.245f,.03f);
                    Cube(root,0xffffff,s*.357f,.21f,-.56f,.071f,.08f,.025f);
                    Cube(root,Scales[i,1],s*.2f,-.1f,-.75f,.1f,.06f,.025f);
                    Cube(root,Scales[i,4],s*.43f,.52f,0,.24f,.27f,.25f);
                    Cube(root,Scales[i,3],s*.52f,.73f,.08f,.13f,.23f,.16f);
                    for (int j=0;j<4;j++)
                        Cube(root,Scales[i,j%2==0?4:3],s*(.68f+j*.19f),.14f+j*.16f,.12f,.21f,.54f-j*.07f,.13f);
                }
            }
        }

        void ResetKingdom()
        {
            if (guardians==null) MakeGuardians();
            followingCart=false;
            skyDestination=0;
            chosen=Min(3,player.State.breed);
            sight=player.wind=0;
        }

        void OpenKingdom()
        {
            mode=ScreenMode.Kingdom;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            if (chosen>3) chosen=0;
            if (skyDestination!=0) chosen=skyDestination;
            SaveNow();
        }

        void KingdomInput()
        {
            if (Input.GetKeyDown(KeyCode.K) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.U)) { OpenRefuge(); return; }
            if (Input.GetKeyDown(KeyCode.J)) { OpenDragonBook(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void ChooseDragon()
        {
            var next=Breed(chosen);
            if (chosen>=4 && !next.found) return;
            if (!next.found && chosen!=0)
            {
                var gift=Offering();
                if (!AtShrine(chosen) || gift==Block.Air || !player.Workshop.TakeForPlacement(gift)) return;
                player.CheckSelection();
                next.found=true;
            }
            bool keepFlying=player.State.riding && next.Adult;
            bool keepGrandFlight=keepFlying && chosen==EternalBreed && GrandFlightActive;
            player.State.breed=chosen;
            player.State.riding=keepFlying;
            skyDestination=0;
            sight=0;
            if (!keepGrandFlight) player.wind=0;
            ResetDragon();
            dirty=true;
            SaveNow();
            if (!next.found) { OpenDragonBook(); return; }
            if (next.Hatched && !keepFlying) RecallDragon();
            Play();
            Notify(next.Hatched ? PetName+" te rejoint !" : "Œuf de "+Races[chosen]+" au chaud !");
        }

        void SkyGuide()
        {
            if (chosen==0) return;
            guiding=false;
            skyDestination=skyDestination==chosen?0:chosen;
            if (skyDestination!=0)
            {
                Vector3 delta=Sanctuary(chosen)-player.Eyes;
                player.State.yaw=Atan2(delta.x,delta.z)*Rad2Deg;
                player.State.pitch=-10;
            }
            Play();
        }

        void GoMine()
        {
            for (int step=0;step<7;step++)
            foreach (int offset in new[]{0,-1,1})
            {
                var p=(Vector3)(valley.MineEntrance+new Vector3Int(offset,0,step))+new Vector3(.5f,.01f,.5f);
                if (player.Blocked(p) || !player.Blocked(p-Vector3.up*.03f)) continue;
                player.Home();
                player.State.feet=p;
                player.State.yaw=0;
                player.State.pitch=23;
                skyDestination=0;
                guiding=false;
                watchTime=0;
                dirty=true;
                Play();
                Notify("Suis les lanternes • R pour rentrer");
                return;
            }
            Play();
            Notify("L’entrée de la mine est bloquée");
        }

        void AdvanceKingdom(float dt)
        {
            for (int i=1;i<=3;i++)
            {
                guardians[i].localRotation=Quaternion.Euler(0,Sin(wingTime*.24f+i)*13,0);
                guardians[i].position=Sanctuary(i)+Vector3.up*(1.52f+Sin(wingTime*.36f+i)*.1f);
            }
            // In assisted flight the road follower supplies the entire velocity.
            // Hand the remaining boost back to the rider when they take control.
            player.AdvanceWind(dt,followingCart && GrandFlightActive);
            sight=Max(0,sight-dt);
            Drake.recharge=Max(0,Drake.recharge-dt);
            AdvanceRefuge(dt);
        }

        void UsePower()
        {
            if (!Drake.Adult) { Notify("Ton dragon doit être adulte • J"); return; }
            if (UseSkyPower()) return;
            if (Drake.recharge>0) { Notify($"Encore {CeilToInt(Drake.recharge)} s"); return; }
            switch (player.State.breed)
            {
                case 4:
                case 0:
                    if (!player.State.riding) { Notify("Monte en selle avec H puis appuie sur P"); return; }
                    player.wind=player.State.breed==4?10:6;
                    Notify(Powers[player.State.breed]+" !");
                    break;
                case 7:
                case 1:
                    if (!GemPulse(false,player.State.breed==7 ? 8 : 5)) return;
                    break;
                case 5:
                case 2:
                    if (!Bridge(player.State.breed==5 ? 12 : 7)) return;
                    break;
                case 6:
                case 3:
                    if (!GemPulse(true,player.State.breed==6 ? 32 : 22)) return;
                    sight=player.State.breed==6 ? 18 : 12;
                    break;
                case 8:
                case 9:
                    bool made=player.State.breed==8 ? GemPulse(false) : Bridge();
                    if (GemPulse(true)) sight=12;
                    else if (!made) return;
                    Notify(Powers[player.State.breed]+" !");
                    break;
                case 11:
                case 12:
                case 13:
                    if (!WildPower(player.State.breed)) return;
                    break;
                default:
                    if (!CelestialGift(player.State.breed)) return;
                    break;
                case 10:
                    if (!player.State.riding && !plots.Exists(p=>p.crop!=Block.Egg && p.age<p.Duration))
                    { Notify("Monte en selle ou plante des graines"); return; }
                    foreach (var plot in plots)
                        if (plot.crop!=Block.Egg && plot.age<plot.Duration)
                        {
                            plot.age=plot.Duration;
                            DrawPlot(plot);
                        }
                    if (player.State.riding) player.wind=12;
                    Notify("Le printemps arc-en-ciel !");
                    break;
            }
            Drake.recharge=(player.State.breed==3 || player.State.breed==6 ? 15 : 9)-(Drake.Trained?3:0);
            if (Trail.Claimed(2)) Drake.recharge-=1;
            int region=CurrentRegion;
            if (region>=0 && player.State.breed==Affinities[region]) Drake.recharge-=2;
            Drake.recharge=DragonHabitat.Recharge(Drake.recharge,CurrentGift());
            DragonBond.Power(Drake,player.State.breed);
            speaker.PlayOneShot(tap);
            dirty=true;
            SaveNow();
        }

        bool Bridge(int length=7)
        {
            var direction=Vector3Int.RoundToInt(Quaternion.Euler(0,Round(player.State.yaw/90)*90,0)*Vector3.forward);
            var origin=Vector3Int.FloorToInt(player.State.feet+Vector3.up*.03f)+Vector3Int.down;
            int made=0;
            for (int i=1;i<=length;i++)
            {
                var p=origin+direction*i;
                if (!Valley.Inside(p.x,p.y,p.z) || p.y<=0 || valley.Get(p+Vector3Int.up)!=Block.Air ||
                    plots.Exists(plot=>plot.ground+Vector3Int.up==p)) break;
                if (!player.CanPlace(p)) continue;
                valley.Set(p,Block.Ice);
                made++;
            }
            if (made==0) { Notify("Vise un espace vide devant toi"); return false; }
            var end=origin+direction*length;
            terrain.Refresh(Vector3Int.Min(origin,end),Vector3Int.Max(origin,end));
            Notify($"Pont de glace • {made} blocs");
            return true;
        }

        bool GemPulse(bool scan,int range=0)
        {
            System.Array.Clear(veins,0,veins.Length);
            var center=Vector3Int.FloorToInt(player.Eyes);
            int radius=range>0?range:scan?22:5,count=0;
            var min=center; var max=center;
            for (int x=-radius;x<=radius;x++)
            for (int z=-radius;z<=radius;z++)
            for (int y=-radius;y<=radius;y++)
            {
                int distance=x*x+y*y+z*z;
                if (distance>radius*radius) continue;
                var p=center+new Vector3Int(x,y,z);
                Block b=valley.Get(p);
                if (!Valley.Ore(b) || valley.IsLocked(p) || !valley.Natural(p)) continue;
                if (scan)
                {
                    int i=(int)b-(int)Block.Ruby;
                    if (!veins[i].HasValue || (veins[i].Value-center).sqrMagnitude>distance) veins[i]=p;
                }
                else
                {
                    if (!player.Workshop.Collect(b)) continue;
                    valley.Set(p,Block.Air);
                    min=Vector3Int.Min(min,p); max=Vector3Int.Max(max,p);
                }
                count++;
            }
            if (count==0) { Notify("Aucune gemme accessible à proximité"); return false; }
            if (!scan)
            {
                player.CheckSelection();
                terrain.Refresh(min,max);
            }
            Notify(scan?"Regarde autour de toi pour voir les filons":$"+{count} gemmes dans ton sac");
            return true;
        }

        void GrandFlightHud()
        {
            // The action cooldown can expire long before the speed bonus.
            float top=shortcutsHidden?646:582;
            int seconds=Max(1,CeilToInt(player.wind-.00001f));
            string action=Drake.recharge>0 ? $"P dans {CeilToInt(Drake.recharge)} s" :
                EscortGustInput ? "P   Rafale" : "P prêt";
            string status=followingCart ? "Suivi auto • pause" :
                player.HorizontalSpeed<.5f ? "Z pour avancer" : $"{RoundToInt(player.HorizontalSpeed)} m/s";
            Frame(mid-199,top,398,43,Glass);
            Text(mid-185,top+16,$"{Powers[EternalBreed]}   {seconds} s",16,Gold,TextAnchor.MiddleLeft);
            Text(mid+21,top+16,status,14,Cream);
            Text(mid+185,top+16,action,14,Mint,TextAnchor.MiddleRight);
            Box(mid-185,top+31,370,5,Ink);
            Box(mid-185,top+31,370*Clamp01(player.wind/GrandFlightDuration),5,Gold);
        }

        void KingdomHud()
        {
            if (!shortcutsHidden)
            {
                Frame(20,152,145,37,Glass);
                Frame(26,158,25,25,Gold);
                Text(38,170,"K",16,Ink);
                Text(107,170,"Royaume",16,Cream);
                Frame(20,194,145,35,Glass);
                Frame(26,199,25,25,Gold);
                Text(38,211,"U",16,Ink);
                Text(107,211,"Refuge",16,Cream);
                if (Drake.Adult && !GrandFlightActive)
                {
                    string power=Drake.recharge>0 ? $"P dans {CeilToInt(Drake.recharge)} s" : "P";
                    Frame(20,235,219,34,Glass);
                    Text(129,252,power+"   "+Powers[player.State.breed],15,Mint);
                }
            }
            if (skyDestination>0)
            {
                int id=skyDestination;
                var d=Sanctuary(id)-player.State.feet;
                float angle=DeltaAngle(player.State.yaw,Atan2(d.x,d.z)*Rad2Deg);
                string direction=AtShrine(id)?"K pour ouvrir le royaume": Abs(angle)>13 ?
                    angle>0?"À droite":"À gauche":d.y>4?"Monte":d.y< -4?"Descends":"Tout droit";
                string guide=$"Île de {Races[id]}   •   {RoundToInt(d.magnitude)} m   •   {direction}";
                if (shortcutsHidden) HudLine(guide,98);
                else Banner(177,guide);
            }
            if (sight<=0) return;
            for (int i=0;i<veins.Length;i++)
            {
                if (!veins[i].HasValue) continue;
                var p=veins[i].Value;
                if (!Valley.Ore(valley.Get(p))) continue;
                var point=eye.WorldToViewportPoint((Vector3)p+Vector3.one*.5f);
                if (point.z<=0 || point.x<.07f || point.x>.93f || point.y<.14f || point.y>.89f) continue;
                float u=point.x*uiWidth,v=360+(0.5f-point.y)*uiWidth/eye.aspect;
                Frame(u-42,v-17,84,34,Glass);
                overlay.Rectangle(new Rect(u-36,v-13,26,26),icons[(int)Block.Ruby+i-1],Color.white);
                Text(u+13,v,$"{RoundToInt(Vector3.Distance(player.Eyes,p))} m",14,Cream);
            }
        }

        void DrawKingdom()
        {
            float x=mid-376;
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(x+12,100,7,Gold);
            Text(x+38,99,"ROYAUME DES DRAGONS",26,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+83,81,141,37),"Carnet   [J]",MenuAction.Book);
            CraftButton(new Rect(mid+237,81,139,37),"Fermer   [K]",MenuAction.Play);
            for (int i=0;i<4;i++)
            {
                float u=x+i*191;
                var area=new Rect(u,143,179,174);
                buttons.Add((area,MenuAction.Breed,i));
                if (chosen==i) Frame(u-3,140,185,180,Gold);
                Frame(u,143,179,174,RGB(area.Contains(overlay.Pointer)?0x35546a:0x0e2234));
                DragonPortrait(u+37,149,i,4);
                Text(u+89,268,Races[i],19,RGB(Scales[i,2]));
                var dragon=Breed(i);
                Text(u+89,296,player.State.breed==i?"Avec toi":!dragon.found?"À découvrir":
                    !dragon.Hatched?"Œuf":dragon.Adult?"Adulte":"Dragonnet",14,player.State.breed==i?Mint:Soft);
            }
            Frame(x,340,752,152,RGB(0x0e2234));
            Text(x+20,371,Powers[chosen],21,Gold,TextAnchor.MiddleLeft);
            Text(x+20,410,Effects[chosen],16,Cream,TextAnchor.MiddleLeft);
            bool unlocked=Breed(chosen).found;
            bool first=chosen==0;
            bool near=!first && AtShrine(chosen);
            Block gift=Offering();
            string info=unlocked?"Pouvoir adulte   •   Touche P":first?"Cherche le nid depuis le carnet J.":
                "Offre 1 "+Names[(int)Jewel(chosen)]+" ou 1 Diamant sur l’île de "+Races[chosen]+".";
            Text(x+20,458,info,15,Soft,TextAnchor.MiddleLeft);
            if (!first)
                CraftButton(new Rect(mid+126,355,231,43),skyDestination==chosen?"Arrêter le guidage":"Me guider vers l’île",MenuAction.SkyGuide);
            string action=unlocked ? chosen==player.State.breed?"Voir mon dragon":"Choisir "+Races[chosen]:
                first?"Chercher l’œuf":!near?"Rejoins son île":gift==Block.Air?"Gemmes manquantes":"Offrir 1 "+Names[(int)gift];
            CraftButton(new Rect(mid+126,426,231,43),action,unlocked && chosen==player.State.breed ?
                MenuAction.Book:MenuAction.Bond,unlocked || first || near && gift!=Block.Air,true);
            Text(x,526,"MES GEMMES",16,Soft,TextAnchor.MiddleLeft);
            for (int i=0;i<4;i++)
            {
                Block b=Jewel(i+1);
                int count=player.Workshop.Count(b);
                float u=x+i*122;
                overlay.Rectangle(new Rect(u,552,39,39),icons[(int)b-1],Color.white);
                Text(u+47,571,Adventure ? count.ToString() : "Illimité",Adventure ? 18 : 15,player.Workshop.Available(b)?Mint:Soft,TextAnchor.MiddleLeft);
                Text(u,612,Names[(int)b],14,Cream,TextAnchor.MiddleLeft);
            }
            CraftButton(new Rect(mid+116,546,260,50),"Entrer dans la mine",MenuAction.Mine,true,true);
            CraftButton(new Rect(mid+116,606,260,36),"Mon refuge   [U]",MenuAction.Refuge);
        }
    }
}
