using System;
using System.Collections.Generic;
using System.IO;
using static Valcraft.Valley;

namespace Valcraft
{
    // One word covers 32 sectors. Only nonempty words are written or transmitted.
    public sealed class WorldAtlas
    {
        public const int WordCount=Across*Across/32;
        readonly Dictionary<int,int> words=new();
        public IEnumerable<int> Keys => words.Keys;
        public int Count { get; private set; }
        public int Mask(int word) => words.TryGetValue(word,out var mask) ? mask : 0;
        public bool Seen(int x,int z)
        {
            int id=x*Across+z;
            return (Mask(id>>5)&(1<<(id&31)))!=0;
        }

        public bool Merge(int word,int mask)
        {
            if ((uint)word>=WordCount) throw new InvalidDataException("Secteur de carte invalide");
            int old=Mask(word);
            uint delta=(uint)(mask & ~old);
            if (delta==0) return false;
            while (delta!=0) { Count++; delta&=delta-1; }
            words[word]=mask|old;
            return true;
        }

        public int[] Pack()
        {
            var indices=new int[words.Count];
            words.Keys.CopyTo(indices,0);
            Array.Sort(indices);
            var result=new int[indices.Length*2];
            int i=0;
            foreach (int word in indices) { result[i++]=word; result[i++]=words[word]; }
            return result;
        }

        public static WorldAtlas Read(int[] data,bool legacy=false)
        {
            var atlas=new WorldAtlas();
            if (data==null || data.Length==0) return atlas;
            if (legacy)
            {
                const int width=OldSize/Chunk;
                if (data.Length!=width*width/32) throw new InvalidDataException("Carte 0.36 incomplète");
                for (int n=0;n<data.Length;n++)
                for (int bit=0;bit<32;bit++)
                {
                    if ((data[n]&(1<<bit))==0) continue;
                    int old=n*32+bit;
                    int id=Id(OldMin+old/width*Chunk,OldMin+old%width*Chunk);
                    atlas.Merge(id>>5,1<<(id&31));
                }
            }
            else
            {
                if (data.Length%2!=0 || data.Length>WordCount*2) throw new InvalidDataException("Carte 0.37 incomplète");
                for (int i=0;i<data.Length;i+=2)
                {
                    if (atlas.Mask(data[i])!=0 || !atlas.Merge(data[i],data[i+1]))
                        throw new InvalidDataException("Carte 0.37 incohérente");
                }
            }
            return atlas;
        }
    }

    public static class SaveUpgrade
    {
        public static void ReadWorld(Progress state)
        {
            if (state==null || (state.version!=36 && state.version!=37 && state.version!=39 && state.version!=40 && state.version!=41 && state.version!=42 && state.version!=43 && state.version!=44 && state.version!=45 && state.version!=46 && state.version!=47 && state.version!=48 && state.version!=49 && state.version!=50 && state.version!=51 && state.version!=52 && state.version!=53 && state.version!=54 && state.version!=GenerationVersion) ||
                state.worldSeed==0 || state.changes==null)
                throw new InvalidDataException("Format de monde inconnu");
            bool old=state.version==36;
            var seen=new HashSet<long>();
            for (int i=0;i<state.changes.Length;i++)
            {
                Change e=state.changes[i];
                if (old)
                {
                    if (e.index<0 || e.index>=(long)OldSize*OldSize*Layer)
                        throw new InvalidDataException("Bloc 0.36 hors limites");
                    int key=(int)e.index, column=key/Layer;
                    e.index=Index(OldMin+column/OldSize,key%Layer,OldMin+column%OldSize);
                }
                if ((state.version==37 && (e.index&UpperLayer)!=0) || !Decode(e.index,out _) || e.block>Block.CoralStone || !seen.Add(e.index))
                    throw new InvalidDataException("Modification de bloc incohérente");
                state.changes[i]=e;
            }
            state.atlas=WorldAtlas.Read(state.explored,old);
            if (old) state.explored=state.atlas.Pack();
            state.version=GenerationVersion;
        }
    }
}
