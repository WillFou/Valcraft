namespace Valcraft
{
    // One target at a time. Only a new click can advance the hit counter.
    internal sealed class Mining
    {
        public enum Sound { Chip, Dirt, Wood, Ice, Stone }

        int x,y,z;
        Tool tool;
        Block material;
        public bool Area { get; private set; }
        public int Hits { get; private set; }
        public int Required { get; private set; }
        public float Progress => Required>0 ? (float)Hits/Required : 0;

        public static (int hand, Tool best, int equipped, Sound sound) Profile(Block b)
        {
            switch (b)
            {
                case Block.Soil: case Block.Meadow: case Block.Snow: case Block.Sand:
                    return (2,Tool.Spade,1,Sound.Dirt);
                case Block.Pine: case Block.Blossom: case Block.Wool: case Block.Trellis:
                    return (2,Tool.Shears,1,Sound.Chip);
                case Block.Cedar: case Block.Planks: case Block.Parquet: case Block.Fence:
                case Block.Door: case Block.Stairs: case Block.Ladder: case Block.Chest:
                case Block.Gate: case Block.OpenGate: case Block.Chair: case Block.Table:
                case Block.Bookshelf: case Block.Bed: case Block.Roost:
                    return (4,Tool.Saw,2,Sound.Wood);
                case Block.Ice: case Block.Polar: case Block.Frost: case Block.Window:
                    return (3,Tool.Pick,1,Sound.Ice);
                case Block.Shale: case Block.Sunstone: case Block.Brick: case Block.Pavers:
                case Block.Moss: case Block.Sandstone: case Block.Roof: case Block.CoralStone:
                    return (6,Tool.Pick,2,Sound.Stone);
                case Block.Ruby: case Block.Sapphire: case Block.Amethyst: case Block.Diamond:
                case Block.Magma:
                    return (8,Tool.Pick,3,Sound.Stone);
                default:
                    return (2,Tool.None,2,Sound.Chip);
            }
        }

        public static int HitsRequired(Block b,Tool t,bool group=false)
        {
            var profile=Profile(b);
            int hits=t==profile.best ? profile.equipped : profile.hand;
            return group ? hits+1 : hits;
        }

        public void Cancel()
        {
            Hits=Required=0;
            Area=false;
        }

        // Check the aim even between clicks, so looking away and back loses progress.
        public void Track(int px,int py,int pz,Block b,Tool t)
        {
            if (Hits>0 && (x!=px || y!=py || z!=pz || material!=b || tool!=t))
                Cancel();
        }

        public bool Hit(int px,int py,int pz,Block b,Tool t,bool group)
        {
            Track(px,py,pz,b,t);
            if (Hits==0 || Area!=group)
            {
                x=px; y=py; z=pz; material=b; tool=t; Area=group;
                Required=HitsRequired(b,t,group);
                Hits=0;
            }
            Hits++;
            if (Hits<Required) return false;
            Cancel();
            return true;
        }
    }
}
