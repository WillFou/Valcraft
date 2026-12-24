using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckHome()
        {
            var state=player.State;
            var bag=player.Workshop;
            state.riding=state.flying=state.balloon=false;
            Equip(Tool.None);
            OpenWorkshop();
            for (int i=32;i<40;i++)
            {
                SelectRecipe(i);
                var r=SelectedRecipe;
                for (int n=0;n<r.FirstCost;n++) bag.Collect(r.First);
                for (int n=0;n<r.SecondCost;n++) bag.Collect(r.Second);
                if (i==32 || i==36) Capture(i==32 ? "Maison" : "Meubles");
                int before=bag.Count(r.Output);
                MakeRecipe();
                Require(bag.Count(r.Output)==before+r.Yield,"Craft "+r.Name);
            }
            Play();
            var origin=new Vector3Int(96,39,62);
            Vector3Int At(int x,int y,int z) => origin+new Vector3Int(x,y,z);
            for (int x=-5;x<=5;x++)
            for (int z=-6;z<=3;z++)
            {
                valley.Set(At(x,-1,z),Block.Parquet);
                if (z==3 || Mathf.Abs(x)==5)
                    for (int y=0;y<4;y++) valley.Set(At(x,y,z),y==3 ? Block.Cedar : Block.Planks);
            }
            terrain.Refresh(At(-5,-1,-6),At(5,3,3));
            state.feet=(Vector3)At(0,0,-4)+new Vector3(.5f,.001f,.5f);
            void Place(Block b,int x,int y,int z,int yaw=0)
            {
                state.yaw=yaw;
                state.selection=(int)b-1;
                adjacent=At(x,y,z);
                Require(Edit(false) && valley.Get(adjacent)==b,"Place "+b);
            }
            var door=At(-1,0,3);
            valley.Set(door,Block.Air);
            adjacent=door;
            state.selection=(int)Block.Door-1;
            Require(!Edit(false) && bag.Count(Block.Door)==1,"No room for door");
            valley.Set(door+Vector3Int.up,Block.Air);
            Place(Block.Door,-1,0,3);
            hit=door+Vector3Int.up;
            var inside=(Vector3)door+new Vector3(.5f,.001f,.5f);
            Require(player.Blocked(inside) && HomeClick() && !player.Blocked(inside),"Open both door halves");
            var start=state.feet;
            state.feet=inside;
            Require(HomeClick() && valley.Passage(door),"Prevent closing on player");
            state.feet=start;
            HomeClick();
            for (int x=0;x<3;x++)
            {
                valley.Set(At(x,1,3),Block.Air);
                Place(Block.Window,x,1,3);
            }
            Place(Block.Bed,3,0,1);
            Place(Block.Table,1,0,1);
            Place(Block.Lamp,1,1,1);
            Place(Block.Chair,0,0,1,270);
            Place(Block.Bookshelf,-2,0,2);
            Place(Block.Stairs,-3,0,0);
            Place(Block.Stairs,-3,1,1);
            state.feet=(Vector3)At(-3,0,-1)+new Vector3(.5f,.001f,.5f);
            for (int i=0;i<31;i++) player.Step(Vector3.forward,false,false,1f/60);
            Require(state.feet.y>=origin.y+2 && state.feet.z>origin.z+1.6f,"Climb two stairs without jumping");
            state.feet=start;
            state.pitch=6;
            state.elapsed=DayLength*.65f;
            Sky();
            player.wind=0;
            toastUntil=selectionTime=-10;
            eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
            UpdateTarget();
            Capture("ChezMoi");
            float lit=wallBrightness;
            hit=At(1,1,1);
            Require(HomeClick() && (valley.Style(hit)&Valley.Switched)!=0,"Switch lamp off");
            Capture("SansLampe");
            Require(Screen.width==0 || lit>wallBrightness+.05f,"Wall darkens when the lamp is switched off");
            Require(save.Write(state,valley),"Save room");
            var data=save.Load();
            var room=new Valley(data.changes,data.chests);
            Require(room.Style(hit)==Valley.Switched && room.Style(At(0,0,1))==3 &&
                room.Style(At(3,0,2))==Valley.Second,"Reload lamp, chair and pillow");
            HomeClick();
            hit=At(3,0,2);
            Require(HomeClick() && !Night && daylight>.9f,"Sleep until morning");
            UpdateTarget();
            Capture("Matin");
            hit=At(3,0,2);
            Require(Edit(true) && valley.Get(At(3,0,1))==Block.Air && bag.Count(Block.Bed)==1,"Recover bed once");
            hit=door+Vector3Int.up;
            Require(Edit(true) && valley.Get(door)==Block.Air && bag.Count(Block.Door)==1,"Recover door once");
        }
    }
}
