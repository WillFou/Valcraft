using System;

namespace Valcraft
{
    internal static class Winter
    {
        public const int Floor=32;
        // Coordinates in this file are relative to the centre of the northern lake.
        public static float Shore(int x,int z,float phase)
        {
            double theta=Math.Atan2(z,x);
            return (float)(17+2.35*Math.Sin(theta*3+phase)+1.55*Math.Cos(theta*5-phase)+.69*Math.Sin(theta*9+phase));
        }

        public static bool Frozen(int x,int z,float phase)
        {
            if (Math.Abs(x)>23 || Math.Abs(z)>23) return false;
            float radius=Shore(x,z,phase);
            return x*x+z*z<radius*radius;
        }

        // Two offset chambers, a walkable spine and a lower gallery to the west.
        // Generated before player edits, so a mined crystal stays mined after reloading.
        public static void Carve(int x,int z,float phase,int hash,Block[] column,int start)
        {
            int b=z-32;
            if (Math.Abs(x)>17 || b< -12 || b>14) return;
            double mass=1-Math.Pow((x+1)/16.0,2)-Math.Pow((b-1)/13.0,2);
            if (mass<=0) return;
            int roof=(int)(mass*(11+1.6*Math.Cos(x*.52+b*.25+phase)+Math.Sin(b*.72+phase)));
            if (roof<1) return;
            int bottom=start+Floor;
            for (int j=1;j<=roof;j++)
                column[bottom+j]=j==roof ? Block.Snow : j>=roof-2 ? Block.Shale : Block.Polar;
            double hall=1-x*x/49.0-b*b/36.0;
            double annex=1-(x+8)*(x+8)/16.0-(b-2)*(b-2)/16.0;
            bool throat=Math.Abs(x)<=2 && b<0;
            bool link=x<0 && x>=-8 && b>=0 && b<=2;
            if (!throat && !link && hall<=0 && annex<=0) return;
            double room=Math.Max(hall,annex*.78);
            int ceiling=Math.Max(throat?4:link?3:2,2+(int)(room*5));
            if (Math.Abs(x)>=3 && !link) ceiling=Math.Min(ceiling,roof-1);
            if (ceiling<1) return;
            column[bottom]=x<=-6 && annex>.45 ? Block.Ice : Block.Polar;
            for (int j=1;j<=Math.Min(ceiling,roof);j++) column[bottom+j]=Block.Air;
            bool path=(Math.Abs(x)<=1 && b<=1) || link;
            if (ceiling<roof && hash%4==0)
            {
                int length=Math.Min(ceiling-(path?3:2),1+(hash/7)%3);
                for (int k=0;k<length;k++) column[bottom+ceiling-k]=k==length-1?Block.Frost:Block.Ice;
            }
            if (!path && room<.72 && hash%7==0)
            {
                int height=Math.Min(ceiling,1+(hash/11)%3);
                for (int j=1;j<=height;j++) column[bottom+j]=j==height?Block.Frost:Block.Ice;
            }
            if ((Math.Abs(x)==3 && b==-3) || (x==-9 && b==3) || (x==0 && b==3))
            {
                column[bottom+1]=Block.Lantern;
                column[bottom+2]=Block.Frost;
            }
        }
    }

    // Horizontal acceleration, braking and air steering in metres per second squared.
    internal static class Glide
    {
        public static float Rate(bool grounded,float speedSquared,float wishSquared,float alignment)
        {
            if (!grounded) return 1.1f;
            if (wishSquared<.001f) return 3.65f;
            if (alignment<0) return 12f;
            return speedSquared<2 ? 15f : 8.5f;
        }
    }
}
