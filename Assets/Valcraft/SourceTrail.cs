using System;
using UnityEngine;

namespace Valcraft
{
    [Serializable]
    public sealed class SourceTrail
    {
        public int visited, deliveries, relics, secrets;
        public int[] steps=new int[3];
        public bool guidance=true;
        public bool Helped(int i) => (deliveries & (1<<i))!=0;
        public bool Solved(int i) => steps[i]==3;
        public bool Claimed(int i) => (relics & (1<<i))!=0;
        public int Total => (relics&1)+((relics>>1)&1)+((relics>>2)&1);

        public void Restore(Valley world)
        {
            Array.Resize(ref steps,3);
            visited&=7;
            deliveries&=7;
            relics&=7;
            secrets&=7;
            for (int i=0;i<3;i++)
            {
                steps[i]=Helped(i)?Mathf.Clamp(steps[i],0,3):0;
                if (Solved(i)) world.OpenPassages(i);
                else { relics&=~(1<<i); secrets&=~(1<<i); }
            }
        }

        public readonly struct Offer
        {
            public readonly Block cost,gift;
            public readonly int quantity,amount;
            public Offer(Block cost,int quantity,Block gift,int amount)
            {
                this.cost=cost; this.quantity=quantity; this.gift=gift; this.amount=amount;
            }
        }
        // Each row starts with the local commission. Other offers can be repeated.
        static readonly Offer[,] Market={
            {new(Block.Cedar,3,Block.Apple,5),new(Block.Shale,4,Block.Apple,3),new(Block.Cedar,2,Block.Lantern,3),new(Block.Planks,6,Block.Roost,1)},
            {new(Block.Shale,6,Block.Roost,2),new(Block.Cedar,2,Block.Carrot,4),new(Block.Shale,5,Block.Wool,3),new(Block.Planks,6,Block.Roost,1)},
            {new(Block.Planks,5,Block.Diamond,1),new(Block.Shale,4,Block.Tomato,4),new(Block.Cedar,3,Block.Sunstone,2),new(Block.Planks,6,Block.Roost,1)}
        };
        public static Offer Deal(int id,int slot) => Market[id,slot];
        public bool Trade(Explorer explorer,int id,int slot)
        {
            if ((uint)id>=3 || (uint)slot>=4 || explorer.State.route!=this || (slot==0 && Helped(id))) return false;
            var order=Deal(id,slot);
            if (!explorer.Workshop.Exchange(explorer.State,order.cost,order.quantity,order.gift,order.amount)) return false;
            if (slot==0) deliveries|=1<<id;
            explorer.CheckSelection();
            return true;
        }

        public bool Press(Valley world,int id,int rune)
        {
            if ((uint)id>=3 || (uint)rune>=3 || !Helped(id) || Solved(id)) return false;
            steps[id]=world.Havens[id].maze.Advance(steps[id],rune);
            if (Solved(id)) world.OpenPassages(id);
            return steps[id]>0;
        }

        public bool ReceiveEgg(Explorer explorer,int id)
        {
            if ((uint)id>=2 || explorer.State.route!=this || Total<=id) return false;
            var d=explorer.State.companions[10+id];
            if (d.found || !explorer.Workshop.Exchange(explorer.State,Block.Apple,2,Block.Air,0)) return false;
            d.found=true;
            explorer.CheckSelection();
            return true;
        }
    }
}
