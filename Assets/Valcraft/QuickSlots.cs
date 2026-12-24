using System;

namespace Valcraft
{
    // One id per physical key. No inventory rank, no scrolling and no second stock.
    internal static class QuickSlots
    {
        public const int Count=10;
        public static bool Valid(int id) => id>0
            ? id<=Explorer.Slots && Workshop.IsItem((Block)id)
            : id>=-(int)Tool.Bucket;
        public static bool Usable(int id,Workshop bag) => Valid(id) && (id<0
            ? bag.Owns((Tool)(-id)) : id>0 && bag.Available((Block)id));

        public static void Initialize(Progress state,Workshop bag)
        {
            if (state.hotbar==null || state.hotbar.Length!=Count)
            {
                var defaults=new int[Count];
                int n=0;
                for (int id=1;id<=Explorer.Slots && n<Count;id++)
                    if (Usable(id,bag)) defaults[n++]=id;
                // Keep the material that was in hand before upgrading.
                int current=state.selection+1;
                if (Usable(current,bag) && Array.IndexOf(defaults,current)<0) defaults[Count-1]=current;
                state.hotbar=defaults;
            }
            for (int i=0;i<Count;i++)
            {
                int id=state.hotbar[i];
                if (!Valid(id) || (id!=0 && Array.IndexOf(state.hotbar,id)!=i)) state.hotbar[i]=0;
            }
        }

        public static bool Put(int[] slots,int key,int id)
        {
            if (slots==null || slots.Length!=Count || (uint)key>=Count || !Valid(id)) return false;
            int other=id==0 ? -1 : Array.IndexOf(slots,id);
            if (other==key || slots[key]==id) return false;
            if (other>=0) slots[other]=slots[key];
            slots[key]=id;
            return true;
        }
    }
}
