using System;

namespace Valcraft
{
    // Values are stored in the save file. Append any new tools at the end.
    public enum Tool
    {
        None, Pick, Spade, Saw, Shears, Mallet, Trowel, Plumb, Brush, Scope, Compass, Tape, Anchor, Balloon, Hoe, Water, Bucket
    }

    public readonly struct Recipe
    {
        public readonly Block Output, First, Second;
        public readonly int Yield, FirstCost, SecondCost;
        public readonly Tool Gear;
        public readonly string Name, Effect;
        public bool IsTool => Gear!=Tool.None;

        public Recipe(Block output, int yieldCount, Block first, int firstCost, Block second=Block.Air, int secondCost=0)
        {
            Output=output; Yield=yieldCount;
            Gear=Tool.None; Name=Palette.Names[(int)output]; Effect=null;
            First=first; FirstCost=firstCost;
            Second=second; SecondCost=secondCost;
        }

        public Recipe(Tool tool,string name,string effect,Block first,int firstCost,Block second,int secondCost)
            : this(Block.Air,1,first,firstCost,second,secondCost)
        {
            Gear=tool; Name=name; Effect=effect;
        }
    }

    public sealed class Workshop
    {
        public static readonly Recipe[] Recipes={
            new Recipe(Block.Lantern, 1, Block.Planks,2, Block.Sunstone,1),
            new Recipe(Block.Pavers, 4, Block.Shale,2, Block.Sand,1),
            new Recipe(Block.Trellis, 2, Block.Cedar,1, Block.Blossom,2),
            new Recipe(Block.Frost, 2, Block.Ice,2, Block.Snow,1),
            new Recipe(Block.Sandstone, 4, Block.Sand,2, Block.Soil,1),
            new Recipe(Block.Roof, 4, Block.Brick,2, Block.Soil,1),
            new Recipe(Block.Parquet, 4, Block.Planks,2, Block.Cedar,1),
            new Recipe(Block.Moss, 3, Block.Shale,1, Block.Pine,2),

            new Recipe(Tool.Pick,"Pioche","Extraire la roche sur 3 × 3",Block.Shale,3,Block.Cedar,1),
            new Recipe(Tool.Spade,"Pelle","Creuser les sols sur 3 × 3",Block.Shale,1,Block.Planks,2),
            new Recipe(Tool.Saw,"Scie","Couper un tronc à la verticale",Block.Shale,2,Block.Planks,1),
            new Recipe(Tool.Shears,"Cisailles","Tailler le feuillage sur 3 × 3 × 3",Block.Shale,2,Block.Pine,1),

            new Recipe(Tool.Mallet,"Maillet","Poser une rangée de 5 blocs",Block.Cedar,2,Block.Planks,1),
            new Recipe(Tool.Trowel,"Truelle","Poser une surface de 3 × 3",Block.Shale,2,Block.Brick,1),
            new Recipe(Tool.Plumb,"Fil à plomb","Élever un pilier de 5 blocs",Block.Shale,1,Block.Pine,2),
            new Recipe(Tool.Brush,"Pinceau","Remplacer une surface de 3 × 3",Block.Planks,1,Block.Blossom,2),

            new Recipe(Tool.Scope,"Longue-vue","Activer ou couper le zoom",Block.Ice,2,Block.Cedar,1),
            new Recipe(Tool.Compass,"Boussole","Se tourner vers le départ",Block.Sunstone,1,Block.Shale,1),
            new Recipe(Tool.Tape,"Mètre ruban","Mesurer entre deux blocs",Block.Sand,1,Block.Planks,1),
            new Recipe(Tool.Anchor,"Balise de rappel","Marquer sa position",Block.Sunstone,2,Block.Ice,2),

            new Recipe(Block.Chest,1,Block.Planks,3,Block.Cedar,1),
            new Recipe(Block.Planks,4,Block.Cedar,1),
            new Recipe(Block.Brick,4,Block.Soil,2,Block.Sand,1),
            new Recipe(Block.Ice,2,Block.Snow,2,Block.Shale,1),

            new Recipe(Tool.Balloon,"Ballon dirigeable","Clic droit pour décoller ou atterrir",Block.Planks,4,Block.Blossom,3),
            new Recipe(Block.Ladder,6,Block.Planks,2,Block.Cedar,1),

            new Recipe(Tool.Hoe,"Houe","G pour changer de graines",Block.Planks,2,Block.Shale,1),
            new Recipe(Tool.Water,"Arrosoir","Accélérer la croissance",Block.Planks,2,Block.Sand,1),
            new Recipe(Tool.Bucket,"Seau","Traire une vache",Block.Planks,2,Block.Shale,2),
            new Recipe(Block.Fence,8,Block.Planks,2,Block.Cedar,1),
            new Recipe(Block.Gate,2,Block.Planks,2,Block.Cedar,2),
            new Recipe(Block.Roost,1,Block.Planks,2,Block.Pine,1),
            new Recipe(Block.Door,1,Block.Planks,3),
            new Recipe(Block.Window,4,Block.Sand,2,Block.Planks,1),
            new Recipe(Block.Stairs,4,Block.Planks,2),
            new Recipe(Block.Lamp,2,Block.Planks,1,Block.Sunstone,1),
            new Recipe(Block.Bed,1,Block.Planks,2,Block.Wool,1),
            new Recipe(Block.Table,1,Block.Planks,2,Block.Cedar,1),
            new Recipe(Block.Chair,2,Block.Planks,2),
            new Recipe(Block.Bookshelf,1,Block.Planks,3,Block.Blossom,1)
        };
        public static readonly string[] Categories={ "Décoration","Matériaux","Récolte","Chantier","Exploration","Bivouac","Altitude","Ferme","Enclos","Maison","Meubles" };
        public static readonly int[] Starts={0,4,8,12,16,20,24,26,29,32,36};
        public static int Page(int index) => Array.FindLastIndex(Starts,start=>start<=index);
        public static Recipe ForTool(Tool tool)
        {
            foreach (var recipe in Recipes)
                if (recipe.Gear==tool && recipe.IsTool) return recipe;
            throw new ArgumentOutOfRangeException(nameof(tool));
        }
        public const int Capacity=9999;
        readonly int[] stock;
        readonly Progress progress;

        public readonly bool Adventure;

        public Workshop(Progress state,bool adventure=false)
        {
            progress=state;
            Adventure=adventure;
            if (!Owns(state.equipped)) state.equipped=Tool.None;
            Normalize(ref state.stock);
            stock=state.stock;
        }

        public static void Normalize(ref int[] items)
        {
            Array.Resize(ref items,Explorer.Slots+1);
            items[0]=0;
            for (int i=1;i<items.Length;i++) items[i]=Math.Clamp(items[i],0,Capacity);
        }

        // OpenGate is a world state of Gate, never a separate inventory item.
        public static bool IsItem(Block block) =>
            block>Block.Air && (int)block<=Explorer.Slots && block!=Block.OpenGate;

        public const int CreativeStack=64;
        public int Transfer(Chest chest,Block block,bool deposit,bool wholeStack)
        {
            if (chest==null || !IsItem(block)) return 0;
            int i=(int)block;
            if (Unlimited(block))
            {
                // A chest is still finite. Never use a sentinel or mutate the
                // physical reserve of a creative world loaded from an old save.
                int units=deposit ? Math.Min(wholeStack?CreativeStack:1,Capacity-chest.stock[i])
                    : Math.Min(wholeStack?Capacity:1,chest.stock[i]);
                if (units<=0) return 0;
                chest.stock[i]+=deposit ? units : -units;
                return units;
            }
            int[] source=deposit ? stock : chest.stock;
            int[] destination=deposit ? chest.stock : stock;
            int amount=Math.Min(source[i],Capacity-destination[i]);
            if (!wholeStack) amount=Math.Min(amount,1);
            source[i]-=amount;
            destination[i]+=amount;
            return amount;
        }

        public bool Owns(Tool tool) => tool>Tool.None && tool<=Tool.Bucket &&
            (!Adventure || (progress.tools & (1<<(int)tool))!=0);

        public Tool NextTool()
        {
            int current=(int)progress.equipped;
            for (int i=1;i<=(int)Tool.Bucket;i++)
            {
                var tool=(Tool)((current+i-1)%(int)Tool.Bucket+1);
                if (Owns(tool)) return tool;
            }
            return Tool.None;
        }

        // Count is the physical reserve only. Purchases, feeding and placement
        // ask for availability so creative play never depends on a saved number.
        public int Count(Block block) => stock[(int)block];
        public bool Unlimited(Block block) => !Adventure && IsItem(block);
        public bool Has(Block block,int amount) =>
            amount>0 && IsItem(block) && (!Adventure || Count(block)>=amount);
        public bool Available(Block block) => Has(block,1);
        public bool CanCollect(Block block,int amount) =>
            amount>0 && IsItem(block) && (!Adventure || Count(block)<=Capacity-amount);

        public bool Collect(Block block)
        {
            if (!CanCollect(block,1)) return false;
            if (Adventure) stock[(int)block]++;
            return true;
        }

        // The entire reward fits or nothing changes. The owner check prevents a different world's bag.
        internal bool TryGrantQuestReward(Progress owner,Block block,int amount)
        {
            if (!ReferenceEquals(owner,progress) || block<=Block.Air || (int)block>=stock.Length || amount<=0 || !CanCollect(block,amount)) return false;
            if (Adventure) stock[(int)block]+=amount;
            return true;
        }

        internal bool Exchange(Progress owner,Block cost,int quantity,Block gift,int amount)
        {
            if (!ReferenceEquals(progress,owner) || !Has(cost,quantity) || cost==gift) return false;
            if (gift==Block.Air ? amount!=0 : !CanCollect(gift,amount)) return false;
            if (!Adventure) return true;
            stock[(int)cost]-=quantity;
            if (amount>0) stock[(int)gift]+=amount;
            return true;
        }

        public bool TakeForPlacement(Block block)
        {
            if (!Available(block)) return false;
            if (!Unlimited(block)) stock[(int)block]--;
            return true;
        }

        // A plan has already counted paired furniture as a single inventory object.
        internal bool HasPlanMaterials(int[] costs)
        {
            if (costs==null || costs.Length!=stock.Length || costs[0]!=0) return false;
            for (int i=1;i<costs.Length;i++)
                if (costs[i]!=0 && !Has((Block)i,costs[i])) return false;
            return true;
        }
        internal bool TryTakePlanMaterials(int[] costs)
        {
            if (!HasPlanMaterials(costs)) return false;
            if (Adventure)
                for (int i=1;i<costs.Length;i++) stock[i]-=costs[i];
            return true;
        }

        public int MaxBatches(Recipe r)
        {
            // In creative mode the workshop doubles as a recipe selector.
            if (!Adventure) return !r.IsTool && IsItem(r.Output) ? 1 : 0;
            int supply=Count(r.First)/r.FirstCost;
            if (r.SecondCost>0) supply=Math.Min(supply,Count(r.Second)/r.SecondCost);
            if (r.IsTool) return Owns(r.Gear) ? 0 : Math.Min(1,supply);
            return Math.Min(supply,(Capacity-Count(r.Output))/r.Yield);
        }

        public bool Craft(Recipe r,int batches)
        {
            if (batches<1 || batches>MaxBatches(r)) return false;
            if (!Adventure) return true;
            stock[(int)r.First]-=r.FirstCost*batches;
            stock[(int)r.Second]-=r.SecondCost*batches;
            if (r.IsTool) progress.tools|=1<<(int)r.Gear;
            else stock[(int)r.Output]+=r.Yield*batches;
            return true;
        }

        public int NextSlot(int slot,int direction)
        {
            for (int i=0;i<Explorer.Slots;i++)
            {
                slot=(slot+Explorer.Slots+direction)%Explorer.Slots;
                if (Available((Block)(slot+1))) return slot;
            }
            return 0; // Empty backpack, no held block.
        }
    }
}
