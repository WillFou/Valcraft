using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool storyPage;
        Transform storyRoot,storyLight;
        int storyVisual=-1;
        float voiceDelay;
        SkyStory Story => QuestSky.story;
        SkyVisit Visit => Story.Current(CurrentLeg);
        static readonly string[] Aids={"Exploration","Parole du dragon","Boussole","Solution"};
        static readonly string[] ColoursOfSky={"Rouge","Orange","Jaune","Vert","Bleu","Indigo","Violet"};

        void ResetStory()
        {
            if (storyRoot) { storyRoot.gameObject.SetActive(false); Destroy(storyRoot.gameObject); }
            storyRoot=storyLight=null;
            storyVisual=-1; voiceDelay=0; storyPage=false;
        }

        void ChangeHelp(int delta)
        {
            Story.help=Clamp(Story.help+delta,0,3);
            dirty=true;
            SaveNow();
        }

        void DrawStoryPage()
        {
            int i=CurrentLeg,level=Story.help;
            skyRow=i;
            var visit=Visit;
            float x=mid-366;
            Frame(mid-398,54,796,612,Ink);
            Frame(mid-394,58,788,604,RGB(0x152d41));
            Star(x+8,95,8,Gold);
            Text(x+30,94,Valley.IslandNames[i],24,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+45,75,154,40),"Carte   [Tab]",MenuAction.StoryFlip);
            CraftButton(new Rect(mid+210,75,156,40),"Fermer   [Échap]",MenuAction.Play);
            for (int j=0;j<7;j++)
            {
                float u=x+105*j;
                Frame(u,134,100,6,QuestSky.Alive(j)?RGB(Spectrum[j]):j==i?RGB(IsleTints[j]):RGB(0x335268));
                Text(u+50,157,ColoursOfSky[j],13,j==i?Cream:Soft);
            }
            Frame(x,187,732,144,RGB(0x0d2032));
            DragonPortrait(x+27,209,visit.breed,3);
            Text(x+153,214,Races[visit.breed]+"    /    "+TripTitle(),16,Mint,TextAnchor.MiddleLeft);
            Text(x+153,255,visit.title,24,Gold,TextAnchor.MiddleLeft);
            Text(x+153,296,visit.action,16,Cream,TextAnchor.MiddleLeft);
            Text(x,361,"AIDE   "+(level+1)+" / 4   •   "+Aids[level],17,Mint,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+39,342,153,39),"Moins   [Gauche]",MenuAction.StoryLess,level>0);
            CraftButton(new Rect(mid+202,342,164,39),"Indice   [Droite]",MenuAction.StoryHint,level<3,true);
            Frame(x,396,732,145,RGB(0x0f2638));
            var pos=Story.Guide(valley,i,player.State.feet,out int exit);
            string bearing=(exit==0?"Boussole active":"Lucarne de sortie")+"   •   X "+FloorToInt(pos.x)+"   Y "+FloorToInt(pos.y)+"   Z "+FloorToInt(pos.z);
            Text(x+18,423,level>0?"« "+visit.clue+" »":"Observe les lieux. Demande un indice si tu hésites.",16,Cream,TextAnchor.MiddleLeft);
            Text(x+18,465,level>=2?bearing:"Niveau 3   •   Afficher la direction et la hauteur",16,level>=2?Mint:Soft,TextAnchor.MiddleLeft);
            Text(x+18,507,level>=3?visit.solution:"Niveau 4   •   Voir la solution de cette étape",16,level>=3?Gold:Soft,TextAnchor.MiddleLeft);
            Text(mid,566,"Espace appelle le compagnon   •   P ou F2 agit à proximité, en selle.",16,Cream);
            CraftButton(new Rect(x,593,325,42),level>=2?"Viser   [Entrée]":"Continuer   [Entrée]",MenuAction.StoryTrack);
            CraftButton(new Rect(mid+3,593,363,42),(Breed(visit.breed).Adult?"Appeler ":"Voir ")+Races[visit.breed]+"   [Espace]",MenuAction.FlightCall,true,true);
        }

        void StoryHud()
        {
            var v=Visit; var s=player.State;
            Vector3 delta=Story.Guide(valley,CurrentLeg,s.feet,out int exit)-s.feet;
            bool train=v.kind==VisitKind.Cart && Story.progress<SkyStory.RailLegs;
            bool waypoint=Story.progress<SkyStory.Stops(v) || train;
            bool near=!waypoint && v.Near(valley,CurrentLeg,s.feet);
            string line=v.action+"   •   Entrée pour le carnet";
            if (!s.riding || s.breed!=v.breed || !Drake.Adult)
                line=v.title+"   •   Entrée puis Espace pour "+Races[v.breed];
            else if (v.kind==VisitKind.Whale && waypoint && !Story.aboard && delta.sqrMagnitude<=49) line="P   •   Grimpe sur Nacreline";
            else if (!Story.InPhase(v)) line="G   •   Passe dans "+(v.number==0?"l’Aube":"la Nuit")+" pour cette étape.";
            else if (train && delta.sqrMagnitude<=36) line="P   •   Monte dans le wagonnet";
            else if (near) line="P   •   "+v.action;
            else if (exit==2) line="Lucarne   •   Espace pour remonter à la surface";
            else if ((waypoint || exit==1 || Story.help>=2) && FollowingRoute)
            {
                float range=Sqrt(delta.x*delta.x+delta.z*delta.z);
                bool ice=waypoint && v.kind==VisitKind.Tiles;
                string direction=range<(ice || exit==1?1.5f:4f)?"Ici":TurnTo(delta)+"   "+RoundToInt(range)+" m";
                string climb=ice && delta.y< -2.35f?"Descends avec C":delta.y>3?"Monte":delta.y< -6?"Descends":"Hauteur";
                string label=v.kind==VisitKind.Tiles?"Dalle ":v.kind==VisitKind.Escort?"Corolle ":v.kind==VisitKind.Convoy?"Courlis ":v.kind==VisitKind.VeilMaze?"Porte ":v.kind==VisitKind.Whale && !Story.aboard?"Nacreline ":"Arche ";
                string marker=train?"Wagonnet":exit==1?"Lucarne de sortie":waypoint?label+(Story.progress+1)+" / "+SkyStory.Stops(v):v.title;
                line=marker+"   •   "+direction+"   •   "+climb+"   "+FloorToInt(s.feet.y)+" / "+FloorToInt(delta.y+s.feet.y);
            }
            else if (Story.help>0) line=Races[v.breed]+"   •   "+v.clue;
            if (v.kind==VisitKind.Convoy && waypoint)
            {
                var to=Story.Ferry(valley)-s.feet;
                if (to.sqrMagnitude>36*36) line="Reviens près du Courlis   •   "+TurnTo(to)+"   "+RoundToInt(to.magnitude)+" m";
                else if (delta.sqrMagnitude<36) line="Attends le dirigeable ici   •   "+RoundToInt(Story.ferryTravel*100)+" %";
            }
            if (OnWhale) HudLine("Nacreline   •   Z avance, Q / D tournent, Espace monte, C descend, H revient sur Nacré",616,Mint);
            if (!Breed(v.breed).Adult && v.breed==21) line="Rosée   •   Croise Floréal et Cristal au refuge puis donne-lui trois repas.";
            HudLine(line,166,near?Mint:Gold);
        }

        bool StoryAction(bool interact)
        {
            var s=player.State;
            var v=Visit;
            if (v.kind==VisitKind.Cart && Story.progress<SkyStory.RailLegs) return BoardTrain();
            if (v.kind==VisitKind.Whale && Story.progress<SkyStory.Stops(v) && !Story.aboard) return EmbarkWhale();
            if (!v.Near(valley,CurrentLeg,s.feet))
            {
                if (interact && skyLocal==CurrentLeg)
                {
                    Notify(Story.help==0?v.action+"   •   Entrée pour un indice":v.clue);
                    return true;
                }
                return false;
            }
            if (!Story.InPhase(v)) { Notify("Appuie sur G pour changer de dimension."); return true; }
            if (!Story.Ready(valley,QuestSky,s.breed,Drake.Adult,s.riding,s.feet))
            {
                Notify("Entrée puis Espace   •   Appelle "+Races[v.breed]+".");
                return true;
            }
            if (SkyStory.Panel(v)) { StartDevice(); return true; }
            if (!Story.Solved(v)) { Notify("Suis les repères lumineux dans l’ordre."); return true; }
            return FinishVisit();
        }

        bool FinishVisit()
        {
            var s=player.State;
            var previousVisit=Visit;
            if (!Story.Visit(valley,QuestSky,s.breed,Drake.Adult,s.riding,s.feet)) return true;
            ApplyIslandChanges(previousVisit);
            if (QuestSky.Mission && Visit.kind==VisitKind.Whale && previousVisit.kind!=VisitKind.Whale)
            {
                var berth=SkyStory.Buoy(valley,0);
                if (!player.Blocked(berth))
                {
                    s.feet=berth;
                    player.ClearFall();
                    Story.aboard=true;
                    whaleMotion=Vector3.zero;
                    AimFor(Story.Waypoint(valley,CurrentLeg));
                    whaleYaw=s.yaw;
                }
            }
            DragonBond.Power(Drake,s.breed);
            skyTrack=CurrentLeg;
            Chime(2);
            dirty=true;
            SaveNow();
            Notify(QuestSky.Mission?"Étape réussie   •   "+Visit.action:"Les deux balises sont prêtes !   •   Entrée puis Espace");
            return true;
        }

        void TickStory(float dt)
        {
            UpdateIsland(dt);
            UpdateWorkshop(skyLocal,dt);
            TideScene(dt);
            MoonScene(dt);
            CityScene(dt);
            if (!QuestSky.Mission)
            {
                if (storyRoot) ResetStory();
                return;
            }
            var v=Visit;
            if (SkyStory.Stops(v)>Story.progress)
            {
                var s=player.State;
                if (v.kind==VisitKind.Convoy && s.riding && s.breed==v.breed && Drake.Adult)
                    Story.FollowFerry(valley,s.feet,dt);
                if (Story.Pass(valley,QuestSky,s.breed,s.riding,Drake.Adult,s.feet))
                {
                    dirty=true;
                    SaveNow();
                    Chime(Story.progress%3);
                    if (SkyStory.Stops(v)==Story.progress) Notify(v.kind==VisitKind.Tiles?"Chemin ouvert !   •   P au bout des dalles":v.kind==VisitKind.Escort?"Papillon guidé   •   P près du parterre":"Parcours réussi   •   P à l’arrivée");
                }
            }
            bool waypoint=SkyStory.Stops(v)>Story.progress;
            var pos=Story.Guide(valley,CurrentLeg,player.State.feet,out int exit);
            int id=CurrentLeg*10000+Story.step*100+exit*10+Story.progress;
            Vector3 offset=player.State.feet-pos;
            if (offset.sqrMagnitude>150*150) { if (storyRoot) storyRoot.gameObject.SetActive(false); return; }
            if (!storyRoot || storyVisual!=id)
            {
                ResetStory();
                storyVisual=id; voiceDelay=0;
                storyRoot=Part(transform,v.title,pos);
                storyLight=Part(storyRoot,"Éclat",Vector3.zero);
                int color=v.kind==VisitKind.Escort || v.kind==VisitKind.Butterfly || v.kind==VisitKind.Nectar ?
                    SkyStory.PetalColors[v.number]:IsleTints[CurrentLeg];
                if (waypoint && v.kind==VisitKind.VeilMaze)
                {
                    for(int j=0;j<20;j++)
                    {
                        float a=j*PI/10;
                        Cube(storyLight,Story.progress%2==0?0xffbe5b:0xaf97fc,Sin(a)*2.65f,-1.23f,Cos(a)*2.65f,.7f,.22f,.7f,true);
                    }
                }
                else if (waypoint && v.kind!=VisitKind.Tiles)
                {
                    for (int k=0;k<36;k++)
                    {
                        float angle=k*PI/18,r=7+Cos(6*angle)*.83f;
                        Cube(storyLight,k%3==0?0xffef99:color,r*Sin(angle),r*Cos(angle),0,1.14f,1.14f,.83f,true);
                    }
                }
                else if (waypoint)
                {
                    Cube(storyLight,0x24ebb4,0,-.97f,0,3.2f,.09f,3.2f,true);
                    for (int k=-2;k<=2;k++)
                        Cube(storyLight,0xfffc8f,k*.43f,-.89f,.7f-Abs(k)*.4f,.42f,.08f,.48f,true);
                }
                else
                {
                    for (int k=0;k<8;k++)
                    {
                        float a=PI*k/4;
                        Cube(storyRoot,k%2==0?color:0xffe98f,3.8f*Sin(a),-.77f,3.8f*Cos(a),.34f,.33f,.34f,true);
                    }
                    for (int k=-3;k<=3;k++)
                    {
                        float w=(4-Abs(k))*.32f;
                        Cube(storyLight,k==0?0xffebb2:color,0,k*.38f,0,w,.39f,w,true);
                    }
                }
            }
            storyRoot.gameObject.SetActive(true);
            if (waypoint)
            {
                if (v.kind!=VisitKind.Tiles && v.kind!=VisitKind.VeilMaze && offset.sqrMagnitude>.04f)
                    storyLight.rotation=Quaternion.LookRotation(offset)*Quaternion.Euler(0,0,heartbeat*12);
                return;
            }
            storyLight.localPosition=Vector3.up*(3.3f+.35f*Sin(heartbeat*2));
            storyLight.localRotation=Quaternion.Euler(0,heartbeat*50,0);
            voiceDelay-=dt;
            if (voiceDelay<=0 && offset.sqrMagnitude<19*19 && player.State.breed==v.breed)
            {
                voiceDelay=60;
                Chime(1);
                Notify(Races[v.breed]+"   •   "+(exit>0?"Passe sous la lucarne et monte tout droit.":Story.help>0?v.clue:v.action));
            }
        }
    }
}
