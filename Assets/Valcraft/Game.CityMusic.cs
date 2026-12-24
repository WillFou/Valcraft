using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly float[] PitchHz={392,440,494,523.25f,587.33f,659.25f,739.99f};
        static readonly string[] Solfege={"Sol","La","Si","Do","Ré","Mi","Fa ♯"};
        readonly AudioClip[] bells=new AudioClip[7];
        int playNote=-1,litBell=-1;
        float bellClock,litUntil;

        void RingBell(int k)
        {
            if (!bells[k]) bells[k]=Tone(PitchHz[k],.64f,.003f);
            speaker.PlayOneShot(bells[k]);
            litBell=k;
            litUntil=Time.unscaledTime+.39f;
        }

        void ListenAgain()
        {
            deviceFeedback=null;
            playNote=0;
            bellClock=.28f;
            litBell=-1;
        }

        void HearSong(float dt)
        {
            if (playNote<0 || Visit.kind!=VisitKind.Choir) return;
            bellClock-=dt;
            if (bellClock>0) return;
            if (playNote>=SkyStory.Chords(Visit)) { playNote=-1; return; }
            RingBell(SkyStory.KeyAt(Visit,playNote++));
            bellClock=.72f;
        }

        void PlayAnswer(SkyVisit v,int k)
        {
            if ((uint)k>=7 || Story.Solved(v)) return;
            playNote=-1;
            RingBell(k);
            if (!Story.Adjust(v,k)) { deviceFeedback="Écoute cette note encore une fois. Tu gardes les bonnes réponses."; return; }
            deviceFeedback=null;
            dirty=true;
            SaveNow();
        }

        void DrawBells(SkyVisit v)
        {
            int length=SkyStory.Chords(v);
            bool playing=playNote>=0;
            Text(mid,151,playing?"Écoute les cloches et observe les numéros.":"Rejoue le motif avec les touches 1 à 7 ou clique sur les cloches.",17,Mint);
            for (int j=0;j<length;j++)
            {
                float x=mid+(j-(length-1)*.5f)*64;
                int key=SkyStory.KeyAt(v,j);
                bool known=j<Story.progress || Story.help==3 || playing && j<playNote;
                Frame(x-26,188,52,43,j<Story.progress?Mint:known?RGB(Spectrum[key]):RGB(0x283f52));
                Text(x,210,known?(key+1).ToString():"?",21,known?Ink:Soft);
            }
            for(int j=0;j<7;j++)
            {
                float x=mid+(j-3)*96;
                bool lit=j==litBell && Time.unscaledTime<litUntil;
                float y=lit?272:281;
                var r=new Rect(x-43,250,86,181);
                buttons.Add((r,MenuAction.SkyPiece,j));
                Frame(r.x,r.y,r.width,r.height,j==deviceCursor?Gold:r.Contains(overlay.Pointer)?Cream:RGB(0x33536c));
                Frame(r.x+3,r.y+3,r.width-6,r.height-6,lit?RGB(0x536578):Ink);
                Color tint=lit?Cream:RGB(Spectrum[j]);
                Box(x-6,y-8,12,16,Gold);
                for(int h=0;h<5;h++)
                {
                    float w=18+h*7;
                    Box(x-w*.5f,y+h*11,w,12,tint);
                }
                Box(x-29,y+55,58,8,Gold);
                Box(x-5,y+63,10,9,Cream);
                Text(x,377,(j+1).ToString(),23,Cream);
                Text(x,408,Solfege[j],15,tint);
            }
            CraftButton(new Rect(mid-122,453,244,42),"Réécouter   [R]",MenuAction.Listen);
            DeviceFooter(v,"Les notes déjà trouvées restent visibles.");
        }
    }
}
