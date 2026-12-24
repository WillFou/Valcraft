using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckRefuge()
        {
            var state=player.State;
            var bag=player.Workshop;
            var origin=new Vector3Int(95,36,82);
            var positions=new[]{origin+Vector3Int.left*3,origin+Vector3Int.right*3,origin,
                origin+new Vector3Int(-3,0,4),origin+new Vector3Int(0,0,4),origin+new Vector3Int(3,0,4)};
            for (int x=-6;x<=6;x++)
            for (int z=-8;z<=6;z++)
            {
                var cell=origin+new Vector3Int(x,-1,z);
                valley.Set(cell,Block.Parquet);
                if (Mathf.Abs(x)==6 || z==6)
                    valley.Set(cell+Vector3Int.up,Block.Fence);
            }
            terrain.Refresh(origin-new Vector3Int(6,1,8),origin+new Vector3Int(6,0,6));
            var start=(Vector3)origin+new Vector3(.5f,.01f,-5);
            void View()
            {
                state.feet=start;
                state.yaw=0;
                state.pitch=6;
                eye.transform.SetPositionAndRotation(player.Eyes,player.Rotation);
                toastUntil=selectionTime=-5;
                UpdateTarget();
            }
            View();
            for (int i=0;i<12;i++) bag.Collect(Block.Planks);
            for (int i=0;i<6;i++) bag.Collect(Block.Pine);
            OpenWorkshop();
            SelectRecipe(31);
            batches=6;
            Capture("Nids");
            MakeRecipe();
            Require(player.Selected==Block.Roost && bag.Count(Block.Roost)==6,"Craft six nests");
            Play();
            foreach (var p in positions)
            {
                adjacent=p;
                Require(Edit(false) && valley.Get(p)==Block.Roost,"Build nest");
            }
            void Visit(int index)
            {
                hit=positions[index];
                targeting=true;
                Require(HomeClick() && mode==ScreenMode.Refuge && site==hit,"Right click nest");
            }
            Visit(2);
            resident=4;
            Adopt();
            Require(!Breed(4).found,"No breeding without parents");
            Visit(0);
            RenderPreview();
            ClickMenu(new Vector2(mid+225,533));
            Require(Drake.roost==positions[0] && !state.followDragon && !wyrm.gameObject.activeSelf,"Adult stays home");
            Visit(0);
            resident=1;
            Install();
            Require(Breed(1).roost.y==0 && Occupant(site)==0,"Protect occupied nest");
            Visit(1);
            resident=1;
            Ribbon();
            Install();
            Visit(2);
            RenderPreview();
            ClickMenu(buttons.Find(b=>b.action==MenuAction.Resident && b.index==4).bounds.center);
            Require(resident==4 && Missing()==null,"Select Sirocco");
            Capture("Refuge");
            ClickMenu(new Vector2(mid+232,500));
            Require(Breed(4).found && residents[4].egg && !Breed(4).Hatched,"Hybrid egg appears");
            View();
            Capture("OeufRare");
            AdvanceRefuge(21);
            Require(Breed(4).Hatched && residents[4].body && !residents[4].egg.gameObject.activeSelf,"Hatch while away");
            Capture("Dragonnerie");
            state.elapsed=DayLength*.65f;
            AdvanceRefuge(5);
            Require(residents[0].activity==0,"Residents settle at night");
            state.elapsed=0;
            Visit(3);
            resident=2;
            Install();
            Visit(4);
            resident=5;
            Adopt();
            AdvanceRefuge(21);
            Visit(5);
            resident=10;
            bag.Collect(Block.Diamond);
            int diamonds=bag.Count(Block.Diamond);
            Adopt();
            Require(!Breed(10).found && bag.Count(Block.Diamond)==diamonds,"Legend locked until trained");
            for (int i=4;i<=5;i++)
            {
                chosen=i;
                ChooseDragon();
                AdvanceRefuge(0);
                Require(!residents[i].body.gameObject.activeSelf && wyrm.gameObject.activeSelf,"No duplicate on recall");
                for (int j=0;j<3;j++)
                {
                    bag.Collect(Block.Wheat);
                    FeedDragon();
                    AdvanceDragon(11);
                }
                Require(Drake.Adult,"Raise hybrid");
                state.feet=new Vector3(94,83,90);
                ToggleRide();
                for (int step=0;step<500;step++)
                {
                    state.yaw=step*3;
                    player.Step(Vector3.forward,false,false,.06f);
                }
                Require(Drake.Trained,"Train by flying");
                if (i==4)
                {
                    PoseDragon();
                    RideCamera();
                    Capture("Champion");
                    UsePower();
                    Require(player.wind==10 && Drake.recharge==6,"Champion fire wind");
                }
                ToggleRide();
                if (i==5)
                {
                    state.feet=new Vector3(100.5f,70.1f,90.5f);
                    state.yaw=0;
                    UsePower();
                    Require(valley.Get(100,69,102)==Block.Ice,"Extended ice bridge");
                }
                View();
                AdvanceRefuge(0);
            }
            Visit(5);
            resident=10;
            Adopt();
            Require(Breed(10).found && bag.Count(Block.Diamond)==diamonds-1,"Legendary egg costs one diamond");
            AdvanceRefuge(21);
            chosen=10;
            ChooseDragon();
            OpenKingdom();
            Capture("RoyaumeHybride");
            Play();
            AdvanceDragon(9);
            AdvanceRefuge(0);
            Visit(5);
            Capture("Legende");
            Require(save.Write(state,valley),"Save refuge");
            var data=save.Load();
            var restoredWorld=new Valley(data.changes,data.chests);
            var restored=new Explorer(restoredWorld,data,true);
            Require(restored.State.breed==10 && restored.State.Active.Hatched && restored.State.Active.roost==positions[5] &&
                restored.State.companions[3].Trained && restoredWorld.Style(positions[1])==1,"Reload legend, training and nest colour");
            Play();
            for (int j=0;j<3;j++)
            {
                bag.Collect(Block.Wheat);
                FeedDragon();
                AdvanceDragon(11);
            }
            ToggleRide();
            UsePower();
            Require(player.wind==12 && Drake.recharge>0,"Legendary flight power");
            ToggleRide();
            hit=positions[2];
            Require(Edit(true) && Breed(4).roost.y==0 && Breed(4).Trained && residents[4]==null,"Recover nest without losing dragon");
        }
    }
}
