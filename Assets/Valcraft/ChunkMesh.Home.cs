using UnityEngine;
using static Valcraft.Valley;

namespace Valcraft
{
    internal sealed partial class TerrainGeometry
    {
        // Model coordinates in sixteenths of a block, with the front facing the builder.
        void Furniture(Vector3Int p,Block block,int style)
        {
            bool second=(style&Second)!=0, switched=(style&Switched)!=0;
            Vector3 forward=Facing(style), right=Vector3.Cross(Vector3.up,forward);
            Vector3 center=(Vector3)p+new Vector3(.5f,0,.5f);
            const Block oak=Block.Planks, dark=Block.Cedar, gold=(Block)55;
            Block quilt=(Block)(54+BuildingPlans.Fabric(style));
            void Box(float x,float y,float z,float w,float h,float d,Block tile)
            {
                Vector3 Point(float a,float b,float c) =>
                    center+(right*(a-8)+Vector3.up*b+forward*(c-8))/16;
                Vector3 middle=Point(x+w/2,y+h/2,z+d/2);
                Vector3 size=new Vector3(w,h,d)/32;
                foreach (var n in Normals)
                {
                    Vector3 u=n.x==0 ? Vector3.right : Vector3.forward;
                    Vector3 v=n.y==0 ? Vector3.up : Vector3.forward;
                    if (Vector3.Dot(Vector3.Cross(u,v),n)<0) u=-u;
                    Vector3 Scale(Vector3 axis) => right*(axis.x*size.x)+Vector3.up*(axis.y*size.y)+forward*(axis.z*size.z);
                    var m=middle+Scale(n);
                    u=Scale(u); v=Scale(v);
                    vertices.Add(m-u-v); vertices.Add(m+u-v); vertices.Add(m+u+v); vertices.Add(m-u+v);
                    float shade=n.y>0 ? 1 : n.y<0 ? .53f : n.x!=0 ? .72f : .91f;
                    for (int i=0;i<4;i++) colors.Add(new Color(shade,shade,shade,1));
                    Face((int)tile);
                }
            }

            void Legs(int h)
            {
                for (int x=1;x<=12;x+=11)
                for (int z=1;z<=12;z+=11) Box(x,0,z,3,h,3,dark);
            }
            switch (block)
            {
                case Block.Roost:
                    Box(1,0,1,14,3,14,dark);
                    Box(2,3,2,12,2,12,gold);
                    Block ribbon=(Block)(54+(style&3));
                    for (int k=0;k<4;k++)
                    {
                        Box(0,2,0,14,3,2,oak);
                        Box(0,5,0,14,1.5f,2,ribbon);
                        Box(0,6,0,2,2,2,gold);
                        (right,forward)=(forward,-right);
                    }
                    break;
                case Block.Door:
                    if (switched)
                    {
                        center-=right*(6.5f/16);
                        (right,forward)=(forward,-right);
                    }
                    Box(0,0,6.5f,2,16,3,dark);
                    Box(14,0,6.5f,2,16,3,dark);
                    if (second)
                    {
                        Box(2,0,7,12,3,2,oak);
                        Box(2,13,7,12,3,2,oak);
                        Box(2,3,7.8f,12,10,.4f,Block.Window);
                    }
                    else
                    {
                        Box(2,0,7,12,16,2,oak);
                        Box(2,1,6.75f,12,2,2.5f,dark);
                        Box(2,12,6.75f,12,2,2.5f,dark);
                        Box(11,12,5.5f,2,2,5,gold);
                    }
                    break;
                case Block.Window:
                    Box(0,0,6.8f,16,16,2.4f,Block.Window);
                    Box(0,0,5,16,1,6,oak);
                    break;
                case Block.Stairs:
                    Box(0,0,0,16,8,16,oak);
                    Box(0,8,8,16,8,8,oak);
                    break;
                case Block.Lamp:
                    Box(3,0,3,10,2,10,dark);
                    Box(6,2,6,4,4,4,gold);
                    Box(2,6,2,12,8,12,switched ? Block.Shale : Block.Lantern);
                    Box(4,14,4,8,1,8,dark);
                    Box(6,15,6,4,1,4,gold);
                    break;
                case Block.Bed:
                    for (int x=0;x<=13;x+=13) Box(x,0,second?13:0,3,4,3,dark);
                    Box(0,4,0,16,2,16,oak);
                    Box(0,6,0,16,1,16,Block.Wool);
                    if (second) Box(0,7,5,16,2,11,Block.Wool);
                    if (second)
                    {
                        Box(0,7,0,16,3,5,quilt);
                        Box(2,9,7,12,1,7,Block.Snow);
                    }
                    else
                    {
                        Box(0,7,0,16,3,16,quilt);
                        Box(0,9.1f,2,16,1,2,gold);
                    }
                    break;
                case Block.Table:
                    Legs(13);
                    Box(0,13,0,16,3,16,Block.Parquet);
                    break;
                case Block.Chair:
                    Legs(6);
                    Box(1,6,1,14,2,14,oak);
                    Box(2,8,2,12,1,10,quilt);
                    Box(1,8,12,3,8,3,dark);
                    Box(12,8,12,3,8,3,dark);
                    Box(4,12,12,8,4,3,oak);
                    break;
                case Block.Bookshelf:
                    Box(0,0,14,16,16,2,dark);
                    for (int x=0;x<=14;x+=14) Box(x,0,3,2,16,11,oak);
                    for (int y=0;y<=14;y+=7) Box(2,y,3,12,2,11,oak);
                    for (int i=0;i<12;i++)
                    {
                        Block book=(Block)(54+(i*3)%5);
                        Box(2+i%6*2,2+i/6*7,4+i%2,1.9f,4+i%2,8,book);
                        Box(2+i%6*2,3+i/6*7,3.95f+i%2,1.9f,.4f,.1f,gold);
                    }
                    break;
            }
        }
    }
}
