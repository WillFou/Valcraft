using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.VisitKind;

namespace Valcraft
{
    public sealed partial class SkyStory
    {
        public const int PreviewCount=9;
        public static string PreviewTitle(int chapter) => chapter<7?Valley.IslandNames[chapter]:
            chapter==7?"Relais des sept héritiers":"L’apparition d’Iris";
        static readonly SkyVisit[] Forge={
            new(1,-76,-52,"Le haut-fourneau","Rallume les trois foyers de la fonderie.","Les cheminées au sud-ouest ne fument plus.","Avec Braise, ajuste chaque niveau au trait blanc.",0,Heat),
            new(7,68,-61,"Les scories","Dévie la lave vers les moules.","Au sud-est, le métal s’est figé sous les arches.","Relie chaque coude du conduit jusqu’au moule.",0,Water,1),
            new(14,0,92,"Le filtre vivant","Réveille le jardin de refroidissement.","Le grand aqueduc se termine au nord.","Floréal peut dégager les racines qui bloquent la vanne."),
            new(21,-72,9,"Les bassins de Rosée","Raccorde les bassins au refroidisseur.","Rosée naît de Floréal et Cristal adultes.","Croise les deux parents au refuge, puis oriente les tuyaux.",0,Water,2),
            new(7,72,8,"La centrale arrêtée","Synchronise les trois engrenages.","Un pignon entraîne son voisin en sens inverse.","Commence à gauche et aligne chaque repère avec son étoile.",0,Gear,0),
            new(1,-56,48,"La voie brisée","Ressoude le premier aiguillage.","Une étincelle rouge clignote sur le viaduc.","Règle les pignons de gauche à droite.",4,Gear,1),
            new(7,0,60,"Les traverses du pont","Oriente les roues du treuil.","Le pont traverse la route du nord.","Remonte le contrepoids en calant les quatre roues.",4,Gear,2),
            new(1,56,72,"Le dernier aiguillage","Libère le frein de la gare est.","Le levier est sur le dernier virage de la voie.","Aligne les pignons avant d’embarquer à l’ouest.",4,Gear,3),
            new(7,84,60,"Le train du soleil","Conduis le wagonnet sur le viaduc.","Monte au quai ouest, puis suis les signaux.","P au départ, Z avance, Q ou D choisit la voie, S freine.",4,Cart),
            new(15,86,-20,"Le prisme de fusion","Dirige la lumière sur le lingot.","Au sud de la gare, une lentille attend Cristal.","Fais rebondir la lumière sur les six miroirs.",0,VisitKind.Mirror,1),
            new(14,-44,-10,"Le premier rayon","Plante la graine solaire dans le cadran.","Un croissant d’or entoure la serre ouest.","Floréal fait germer la graine sur le petit socle."),
            new(10,0,-80,"Le Soleil miniature","Allume ensemble les sept rayons.","Chaque rayon bascule aussi ses deux voisins.","Une étoile allumée doit le rester à la fin du réglage.",0,Rays,0),
            new(10,0,-37,"La naissance de Solaris","Porte le Soleil vers le berceau de Solaris.","Suis les couronnes d’or au-dessus de la forge.","Traverse les quatre couronnes, puis descends au berceau.",0,Airway,0)
        };
        static readonly SkyVisit[] Storm={
            new(4,-76,-52,"La girouette du couchant","Oriente les ailettes de la tour ouest.","Les flèches d’or montrent le sens du vent.","L’ailette voisine tourne en sens inverse de la tienne.",0,Vane,0),
            new(6,68,-61,"La tour de foudre","Canalise la charge vers le paratonnerre.","Des étincelles bleues s’échappent de la tour sud.","Cale les flèches du vent de gauche à droite.",0,Vane,1),
            new(0,0,92,"La tour des voiles","Relance les voiles de la tour nord.","Une hélice blanche est immobile au nord.","Oriente les pales du rotor avec Aurore.",0,Vane,2),
            new(4,-69,50,"La colonne d’air","Prends le courant et rejoins le belvédère.","Les anneaux verts te portent vers le haut.","Modère ta montée avec C avant la dernière boucle.",0,Airway,1),
            new(16,85,33,"La tour de l’aube","Réveille la quatrième tour avec Solaris.","La dernière hélice se cache à l’est.","Après la première flèche, corrige sa voisine, puis la suivante.",0,Vane,3),
            new(6,8,-89,"Le couloir des rafales","Traverse la ligne d’éclairs.","Une rafale pousse toujours dans le sens des filets.","Corrige la dérive avec Q et D. Garde un peu d’altitude.",0,Airway,2),
            new(4,-88,0,"L’appel du capitaine","Déploie les amarres du dirigeable.","Une nacelle trouée attend au quai ouest.","À l’ouest, actionne le treuil du capitaine.",0,Gear,1),
            new(4,88,0,"Le passage du Courlis","Escorte le dirigeable jusqu’au port est.","Le Courlis avance si tu voles près de lui.","Reste à moins de 36 m. Attends-le dans chaque anneau.",0,Convoy),
            new(6,47,63,"L’accalmie","Rétablis le signal de la station météo.","Le ciel est paisible derrière le hangar nord-est.","Les sept éclats du signal doivent briller.",0,Rays,1),
            new(16,0,36,"Le mur des vents","Remonte la spirale du cyclone.","Le vent entraîne Solaris vers l’œil.","Coupe les virages et passe chaque arche dans l’ordre.",0,Airway,3),
            new(10,0,34,"L’œil du cyclone","Apaise le vent autour du petit Fulgur.","Les éclairs se taisent au centre de la spirale.","Avec Arc-en-ciel, remets les cinq flèches dans le bon sens.",0,Vane,4)
        };

        // Each wheel turns its right-hand neighbour backwards. The leading wheel is independent.
        public static int Wheels(SkyVisit v) => 3+Min(2,(v.number+1)/2);
        public static int Mark(SkyVisit v,int k) => (v.number*3+k*k+2*k+(v.kind==Vane?2:1))&3;
        public int Wheel(int k) => (turns>>(k*2))&3;
        void SetWheel(int k,int a) { turns=(turns&~(3<<(2*k)))|((a&3)<<(2*k)); }
        public static int HaloMask(int k) => (1<<k)|(1<<((k+1)%7))|(1<<((k+6)%7));
        public static int RayPattern(SkyVisit v) => v.number%3==0?0x15:v.number%3==1?0x51:0x2a;
        public int RaysLit(SkyVisit v) => (turns^RayPattern(v))&127;
        public int NextPiece(SkyVisit v)
        {
            if (v.kind==Rays)
            {
                int mask=RaysLit(v);
                for (int set=1;set<128;set++)
                {
                    int trial=mask,first=-1;
                    for (int k=0;k<7;k++) if ((set&(1<<k))!=0)
                    { trial^=HaloMask(k); if (first<0) first=k; }
                    if (trial==127) return first;
                }
                return -1;
            }
            for (int k=0;k<Wheels(v);k++) if (Wheel(k)!=Mark(v,k)) return k;
            return -1;
        }
        public static bool Rotary(SkyVisit v) => v.kind==Gear || v.kind==Vane || v.kind==Rays;
        bool TurnWheel(SkyVisit v,int k)
        {
            if (v.kind==Rays)
            {
                if (k>=7) return false;
                turns^=HaloMask(k);
            }
            else
            {
                if (k>=Wheels(v)) return false;
                SetWheel(k,Wheel(k)+1);
                if (k+1<Wheels(v)) SetWheel(k+1,Wheel(k+1)-1);
            }
            return true;
        }

        // Coordinates in the local reference frame of each island.
        static readonly Vector3[][] courses={
            new Vector3[]{new(-42,26,-72),new(-73,35,-7),new(42,38,53),new(55,23,-25)},
            new Vector3[]{new(-30,19,104),new(-91,37,97),new(-136,49,32),new(-113,30,4),new(-78,19,26)},
            new Vector3[]{new(124,29,25),new(129,40,-45),new(68,31,-115),new(-6,46,-154),new(-55,29,-112),new(-18,20,-79)},
            new Vector3[]{new(97,38,65),new(77,46,-51),new(-39,44,-70),new(-90,36,13),new(-48,31,86),new(30,26,80),new(34,21,24),new(-17,16,5),new(-15,12,48)},
        };
        static readonly Vector3[] ferry={
            new(-88,9,0),new(-87,24,44),new(-56,35,76),new(-15,40,95),new(27,38,86),
            new(69,32,63),new(100,24,35),new(88,10,0)
        };
        public float ferryTravel;
        public Vector3 Ferry(Valley land)
        {
            int k=Clamp(progress,0,ferry.Length-2);
            return (Vector3)land.Peaks[3]+(ferry[k]*(1-ferryTravel)+ferry[k+1]*ferryTravel);
        }
        public void FollowFerry(Valley land,Vector3 feet,float seconds)
        {
            if (progress>=ferry.Length-1 || (feet-Ferry(land)).sqrMagnitude>36*36) return;
            Vector3 delta=ferry[progress+1]-ferry[progress];
            ferryTravel=Clamp01(ferryTravel+Max(0,seconds)*7.5f/Sqrt(delta.sqrMagnitude));
        }
        public static Vector3 Wind(SkyVisit v,int n,Vector3 offset)
        {
            if (v.kind!=Airway || v.number==0 || n>=Stops(v)) return default;
            float distance=Sqrt(offset.sqrMagnitude);
            float force=Clamp01((58-distance)/24)*Clamp01((distance-3)/10);
            if (v.number==1) return new Vector3(0,n<3?5:-2,n<3?2:-2)*force;
            if (v.number==2) return new Vector3(n%2==0?6:-6,0,n==2?-4:1)*force;
            return new Vector3(-offset.z,0,offset.x)*(6*force/Max(1,distance));
        }

        public const int RailLegs=6;
        public static int Signal(int k) => k==1 || k==4?-1:k==3?1:0;
        public static Vector3 RailAt(Valley land,float t) => (Vector3)land.Peaks[2]+
            new Vector3(.5f-84+28*t,6,.5f+Valley.RailZ(t));
        public bool Drive(int direction,float speed,float dt,ref float fraction)
        {
            if (progress>=RailLegs || speed<=0 || dt<=0 || Signal(progress)!=0 && direction!=Signal(progress)) return false;
            fraction+=dt*Min(speed,16)/28;
            if (fraction>=1) { progress++; fraction=0; }
            return true;
        }
    }
}
