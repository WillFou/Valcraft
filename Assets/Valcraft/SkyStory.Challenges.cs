using System;
using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.VisitKind;

namespace Valcraft
{
    // Each elbow has two physical connections. Each mirror has two orientations.
    // The light and the water advance cell by cell, including wrong turns.
    public sealed class SkyCircuit
    {
        public const int Width=7,Height=5;
        public readonly int start,finish;
        public readonly int[] parts;
        readonly int[] correct;
        public readonly bool laser;
        static readonly int[] dx={0,1,0,-1}, dz={-1,0,1,0};
        public SkyCircuit(bool mirrors,int row,params int[] turns)
        {
            laser=mirrors; start=row;
            parts=new int[turns.Length];
            correct=new int[Width*Height];
            int x=0,z=row;
            for (int k=0;k<turns.Length;k+=2)
            {
                int column=turns[k],dest=turns[k+1];
                Join(ref x,ref z,column,z);
                parts[k]=x+z*Width;
                Join(ref x,ref z,column,dest);
                parts[k+1]=x+z*Width;
            }
            finish=z;
            Join(ref x,ref z,Width-1,z);
            correct[start*Width]|=8;
            correct[finish*Width+Width-1]|=2;
        }
        void Join(ref int x,ref int z,int endX,int endZ)
        {
            while (x!=endX || z!=endZ)
            {
                int dir=x<endX?1:x>endX?3:z<endZ?2:0;
                correct[x+z*Width]|=1<<dir;
                x+=dx[dir]; z+=dz[dir];
                correct[x+z*Width]|=1<<(dir^2);
            }
        }
        public int Index(int cell) => Array.IndexOf(parts,cell);
        public int Rotation(int state,int index) => (((state>>(2*index))&3)+1+index%3)%(laser?2:4);
        public int Rotate(int state,int index)
        {
            if ((uint)index>=parts.Length) return state;
            int shift=2*index;
            return (state&~(3<<shift)) | (((state>>shift)+1) & (laser?1:3))<<shift;
        }
        public int Shape(int state,int cell)
        {
            int k=Index(cell);
            if (k<0) return laser?0:correct[cell];
            int bits=correct[cell],rotation=Rotation(state,k);
            if (laser) return ((bits==6 || bits==9?1:0)^rotation)+1;
            return ((bits<<rotation)|(bits>>(4-rotation)))&15;
        }
        public bool Trace(int state,int[] flow=null)
        {
            if (flow!=null) Array.Clear(flow,0,flow.Length);
            int x=0,z=start,heading=1,used=0;
            for(int i=0;i<Width*Height*4;i++)
            {
                if (x==Width && z==finish) return used==(1<<parts.Length)-1;
                if ((uint)x>=Width || (uint)z>=Height) return false;
                int cell=z*Width+x,entry=heading^2,k=Index(cell),shape=Shape(state,cell);
                if (flow!=null) flow[cell]|=1<<entry;
                if (k>=0) used|=1<<k;
                if (laser)
                {
                    if (k>=0) heading=shape==1 ? 3-heading : heading^1;
                }
                else
                {
                    if ((shape&(1<<entry))==0) return false;
                    int exit=shape&~(1<<entry);
                    heading=exit==1?0:exit==2?1:exit==4?2:3;
                }
                if (flow!=null) flow[cell]|=1<<heading;
                x+=dx[heading]; z+=dz[heading];
            }
            return false;
        }
    }

    public sealed partial class SkyStory
    {
        // Device state belongs exclusively to the current step.
        public int turns,progress,heat;
        static readonly SkyCircuit[] puzzles={
            new(false,3,1,1,5,3),new(false,0,1,3,3,1,5,4),new(false,2,1,4,2,1,4,3,5,0),
            new(true,3,2,1,4,4),new(true,1,2,4,5,2,4,0),new(true,4,1,0,3,2,5,1,6,3)
        };
        public static SkyCircuit Circuit(SkyVisit v) => puzzles[v.number+(v.kind==VisitKind.Mirror?3:0)];
        public static readonly int[] PetalColors={0xffbe38,0x6ab7ff,0xff76b8,0xb394ff,0x74edb5};
        public static readonly string[] Flowers={"le souci d’or","la campanule bleue","la rose sauvage","la violette","la menthe étoilée"};
        static readonly SkyVisit[] Garden=BuildGarden();
        static SkyVisit[] BuildGarden()
        {
            var list=new System.Collections.Generic.List<SkyVisit>{
                new(11,-89,-51,"La source des racines","Dégage la source sous les racines.","Les vieux cèdres tremblent au sud-ouest.","Vole avec Sylve au milieu de l’anneau de racines.",0,Spring,0),
                new(11,54,-109,"La marche des lanternes","Retrouve l’escalier du puits.","Suis le chemin sud, puis tourne vers l’est.","À la tranchée lumineuse, rejoins la première marche.",-1),
                new(11,54,-64,"La source souterraine","Libère la source sous les Jardins.","Descends les marches, puis suis les lanternes sous terre.","Continue vers le nord à la hauteur du sol moussu.",-20,Spring,1),
                new(0,174,36,"Le puits du vent","Rends son souffle à la source perchée.","Une petite île flotte au-delà du bord est.","Ressors par la lucarne et rejoins Aurore sur l’îlot.",32,Spring,2),
                new(11,-44,0,"Canal du couchant","Raccorde le canal occidental.","Suis le sentier de bois vers l’ouest.","Tourne les coudes pour relier les deux rives.",0,Water,0),
                new(11,0,-45,"Canal du midi","Oriente les vannes du sud.","Le lit du canal rejoint les pavés du sud.","Le courant doit passer par les six coudes.",0,Water,1),
                new(0,45,0,"Canal du levant","Irrigue la dernière terrasse.","Le vent souffle sur le chemin est.","Ouvre la dernière vanne avec Aurore.",0,Water,2)
            };
            int[,] spots={{-74,39,69,67,-19,39},{76,-37,-94,-8,17,27},{-47,-95,91,-41,-28,59},
                {96,31,-81,77,32,63},{-78,-78,64,96,0,97}};
            string[] names={"Soleil","Azur","Pivoine","Prune","Jade"};
            string[] beds={"le pré à l’ouest","le talus au sud-est","les ruines au sud-ouest","le verger à l’est","le sentier sud-ouest"};
            string[] wings={"au nord-est","à l’ouest","au sud-est","au nord-ouest","près de la crête nord-est"};
            for (int n=0;n<5;n++)
            {
                list.Add(new SkyVisit(11,spots[n,0],spots[n,1],"Le parfum de "+names[n],"Cueille "+Flowers[n]+".","Cherche "+beds[n]+".","Demande le nectar à Sylve au cœur de la fleur.",0,Nectar,n));
                list.Add(new SkyVisit(11,spots[n,2],spots[n,3],"Papillon "+names[n],"Attire "+names[n]+" avec le nectar.","Une petite lumière danse "+wings[n]+".","Approche les ailes de la même couleur et offre le nectar.",0,Butterfly,n));
                list.Add(new SkyVisit(11,spots[n,4],spots[n,5],"Le retour de "+names[n],"Guide "+names[n]+" vers son parterre.","Passe par les deux corolles en vol, puis rejoins le sol.","Traverse les fleurs lumineuses. Presse P près du parterre.",0,Escort,n));
            }
            list.Add(new SkyVisit(0,0,44,"Le souffle de l’Arbre-Monde","Fais pousser les premières branches.","Je sens un courant près de la porte du tronc.","Avec Aurore, gagne la face sud du géant.",0,Beacon));
            list.Add(new SkyVisit(10,0,62,"Le tout premier ami","Gagne la confiance du petit Floréal.","Avance dans le tronc, à hauteur des racines.","À chaque geste du petit, choisis une réponse douce.",0,Trust));
            return list.ToArray();
        }
        static readonly SkyVisit[] Glacier={
            new(2,-97,-69,"Carnet égaré • 1","Lis la page du camp du lac.","Il y a une tente au sud-ouest du lac gelé.","Givre déplie le premier feuillet sous le fanion.",0,Camp,0),
            new(2,-55,93,"Carnet égaré • 2","Retrouve les traces du traîneau.","Le traîneau est passé au nord du lac.","Regarde sous le fanion du bivouac nord.",0,Camp,1),
            new(5,83,96,"Carnet égaré • 3","Lis le dernier message des mineurs.","La troisième tente se trouve de l’autre côté du plateau.","Avec Blizzard, vise le camp du nord-est.",0,Camp,2),
            new(14,80,-111,"L’entrée de la mine","Fais fleurir le lichen des mineurs.","La grande faille est au sud du troisième camp.","Appelle Floréal à l’entrée du grand escalier.",-1),
            new(2,80,-70,"La chute d’argent","Gèle la cascade de la mine.","Descends sous la montagne en suivant le lichen.","Dans la galerie, approche la cascade avec Givre.",-25,Frost),
            new(2,80,-29,"La patinoire fendue","Traverse les dalles bleues sans te précipiter.","Les dalles brillantes supportent ton poids.","Suis les cinq repères au ras du sol, puis presse P.",-25,Tiles),
            new(5,80,-24,"La grande géode","Ouvre le passage de la géode.","Des aiguilles bleues bloquent le nord de la galerie.","Demande à Blizzard de briser le barrage.",-25,Shatter),
            new(5,80,-4,"La salle du levant","Dévie le premier rayon.","Les lampes d’ambre encadrent la première salle.","Oriente chaque miroir vers le prochain cristal.",-25,VisitKind.Mirror,0),
            new(5,80,17,"La salle du prisme","Allume les six miroirs.","Suis la galerie vers le nord, au-delà de l’arche.","Le rayon doit revenir vers la gauche avant de remonter.",-25,VisitKind.Mirror,1),
            new(5,80,38,"La salle des aurores","Réunis les huit reflets.","La troisième salle est après l’arche bleue.","Le faisceau doit changer huit fois de direction.",-25,VisitKind.Mirror,2),
            new(1,80,60,"Le cœur de Cristal","Fais fondre la prison sans abîmer les piliers.","Une forme bouge sous la lumière du dernier puits.","Répartis la chaleur en suivant les trois repères.",-25,Heat),
            new(10,80,76,"La sortie des Pics","Guide Cristal à la surface.","Au fond de la mine, une lucarne laisse entrer le jour.","Avec Arc-en-ciel, monte par la lucarne puis vise son bord nord.")
        };

        public static readonly string[] NotesFromCamp={
            "Nous avons traversé le lac. Le traîneau attend au nord, près de la tente blanche.",
            "Du haut de la crête, j’ai vu le dernier fanion à l’est. Blizzard pourra lire la page gelée.",
            "La mine se trouve plein sud. La mousse de Floréal éclaire l’escalier. Cristal est toujours vivant !"
        };
        public static readonly int[] TrustChoice={1,2,0};
        public static readonly int[] Temperatures={2,4,3};
        public static bool Panel(SkyVisit v) => v.kind==Choir || v.kind==Chart || Rotary(v) || v.kind==Water || v.kind==VisitKind.Mirror || v.kind==Trust || v.kind==Heat || v.kind==Camp;
        public static int Stops(SkyVisit v) => v.kind==Parade?(v.number==0?5:6):v.kind==Whale?whalePath.Length:v.kind==VeilMaze?5:v.kind==Airway?courses[v.number].Length:v.kind==Convoy?ferry.Length-1:v.kind==Escort?2:v.kind==Tiles?5:0;
        public Vector3 Waypoint(Valley land,int i)
        {
            var v=Current(i);
            if (v.kind==Cart && progress<RailLegs) return RailAt(land,progress);
            if (progress>=Stops(v)) return Goal(land,i);
            if (v.kind==Parade) return ParadePoint(land,v.number,progress);
            if (v.kind==Whale) return aboard?(Vector3)land.Peaks[i]+whalePath[progress]:Buoy(land,progress);
            if (v.kind==VeilMaze) return MoonDoor(land,progress);
            if (v.kind==Airway) return (Vector3)land.Peaks[i]+courses[v.number][progress];
            if (v.kind==Convoy) return (Vector3)land.Peaks[i]+ferry[progress+1];
            if (v.kind==Tiles)
            {
                int dx=progress==0?0:progress<3?-3:3;
                return (Vector3)land.Peaks[i]+new Vector3(80.5f+dx,-23.9f,-52.5f+progress*5);
            }
            var prev=Garden[step-1].Position(land,i);
            var end=Goal(land,i);
            float t=progress==0?.33f:.74f;
            Vector3 p=prev*(1-t)+end*t;
            return p+new Vector3(progress==0?-9:9,progress==0?24:19,0);
        }
        // A straight line to the next outdoor objective would hit the roof.
        // Show the opening first, then guide the rider vertically until clear.
        public Vector3 Guide(Valley land,int i,Vector3 feet,out int exit)
        {
            exit=0;
            Vector3 p=land.Peaks[i],f=feet-p;
            if (i==3 && Current(i).kind==Convoy && progress<Stops(Current(i)) && (Ferry(land)-feet).sqrMagnitude>36*36)
                return Ferry(land);
            bool garden=i==0 && step==3 && f.x>=42 && f.x<=66 && f.z>=-86 && f.z<=-55;
            bool mine=i==1 && step==Glacier.Length-1 && f.x>=63 && f.x<=98 && f.z>=45 && f.z<=79;
            if ((!garden && !mine) || f.y>=1) return Waypoint(land,i);
            var centre=garden?new Vector3(54.5f,-17,-74.5f):new Vector3(80.5f,-22,71.5f);
            bool aligned=Abs(f.x-centre.x)<=2.65f && Abs(f.z-centre.z)<=2.65f;
            exit=aligned?2:1;
            return p+new Vector3(centre.x,aligned?5:centre.y,centre.z);
        }

        public bool Pass(Valley land,SkyQuest q,int breed,bool mounted,bool adult,Vector3 feet)
        {
            if (q.story!=this || !q.Mission || q.Pilot!=breed || !mounted || !adult || land.Layout!=SkyLayout.Realms) return false;
            var v=Current(q.Leg);
            if (progress>=Stops(v)) return false;
            Vector3 d=feet-Waypoint(land,q.Leg);
            if (v.kind==Whale && !aboard) return false;
            if (v.kind==VeilMaze && (shadow!=(progress%2!=0) || Abs(d.x)>3 || Abs(d.z)>3 || Abs(d.y)>3)) return false;
            if (v.kind==Tiles)
            {
                if (Abs(d.x)>1.65f || Abs(d.y)>2.35f || Abs(d.z)>1.8f) return false;
            }
            else if (d.sqrMagnitude>36) return false;
            if (v.kind==Convoy)
            {
                if (ferryTravel<1) return false;
                if (progress+1<Stops(v)) ferryTravel=0;
            }
            progress++;
            if (v.kind==Whale && progress==Stops(v)) aboard=false;
            return true;
        }
        public void ClearDevice() { turns=progress=heat=0; ferryTravel=0; aboard=false; }
        void RepairDevice(int i)
        {
            if (i>=7 || Done(i)) { ClearDevice(); return; }
            var v=Current(i);
            ferryTravel=v.kind==Convoy && ferryTravel>=0 ? Clamp01(ferryTravel) : 0;
            progress=Clamp(progress,0,v.kind==Choir?Chords(v):v.kind==Cart?RailLegs:v.kind==Chart?8:v.kind==Trust?3:v.kind==Camp?1:Stops(v));
            if (v.kind==Chart) ValidateMap(v);
            else turns&=0xffff;
            aboard=aboard && v.kind==Whale && progress<Stops(v);
            heat&=511;
        }
        public int Warmth(int k) => (heat>>(k*3))&7;
        public bool Adjust(SkyVisit v,int k)
        {
            if (k<0) return false;
            if (v.kind==Choir)
            {
                if (progress>=Chords(v) || KeyAt(v,progress)!=k) return false;
                progress++;
                return true;
            }
            if (v.kind==Chart) return SwapMap(v,k);
            if (Rotary(v)) return TurnWheel(v,k);
            switch (v.kind)
            {
                case Water: case VisitKind.Mirror:
                    if (k>=Circuit(v).parts.Length) return false;
                    turns=Circuit(v).Rotate(turns,k); return true;
                case Heat:
                    if (k>2) return false;
                    int n=(Warmth(k)+1)%6;
                    heat=(heat&~(7<<(3*k))) | (n<<(3*k));
                    return true;
                case Trust:
                    if (progress>=3 || k!=TrustChoice[progress]) return false;
                    progress++; return true;
                case Camp: progress=1; return true;
                default: return false;
            }
        }
        public bool Solved(SkyVisit v)
        {
            switch(v.kind)
            {
                case Gear: case Vane: return NextPiece(v)<0;
                case Rays: return RaysLit(v)==127;
                case Choir: return progress==Chords(v);
                case Chart: return MapComplete(v);
                case Phase: return InPhase(v);
                case Cart: return progress==RailLegs;
                case Water: case VisitKind.Mirror: return Circuit(v).Trace(turns);
                case Heat: return Warmth(0)==Temperatures[0] && Warmth(1)==Temperatures[1] && Warmth(2)==Temperatures[2];
                case Trust:return progress==3;
                case Camp:return progress==1;
                default:return progress>=Stops(v);
            }
        }
    }
}
