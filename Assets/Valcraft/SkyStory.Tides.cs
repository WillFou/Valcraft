using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.VisitKind;

namespace Valcraft
{
    public sealed partial class SkyStory
    {
        static readonly SkyVisit[] Mists={
            new(12,-76,-52,"La perle du phare","Réveille la lentille du phare.","Regarde vers le grand escalier rayé au sud-ouest.","Allume tous les éclats de nacre pour amorcer le phare.",0,Rays,2),
            new(9,68,-61,"Les réflecteurs du port","Relie le faisceau à la vigie.","Une jetée de bois s’avance au sud-est.","Avec Boréal, renvoie la lumière vers l’étoile.",0,VisitKind.Mirror,0),
            new(17,0,92,"Le sémaphore","Fais entendre le signal de détresse.","Une antenne se dresse sur la route nord.","Oriente les quatre pales de la vigie avec Fulgur.",0,Vane,2),
            new(9,-124,43,"L’épave du Safran","Retrouve la côte ouest de la carte.","Le navire jaune a dérivé à l’ouest du sémaphore.","Cherche le pont entre les mâts brisés."),
            new(17,102,97,"L’épave de l’Alizé","Soulève la cale du bateau bleu.","Sa voile dépasse de la baie nord-est.","Déverrouille le treuil pour récupérer le deuxième fragment.",0,Gear,4),
            new(12,121,-49,"L’épave de la Sirène","Repêche le dernier parchemin.","Une poupe rouge émerge au sud du navire bleu.","Nacré soulève la perle posée sur le pont."),
            new(9,68,-61,"Le portulan du capitaine","Assemble la carte des courants.","L’encre suit le fil des bouées de 1 à 8.","Échange deux fragments à la fois pour tracer la route.",0,Chart),
            new(12,-62,68,"Le chant de Nacreline","Appelle la baleine à la jetée nord-ouest.","Ses nageoires brillent au-dessus du petit quai.","P avec Nacré pour monter sur le dos de Nacreline."),
            new(12,0,-49,"À dos de baleine","Traverse les bancs de brume avec Nacreline.","Garde de l’élan et laisse de la place pour tourner.","Z avance, Q et D tournent, Espace monte, C descend.",0,Whale),
            new(12,-22,-86,"Les portes sous l’eau","Plonge dans la grande vasque au sud.","Derrière les colonnes, l’eau devient turquoise.","Descends avec C jusqu’au sol en corail.",-23),
            new(15,22,-83,"Les archives de corail","Rends sa voix à la cloche de cristal.","Une cloche dort à l’est du bassin.","Avec Cristal, éclaire la dernière archive noyée.",-23,VisitKind.Mirror,2),
            new(17,13,-122,"Les fontaines silencieuses","Relie les canaux de la ville engloutie.","Le dallage bleu mène vers le sud.","Raccorde les coudes du circuit sous les arches.",-23,Water,2),
            new(12,0,-100,"Le palais des marées","Libère Brume céleste au cœur de la cité.","La grande rosace se trouve au fond du bassin.","Allume ses sept perles puis remonte à la surface.",-23,Rays,1),
            new(10,-76,-52,"Le retour de la lumière","Confie le chant de Brume au gardien du phare.","Le phare éclaire les navires jusque dans les nuages.","Remonte avec Espace et appelle Arc-en-ciel au phare.")
        };
        static readonly SkyVisit[] Moon={
            new(3,-76,-52,"La petite ourse","Relève la première étoile.","Une étoile clignote au sud-ouest.","Avec Astral, entre dans le premier cercle de pierres."),
            new(8,68,-61,"Le croissant noir","Ouvre le passage vers la Nuit.","Un reflet violet se cache au sud du labyrinthe.","Éclipse éveille le miroir. G change ensuite de dimension."),
            new(10,0,92,"Le miroir du nord","Retrouve la face cachée du ciel.","Le miroir se révèle dans la Nuit.","Appuie sur G pour passer dans la Nuit, puis sur P.",0,Phase,1),
            new(3,-104,20,"Temple du levant","Fais apparaître l’escalier de l’Aube.","Le temple ouest dort sous une voûte ambrée.","G pour revenir dans l’Aube. Atterris entre les piliers.",0,Phase,0),
            new(3,-104,20,"Les sept sœurs","Rallume la constellation du Levant.","Le soleil levant relie les sept étoiles.","Fais briller les sept étoiles du temple.",0,Rays,2),
            new(8,-42,102,"Temple du silence","Réveille les gardiens dans la Nuit.","La plus haute tour se trouve au nord-ouest.","Bascule dans la Nuit avec G au centre de la tour.",0,Phase,1),
            new(8,-42,102,"L’ombre entre les étoiles","Oriente les miroirs du ciel nocturne.","Le rayon se réfléchit sous la coupole.","Relie toutes les faces de la constellation.",0,VisitKind.Mirror,2),
            new(18,96,63,"Temple des deux mondes","Soulève le voile de l’Aube.","L’est est couvert d’une brume d’argent.","Avec Brume céleste, retrouve l’Aube près des colonnes.",0,Phase,0),
            new(18,96,63,"Le temps suspendu","Remets les disques de la lune à l’heure.","Les gardiens suivent une horloge d’argent.","Règle les cinq roues en partant de la gauche.",0,Gear,4),
            new(8,61,20,"Le labyrinthe mouvant","Traverse les cinq portes du dédale.","Entre au sud. La carte montre la porte à franchir.","G entre deux portes. Alterne Aube, Nuit, Aube, Nuit, Aube.",0,VeilMaze),
            new(3,-42,-88,"Le disque brisé","Recompose le ciel étoilé.","Le premier croissant est gravé sur le socle sud.","Échange les fragments pour relier les étoiles dans l’ordre.",0,Chart,1),
            new(8,-42,-88,"L’éclipse","Emboîte la face obscure dans la Lune.","L’ombre révèle la dernière encoche.","Bascule dans la Nuit et place le croissant avec Éclipse.",0,Phase,1),
            new(10,0,50,"La lune retrouvée","Fais apparaître Sélène dans l’Aube.","La Lune se lève au nord de l’autel.","Repasse dans l’Aube et unis les deux faces avec Arc-en-ciel.",0,Phase,0)
        };

        // Eight fragments around a fixed compass. A zero save encodes a shuffled map.
        static readonly int[,] scatter={{4,1,7,0,6,2,5,3},{6,5,3,7,1,0,4,2}};
        public int Fragment(SkyVisit v,int k) => scatter[v.number,k]^((turns>>(k*3))&7);
        void PlaceFragment(SkyVisit v,int k,int piece)
        {
            int shift=3*k;
            turns=(turns&~(7<<shift))|((scatter[v.number,k]^piece)<<shift);
        }
        public bool SwapMap(SkyVisit v,int k)
        {
            if ((uint)k>=8) return false;
            if (progress==0) { progress=k+1; return true; }
            int selected=progress-1;
            int first=Fragment(v,selected),second=Fragment(v,k);
            PlaceFragment(v,selected,second);
            PlaceFragment(v,k,first);
            progress=0;
            return true;
        }
        public int MapHint(SkyVisit v)
        {
            if (progress!=0) return Fragment(v,progress-1);
            for (int j=0;j<8;j++) if (Fragment(v,j)!=j) return j;
            return -1;
        }
        public bool MapComplete(SkyVisit v)
        {
            for(int i=0;i<8;i++) if (Fragment(v,i)!=i) return false;
            return true;
        }
        void ValidateMap(SkyVisit v)
        {
            int mask=0;
            for(int i=0;i<8;i++) mask|=1<<Fragment(v,i);
            if (mask!=255) { turns=progress=0; }
        }

        public bool shadow,aboard;
        static readonly Vector3[] whalePath={
            new(-82,24,90),new(-129,38,122),new(-172,45,63),new(-195,40,-12),
            new(-151,54,-91),new(-87,45,-161),new(22,51,-180),new(106,45,-125),
            new(150,38,-62),new(88,31,-27),new(3,18,-45)
        };
        static readonly int[] mazeX={4,1,7,2,4};
        public bool InPhase(SkyVisit v) => v.kind!=Phase || shadow==(v.number!=0);
        public bool WhaleRide => aboard && progress<whalePath.Length;
        public static Vector3 Buoy(Valley land,int n) => (Vector3)land.Peaks[4]+
            (n==0?new Vector3(-62,13,68):whalePath[Clamp(n-1,0,whalePath.Length-1)]);
        public static Vector3 MoonDoor(Valley land,int gate) => (Vector3)land.Peaks[5]+
            new Vector3(29.5f+8*mazeX[gate],2.4f,-43.5f+gate*16);
    }
}
