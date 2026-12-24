using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.VisitKind;

namespace Valcraft
{
    public sealed partial class SkyStory
    {
        public const int FirstDistrict=3, Awakening=21;
        public static readonly string[] Districts={"les Serres","la Verrerie","la Fonderie","le Port du vent","les Marées","l’Observatoire"};
        static readonly SkyVisit[] Citadel={
            new(13,-76,-52,"La porte d’or","Ouvre les portes de la Citadelle.","Le bastion du sud-ouest porte une étoile dorée.","Zénith réveille la première pierre de la ville."),
            new(19,68,-61,"Le vitrail","Éclaire la galerie oubliée.","Un reflet lunaire traverse la cour sud-est.","Avec Sélène, fais passer la lumière par tous les miroirs.",0,VisitKind.Mirror,0),
            new(10,0,92,"Les six rubans","Déploie les rubans des six quartiers.","De l’autre côté du rempart nord, les couleurs vibrent.","Avec Arc-en-ciel, allume la couronne de la porte nord.",0,Rays,2),

            new(11,-43,-36,"Les serres desséchées","Libère les racines qui emprisonnent la vanne.","Un lierre gris court au pied du quartier sud-ouest.","Appelle Sylve sous les branches du premier verger."),
            new(14,-56,-36,"Le canal fleuri","Ramène l’eau au pied de la serre.","L’aqueduc s’interrompt devant le bassin.","Fais passer le courant par les huit coudes avec Floréal.",0,Water,2),
            new(14,-68,-36,"Le carillon des graines","Répète l’appel des Serres.","Le premier bourgeon se souvient du chant.","Écoute puis rejoue les quatre touches dans le même ordre.",0,Choir,0),

            new(2,-59,24,"La neige des verriers","Refroidis le sable de la Verrerie.","Le sable du nord-ouest brille entre les colonnes.","Givre transforme le sable de la cour en verre."),
            new(15,-59,36,"Le prisme de la Verrerie","Éclaire le grand prisme avec Cristal.","Une galerie de miroirs court vers l’ouest.","Oriente les huit miroirs pour allumer le prisme.",0,VisitKind.Mirror,2),
            new(15,-59,48,"La cloche de cristal","Accorde la deuxième cloche.","Le chant du verre résonne sur la place.","Rejoue les quatre notes ou utilise R pour les réécouter.",0,Choir,1),

            new(1,-12,66,"Les braises du nord","Ajuste les trois foyers du quartier des forges.","Un creuset fendu attend près de la porte nord.","Règle les braises sur les trois niveaux marqués.",0,Heat),
            new(16,0,66,"La grande horloge","Raccorde les engrenages de la tour.","La roue de gauche bloque toutes les autres.","Solaris peut relancer les cinq pignons.",0,Gear,4),
            new(16,12,66,"Le marteau chantant","Rejoue le rythme de la Fonderie.","Le marteau frappe cinq fois sur l’enclume.","Répète la suite de cinq notes avec Solaris.",0,Choir,2),

            new(4,60,51,"Le pavillon du vent","Règle les girouettes du port aérien.","Les grands mâts pointent vers le nord-est.","Avec Sirocco, dirige les flèches vers les étoiles.",0,Vane,4),
            new(17,60,39,"Le pont des nuages","Vole au-dessus des toits du quartier.","Les anneaux passent au-dessus du rempart oriental.","Fulgur doit franchir les cinq arches avant de se poser.",0,Parade,0),
            new(17,60,27,"L’orgue des nuages","Recompose le chant du port.","Écoute les cinq tuyaux qui vibrent sous le vent.","Rejoue le chant avec Fulgur.",0,Choir,3),

            new(12,46,-32,"La pompe oubliée","Amorce la roue à eau de la ville.","Le dernier bassin est au sud-est.","Demande à Nacré de retrouver l’arrivée d’eau.",0,Water,1),
            new(18,59,-32,"Les quais égarés","Recompose le plan des Marées.","Le courant a mélangé toutes les bouées.","Remets les huit fragments en ordre avec Brume céleste.",0,Chart,0),
            new(18,72,-32,"Le chœur des marées","Joue la chanson des navigateurs.","Le vent porte le chant de Nacreline.","Retrouve les six notes du port avec Brume céleste.",0,Choir,4),

            new(3,12,-66,"La carte de la nuit","Reconstitue la constellation de l’Observatoire.","Regarde les coupoles au sud du palais.","Astral replace les huit morceaux du ciel.",0,Chart,1),
            new(19,0,-66,"La couronne lunaire","Rallume les sept astres de l’Observatoire.","Les étoiles répondent à Sélène.","Chaque étoile que tu touches fait basculer ses voisines.",0,Rays,1),
            new(19,-12,-66,"Les six voix","Réunis les quartiers dans un même chant.","Une voix par quartier, six voix au total.","Écoute les six notes et rejoue-les avec Sélène.",0,Choir,5),

            new(13,0,-36,"Les étendards de Zénith","Déploie les couleurs au-dessus de la ville.","Une porte flotte au-dessus de chaque quartier.","Suis les six étendards et rejoins le palais au sud.",0,Parade,1),
            new(19,0,37,"La chambre du temps","Remets le pendule à l’heure.","Éternel dort sous la tour au nord des statues.","Règle les cinq roues avec Sélène.",0,Gear,5),
            new(10,0,26,"Le réveil d’Éternel","Fais entendre le chant des sept royaumes.","Éternel ouvre un œil quand la septième note retentit.","Rejoue les sept notes avec Arc-en-ciel puis valide.",0,Choir,6)
        };

        // Six districts, then the combined seven-note refrain.
        static readonly string[] songs={"0132","2140","35213","05342","142053","520314","0314256"};
        public static int Chords(SkyVisit v) => songs[v.number].Length;
        public static int KeyAt(SkyVisit v,int note) => songs[v.number][note]-'0';
        public int RestoredDistricts => Done(6)?6:Clamp((step-FirstDistrict)/3,0,6);

        public static Vector3 ParadePoint(Valley land,int route,int index)
        {
            Vector3 p=land.Peaks[6];
            if (route==0)
            {
                float a=(index-2)*.75f;
                return p+new Vector3(68+Cos(a)*44,29+3*Cos(a),39+Sin(a)*38);
            }
            return p+new Vector3(Valley.BoroughX[index],30+index%2*4,Valley.BoroughZ[index]);
        }
    }
}
