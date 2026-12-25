using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;
using static Valcraft.NoirecimeQuest;

namespace Valcraft
{
    public sealed partial class Game
    {
        Texture2D nightChart;
        static readonly string[] NightChapters={"Un voleur affamé","Le marché aux pommes","Le goûter du pont",
            "Les arches de guet","Le beffroi éteint","Un nouveau foyer","Compagnons de vol"};
        static readonly string[] NightFirst={
            "Chapard a laissé partir son cavalier.",
            "Ses pommes ont roulé dans le marché.",
            "Chapard attend près du pont ouest.",
            "Chapard veut te montrer le chemin.",
            "Les trois cloches attendent ton aide.",
            "« Je te promets de ne plus rien voler.",
            "Chapard peut voler avec toi. Sa selle"
        };
        static readonly string[] NightSecond={
            "Il a perdu ses provisions en chemin.",
            "Ramasse les trois avec F2.",
            "Approche et offre-lui les pommes.",
            "Traverse cinq arches à pied ou en vol.",
            "Suis la lumière et appuie sur F2.",
            "Tu veux bien être mon ami ? »",
            "est prête. Il adore les pommes."
        };
        void OpenNoirecime()
        {
            if(lanOptions!=null || !valley.HasNoirecime) return;
            if(!nightChart) PaintNightChart();
            ShowTrailScreen(ScreenMode.Noirecime);
        }
        void NoirecimeInput()
        {
            if(Input.GetKeyDown(KeyCode.Escape) || MapPressed || Input.GetKeyDown(KeyCode.R))
            { Play();return; }
            if(Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter))
            {
                if(NightReady) AcceptChapard();
                else if(!InBlackrock) TravelNoirecime(false);
                else if(!NightQuest.Adopted) FaceNightGoal();
                else if(NightQuest.hasReturn) TravelNoirecime(true);
                return;
            }
            if(Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        // Real silhouettes, roads and landing, at one texel per block.
        void PaintNightChart()
        {
            const int size=192;
            nightChart=new Texture2D(size,size,TextureFormat.RGBA32,false)
              {filterMode=FilterMode.Point,wrapMode=TextureWrapMode.Clamp};
            var pixels=new Color32[size*size];
            for(int j=0;j<size;j++)
            for(int i=0;i<size;i++)
            {
                int u=i-96,v=j-96;
                int tint=((i*43+j*107+i*j*3)%503==0)?0x9875c0:0x15132b;
                if(valley.SkyBounds(valley.Noirecime.x+u,valley.Noirecime.z+v,out int id,out int lo,out int hi,out Block tile)
                    && id==Valley.NoirecimeId)
                {
                    tint=tile==Block.Pavers?0xac92c3:tile==Block.Sunstone?0xffcc66:
                        tile==Block.Parquet || tile==Block.Planks?0xc68860:
                        tile==Block.Moss || tile==Block.Meadow?0x316865:
                        tile==Block.Amethyst?0x9166bb:hi-lo<=8?0x443463:0x5c4875;
                    int h=Valley.BlackrockSilhouette(u,v);
                    if(h>0) tint=u%4==0?0x382557:0x261d46;
                }
                pixels[j*size+i]=RGB(tint);
            }
            nightChart.SetPixels32(pixels);nightChart.Apply(false,true);
        }
        void DrawNightChart(float x,float y)
        {
            Frame(x-3,y-3,390,390,RGB(0x644d88));
            overlay.Rectangle(new Rect(x,y,384,384),nightChart,Color.white);
            void Pin(Vector3 at,Color tint,bool goal)
            {
                float a=x+192+(at.x-valley.Noirecime.x)*2,b=y+192-(at.z-valley.Noirecime.z)*2;
                a=Clamp(a,x+8,x+376);b=Clamp(b,y+8,y+376);
                if(goal) {Star(a,b,10,Ink);Star(a,b,7,tint);}
                else {Frame(a-7,b-7,14,14,Ink);Box(a-4,b-4,8,8,tint);}
            }
            void Place(float u,float v,string name)
            {
                float w=name.Length*7+14;
                Frame(x+u-w/2,y+v-11,w,22,Glass);
                Text(x+u,y+v,name,13,Cream);
            }
            Place(191,19,"Beffroi");
            Place(62,280,"Marché");
            Place(312,94,"Arches");
            Place(192,364,"Porte sud");
            if(NightQuest.step==NightStep.Orchard)
            {
                for(int i=0;i<3;i++) if((NightQuest.apples&(1<<i))==0)
                    Pin(Point(valley,Fruit+i),Coral,false);
            }
            if(NightQuest.step==NightStep.Arches)
            {
                for(int i=0;i<GateCount;i++) Pin(Point(valley,Passage+i),i<NightQuest.arches?Mint:Soft,false);
            }
            if(!NightQuest.Adopted) Pin(Point(valley,CurrentNightStop),Gold,true);
            Pin(InBlackrock?player.State.feet:valley.Court(0,-69),Mint,false);
            Text(x+192,y+411,(InBlackrock?"Vert   •   Toi":"Vert   •   Arrivée")+(NightQuest.Adopted?"":"        Or   •   Objectif"),15,Soft);
        }
        void DrawNoirecime()
        {
            var q=NightQuest;
            int stage=(int)q.step;
            float left=mid-380,r=mid+32;
            Frame(mid-410,51,820,616,Ink);
            Frame(mid-406,55,812,608,RGB(0x211c37));
            Star(left+12,96,8,Gold);
            Text(left+33,95,"LE ROYAUME DE NOIRECIME",25,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+238,76,142,38),"Fermer   [M]",MenuAction.Play);
            Box(left,129,760,2,RGB(0x49365f));
            DrawNightChart(left,158);
            Frame(r,155,348,133,RGB(0x35284e));
            DragonPortrait(r+8,160,Dragon.Chapard,4);
            Text(r+137,194,"Chapard",23,Gold,TextAnchor.MiddleLeft);
            Text(r+137,224,q.Adopted?"Dans ta famille":"Dragon aux grelots",16,Cream,TextAnchor.MiddleLeft);
            Text(r+137,254,q.Adopted?"Adulte   •   Joueur":"Aventure sans combat",15,Mint,TextAnchor.MiddleLeft);
            for(int j=0;j<6;j++)
                Box(r+j*59,309,53,5,j<stage?Mint:j==stage?Gold:RGB(0x4f4067));
            Text(r,345,NightChapters[stage],22,Gold,TextAnchor.MiddleLeft);
            Text(r,380,NightFirst[stage],16,Cream,TextAnchor.MiddleLeft);
            Text(r,404,NightSecond[stage],16,Cream,TextAnchor.MiddleLeft);
            string hint=q.Adopted?"H pour monter   •   P dans le Val":
                q.step==NightStep.Bells?"Turquoise, or, violet, or":
                q.step==NightStep.Arches?q.arches+" / 5 arches allumées":
                q.step==NightStep.Orchard?q.AppleCount+" / 3 pommes ramassées":
                q.step==NightStep.Trust?"Tu pourras lui donner un nom avec J.":"F2 près de Chapard";
            Text(r,440,hint,15,Mint,TextAnchor.MiddleLeft);
            if(NightReady)
                CraftButton(new Rect(r,476,348,44),"Adopter Chapard",MenuAction.NightAdopt,true,true);
            else if(!InBlackrock)
                CraftButton(new Rect(r,476,348,44),"Voyager vers Noirecime",MenuAction.NightTrip,CanDepart,true);
            else if(!q.Adopted)
                CraftButton(new Rect(r,476,348,44),"Regarder vers l’objectif",MenuAction.NightAim,true,true);
            else CraftButton(new Rect(r,476,348,44),"Voir Chapard au refuge",MenuAction.NightCard,true,true);
            if(q.hasReturn)
                CraftButton(new Rect(r,534,348,41),"Retour au point de départ",MenuAction.NightReturn,CanDepart);
            else if(q.Adopted && !InBlackrock)
                CraftButton(new Rect(r,534,348,41),"Voir Chapard au refuge",MenuAction.NightCard);
            else if(InBlackrock) CraftButton(new Rect(r,534,348,41),"Rejoindre la porte sud",MenuAction.NightTrip,CanDepart);
            else Text(r+174,550,"À pied ou à dos de dragon",15,Soft);
            Box(left,595,760,2,RGB(0x49365f));
            string footer=Time.time<toastUntil?toast:!CanDepart?"Termine ta traversée pour voyager.":
                InBlackrock?NightObjective():Patrol!=null && Patrol.Active?"Ton chariot attendra ton retour.":"Tu pourras revenir ici avec M puis R.";
            Text(mid,626,footer,16,Cream);
        }
        void ChapardCard(float x)
        {
            bool family=NightQuest.Adopted;
            Frame(x+116,159,636,109,RGB(0x34284c));
            Text(x+138,187,"Le dragon aux grelots",19,Gold,TextAnchor.MiddleLeft);
            Text(x+138,216,"Joueur   •   Pomme   •   Observatoire",16,Cream,TextAnchor.MiddleLeft);
            Text(x+138,243,family?"Membre du refuge":"À rencontrer à Noirecime",15,Mint,TextAnchor.MiddleLeft);
            CraftButton(new Rect(x+538,190,195,43),"Noirecime   [M R]",MenuAction.Noirecime);
            Frame(x,283,752,134,RGB(0x102537));
            Text(x+19,312,family?"Flair des cités":NightChapters[(int)NightQuest.step],19,Gold,TextAnchor.MiddleLeft);
            Text(x+19,346,family?"Dans le Val, appuie sur P pour repérer une capitale durant trois minutes.":
                NightFirst[(int)NightQuest.step]+" "+NightSecond[(int)NightQuest.step],15,Cream,TextAnchor.MiddleLeft);
            Text(x+19,382,family?"Relance après la recharge pour changer de ville. Ton repère reste en place.":
                "Suis l’étoile dorée. La quête se fait aussi à pied.",15,Soft,TextAnchor.MiddleLeft);
        }
    }
}
