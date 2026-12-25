using System;

namespace Valcraft
{
    // One id per physical key. Changing selection never moves the assignments.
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

        public static int WheelKey(int[] slots,Workshop bag,int held,float delta)
        {
            if (delta==0 || slots==null || slots.Length!=Count) return -1;
            int direction=delta>0 ? -1 : 1;
            int key=Array.IndexOf(slots,held);
            // An item taken directly from the bag may have no shortcut.
            if (key<0) key=direction>0 ? Count-1 : 0;

            // Unity may report multiple notches together. Visit the bar only once.
            Span<int> available=stackalloc int[Count];
            int n=0;
            for (int i=0;i<Count;i++)
            {
                key=(key+direction+Count)%Count;
                if (Usable(slots[key],bag)) available[n++]=key;
            }
            if (n==0) return -1;
            int steps=Math.Max(1,(int)Math.Round(Math.Abs(delta)));
            int next=available[(steps-1)%n];
            return slots[next]==held ? -1 : next;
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
