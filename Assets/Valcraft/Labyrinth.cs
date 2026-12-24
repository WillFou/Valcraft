namespace Valcraft
{
    // Five by five rooms. Each room has a 3x3 interior and shares its four walls.
    // Work on integers only, independently from the order in which chunks load.
    public sealed class Labyrinth
    {
        public const int Side=5, Count=25, Start=2, Exit=22;
        readonly int[] edges=new int[Count];
        public readonly int[] Stones=new int[3];
        public readonly int[] Order=new int[3];
        uint state;
        int Roll(int n)
        {
            state=unchecked(state*1664525u+1013904223u);
            return (int)((state>>8)%(uint)n);
        }

        public Labyrinth(int seed)
        {
            state=unchecked((uint)seed);
            var stack=new int[Count];
            var visited=new bool[Count];
            var options=new int[4];
            int depth=0;
            visited[Start]=true;
            stack[0]=Start;
            while (depth>=0)
            {
                int cell=stack[depth], n=0;
                if (cell%Side>0 && !visited[cell-1]) options[n++]=cell-1;
                if (cell%Side<4 && !visited[cell+1]) options[n++]=cell+1;
                if (cell>=Side && !visited[cell-Side]) options[n++]=cell-Side;
                if (cell<20 && !visited[cell+Side]) options[n++]=cell+Side;
                if (n==0) { depth--; continue; }
                int next=options[Roll(n)];
                edges[cell]|=1<<next;
                edges[next]|=1<<cell;
                visited[next]=true;
                stack[++depth]=next;
            }
            // Distribute the pedestals in three different bands, avoiding both doors.
            Stones[0]=Roll(2)+5*Roll(2);
            Stones[1]=3+Roll(2)+5*(1+Roll(2));
            Stones[2]=15+Roll(5);
            Order[0]=Roll(3);
            Order[1]=(Order[0]+1+Roll(2))%3;
            Order[2]=3-Order[0]-Order[1];
        }
        public static int X(int cell) => cell%5*4-8;
        public static int Z(int cell) => cell/5*4-8;
        public bool Wall(int x,int z)
        {
            int u=x+10,v=z+10;
            if (v==0 && u>=9 && u<=11) return false;
            if (u<=0 || v<=0 || u>=20 || v>=20) return true;
            if (u%4==0 && v%4==0) return true;
            int cell=u/4+(v/4)*5;
            if (u%4==0) return (edges[cell] & (1<<(cell-1)))==0;
            if (v%4==0) return (edges[cell] & (1<<(cell-5)))==0;
            return false;
        }
        public int Advance(int step,int stone)
        {
            if (step>=3) return 3;
            return step>=0 && stone==Order[step]?step+1:0;
        }
    }
}
