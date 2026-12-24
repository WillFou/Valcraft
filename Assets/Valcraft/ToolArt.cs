using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    // Pixel coordinates are measured from the top left of each 24-pixel sprite.
    public static class ToolArt
    {
        const int Ink=0x091727, Steel=0x8ca9ce, Edge=0xe6fcff, Shade=0x435880,
            Copper=0xb86235, Wood=0x703549, Gold=0xffbd49, Sun=0xfff39c,
            Mint=0x40e9ce, Sea=0x137490, Red=0xf05261, Pink=0xffa4ac;

        public static Texture2D Icon(Tool tool)
        {
            const int n=24;
            var grid=new int[n,n];
            void Dot(int x,int y,int c)
            {
                if (x>=1 && x<n-1 && y>=1 && y<n-1) grid[x,y]=c;
            }
            void Rect(int x,int y,int width,int height,int c)
            {
                for (int i=0;i<width;i++)
                for (int j=0;j<height;j++) Dot(x+i,y+j,c);
            }
            void Stroke(int x,int y,int a,int b,int width,int c)
            {
                int steps=Max(1,Max(Abs(x-a),Abs(y-b)));
                for (int i=0;i<=steps;i++)
                    Rect(RoundToInt(x+(a-x)*i/(float)steps)-width/2,
                        RoundToInt(y+(b-y)*i/(float)steps)-width/2,width,width,c);
            }
            void Disc(int x,int y,int radius,int c)
            {
                for (int i=-radius;i<=radius;i++)
                for (int j=-radius;j<=radius;j++)
                    if (i*i+j*j<=radius*radius+radius/2) Dot(x+i,y+j,c);
            }
            void Handle(int x,int y)
            {
                Stroke(4,20,x,y,4,Wood);
                Stroke(4,19,x,y-1,2,Copper);
                Stroke(3,19,x-1,y-1,1,Gold);
                Stroke(3,17,6,20,1,Sun);
            }
            switch (tool)
            {
                case Tool.Pick:
                    Handle(17,7);
                    Stroke(5,3,12,4,3,Shade); Stroke(12,4,19,11,5,Shade);
                    Stroke(19,11,21,19,3,Shade);
                    Stroke(4,3,12,3,2,Edge); Stroke(12,3,20,11,3,Steel);
                    Stroke(20,11,21,19,1,Edge); Stroke(12,2,21,11,1,Edge);
                    Rect(13,5,5,5,Copper); Rect(14,5,4,4,Gold); Rect(15,6,2,2,Sun);
                    break;
                case Tool.Spade:
                    Handle(15,9);
                    for (int i=0;i<12;i++)
                    for (int j=0;j<12;j++)
                        if (i+j>=4 && i+j<=17 && i-j<9 && j-i<7)
                            Dot(10+i,2+j,i+j<7 ? Edge : i>j ? Steel : Shade);
                    Stroke(11,12,17,6,2,Edge); Stroke(9,11,13,15,2,Gold);
                    break;
                case Tool.Saw:
                    for (int i=0;i<14;i++)
                    {
                        int w=2+i/4;
                        Stroke(20-i,3+i,20-i+w,3+i+w,2,Steel);
                        Dot(19-i,2+i,Edge);
                        if (i%2==1) Rect(20-i+w,3+i+w,2,2,Shade);
                    }
                    Stroke(4,12,11,19,3,Gold); Stroke(2,15,8,21,3,Copper);
                    Stroke(2,15,5,12,2,Sun); Stroke(8,21,11,18,2,Wood);
                    break;
                case Tool.Shears:
                    Stroke(4,3,16,16,3,Shade); Stroke(4,2,16,15,1,Edge);
                    Stroke(7,16,20,3,3,Steel); Stroke(7,15,20,2,1,Edge);
                    Disc(6,17,4,Red); Disc(17,17,4,Red);
                    Disc(6,17,2,0); Disc(17,17,2,0);
                    Disc(12,10,2,Gold); Dot(12,10,Sun);
                    break;
                case Tool.Mallet:
                    Handle(14,10);
                    Stroke(8,6,17,15,8,Wood); Stroke(9,5,18,14,7,Copper);
                    Stroke(11,2,21,12,2,Gold);
                    Stroke(7,8,13,2,2,Sun); Stroke(15,16,21,10,2,Gold);
                    Stroke(11,12,17,6,2,Wood);
                    break;
                case Tool.Trowel:
                    Handle(12,12);
                    for (int i=0;i<15;i++)
                    for (int j=0;j<15;j++)
                        if (i+j>=10 && i+j<=18 && i+3*j>=14 && j+3*i>=14)
                            Dot(21-i,2+j,i>j ? Edge : Steel);
                    Stroke(13,10,20,3,1,Shade); Stroke(10,11,13,14,2,Mint);
                    break;
                case Tool.Plumb:
                    Rect(4,3,16,4,Copper); Rect(4,2,16,2,Gold); Rect(9,1,6,6,Sun);
                    Stroke(12,6,12,14,1,Edge); Rect(10,11,5,2,Gold);
                    for (int i=0;i<9;i++)
                    {
                        int w=Min(3,8-i);
                        Rect(12-w,13+i,w*2+1,1,Shade); Rect(12-w,13+i,w+1,1,Steel);
                    }
                    Rect(10,13,2,4,Edge);
                    break;
                case Tool.Brush:
                    Handle(11,13);
                    Stroke(13,10,18,5,8,Gold); Stroke(17,4,20,7,4,Mint);
                    Stroke(12,7,17,12,4,Sea); Stroke(11,6,18,13,1,Mint);
                    Stroke(9,9,15,15,3,Steel); Stroke(8,8,14,14,1,Edge);
                    Rect(20,13,2,3,Mint);
                    break;
                case Tool.Scope:
                    Stroke(4,20,17,7,5,Sea); Stroke(4,19,17,6,2,Mint);
                    Stroke(10,13,18,5,7,Copper); Stroke(9,12,17,4,2,Gold);
                    Stroke(3,17,7,21,2,Gold); Stroke(7,10,13,16,2,Sun);
                    Disc(17,6,5,Gold); Disc(17,6,4,Sea); Disc(18,5,2,Mint); Dot(17,4,Edge);
                    break;
                case Tool.Compass:
                    Disc(12,4,3,Gold); Disc(12,4,1,Ink);
                    Disc(12,13,9,Copper); Disc(12,12,9,Gold); Disc(12,12,7,Ink);
                    for (int i=0;i<4;i++) Rect(11+(i%2==0 ? (i-1)*6 : 0),11+(i%2==1 ? (i-2)*6 : 0),2,2,Sun);
                    Stroke(8,16,12,12,3,Steel); Stroke(12,12,16,8,3,Red);
                    Dot(17,7,Pink); Dot(7,17,Edge); Disc(12,12,1,Sun);
                    break;
                case Tool.Tape:
                    Rect(2,14,19,6,Gold); Rect(2,14,19,2,Sun);
                    for (int i=3;i<19;i+=3) Rect(i,17,1,3,Wood);
                    Rect(1,14,2,7,Steel); Disc(14,11,8,Sea); Disc(14,10,7,Mint);
                    Disc(14,10,5,Ink); Disc(14,10,3,Gold); Rect(12,8,3,2,Sun);
                    break;
                case Tool.Hoe:
                    Handle(15,6); Stroke(7,3,18,8,4,Steel); Stroke(7,3,5,8,3,Edge);
                    Stroke(8,2,19,7,1,Edge); Rect(13,4,4,4,Gold); break;
                case Tool.Bucket: case Tool.Water:
                    Disc(13,10,8,Steel); Disc(13,10,6,0);
                    if (tool==Tool.Water) { Stroke(9,17,3,10,4,Sea); Stroke(2,12,5,8,2,Gold); }
                    Rect(6,10,15,11,tool==Tool.Water ? Sea : Steel);
                    Rect(6,10,15,2,Edge); Rect(8,12,3,8,Mint); Rect(6,19,15,2,Shade);
                    break;
                case Tool.Balloon:
                    Disc(12,9,8,Red);
                    for (int j=-7;j<=7;j++)
                    {
                        int w=RoundToInt(Sqrt(49-j*j)*.68f);
                        Rect(12-w,9+j,w*2+1,1,Sun);
                        Rect(12-w/2,9+j,w+1,1,Sea);
                    }
                    Rect(8,14,9,2,Gold);
                    Rect(9,16,1,4,Wood); Rect(15,16,1,4,Wood);
                    Rect(9,19,7,3,Copper); Rect(9,19,7,1,Gold);
                    break;
                case Tool.Anchor:
                    Rect(4,18,16,4,Shade); Rect(6,16,12,4,Gold); Rect(7,15,10,2,Sun);
                    for (int i=-6;i<=6;i++)
                    {
                        int w=(6-Abs(i))*3/4;
                        Rect(12-w,8+i,2*w+1,1,Sea); Rect(12-w,8+i,w+1,1,Mint);
                    }
                    Rect(10,6,2,4,Edge);
                    Stroke(4,5,4,9,1,Sun); Stroke(3,7,5,7,1,Sun);
                    Stroke(19,8,19,12,1,Sun); Stroke(18,10,20,10,1,Sun);
                    break;
            }
            var texture=new Texture2D(n,n,TextureFormat.RGBA32,false) { filterMode=FilterMode.Point };
            for (int x=0;x<n;x++)
            for (int y=0;y<n;y++)
            {
                int c=grid[x,y];
                if (c==0)
                    for (int i=Max(0,x-1);i<=Min(n-1,x+1);i++)
                    for (int j=Max(0,y-1);j<=Min(n-1,y+1);j++)
                        if (grid[i,j]!=0) c=Ink;
                texture.SetPixel(x,n-1-y,c==0 ? Color.clear : (Color)Palette.RGB(c));
            }
            texture.Apply();
            return texture;
        }
    }
}
