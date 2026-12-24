using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        int deviceCursor;
        string deviceFeedback;
        readonly int[] rayCells=new int[35];
        static readonly string[] TrustQuestions={
            "Floréal se recroqueville. Ses ailes tremblent.",
            "Il renifle l’air. Son regard suit les fleurs de ton sac.",
            "Il pose sa patte sur ton genou et penche la tête."
        };
        static readonly string[,] TrustOptions={
            {"Courir vers lui","S’asseoir près de lui","Crier son nom"},
            {"Siffler très fort","Ranger les fleurs","Offrir une fleur"},
            {"Tendre la main","Déployer ses ailes","Lui tourner le dos"}
        };

        void StartDevice()
        {
            mode=ScreenMode.SkyDevice;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            deviceCursor=0;
            deviceFeedback=null;
            if (Visit.kind==VisitKind.Choir) ListenAgain(); else playNote=-1;
            SaveNow();
        }

        void DeviceInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            var v=Visit;
            if (v.kind==VisitKind.Choir)
            {
                HearSong(Min(Time.unscaledDeltaTime,.1f));
                if (Input.GetKeyDown(KeyCode.R)) { ListenAgain(); return; }
                for(int k=0;k<7;k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1+k) || Input.GetKeyDown(KeyCode.Keypad1+k))
                    { DeviceTouch(k); return; }
            }
            int count=v.kind==VisitKind.Choir?7:v.kind==VisitKind.Chart?8:SkyStory.Rotary(v)?(v.kind==VisitKind.Rays?7:SkyStory.Wheels(v)):
                v.kind==VisitKind.Camp?1:v.kind==VisitKind.Trust || v.kind==VisitKind.Heat?3:SkyStory.Circuit(v).parts.Length;
            if (Input.GetKeyDown(KeyCode.RightArrow)||Input.GetKeyDown(KeyCode.DownArrow)) deviceCursor=(deviceCursor+1)%count;
            if (Input.GetKeyDown(KeyCode.LeftArrow)||Input.GetKeyDown(KeyCode.UpArrow)) deviceCursor=(deviceCursor+count-1)%count;
            if (Input.GetKeyDown(KeyCode.Space)) { DeviceTouch(deviceCursor); return; }
            if (Input.GetKeyDown(KeyCode.Return)||Input.GetKeyDown(KeyCode.KeypadEnter)) { CommitDevice(); return; }
            if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }

        void ResetDevice()
        {
            Story.ClearDevice();
            if (Visit.kind==VisitKind.Choir) ListenAgain();
            deviceFeedback=null;
            dirty=true;
            SaveNow();
        }

        void DeviceTouch(int k)
        {
            var v=Visit;
            if (v.kind==VisitKind.Camp) { CommitDevice(); return; }
            deviceCursor=k;
            if (v.kind==VisitKind.Choir) { PlayAnswer(v,k); return; }
            if (!Story.Adjust(v,k))
            {
                deviceFeedback="Floréal hésite encore. Essaie un geste plus doux.";
                speaker.PlayOneShot(set);
                return;
            }
            deviceFeedback=null;
            if (v.kind==VisitKind.Heat && Story.Warmth(k)>SkyStory.Temperatures[k])
                deviceFeedback="Le pilier rougit. Tourne encore la vanne pour revenir au froid.";
            if (v.kind==VisitKind.Trust) deviceCursor=0;
            dirty=true;
            Chime(k%3);
            SaveNow();
        }

        void CommitDevice()
        {
            var v=Visit;
            if (v.kind==VisitKind.Camp) Story.Adjust(v,0);
            if (!Story.Solved(v)) { deviceFeedback="Il manque quelque chose. Tu peux reprendre sans perdre tes réglages."; return; }
            if (!Story.Ready(valley,QuestSky,player.State.breed,Drake.Adult,player.State.riding,player.State.feet))
            { Play(); return; }
            Play();
            FinishVisit();
        }

        void Piece(Rect r,int k,string label,bool selected)
        {
            Frame(r.x,r.y,r.width,r.height,selected?Gold:RGB(r.Contains(overlay.Pointer)?0x477089:0x29536c));
            buttons.Add((r,MenuAction.SkyPiece,k));
            Text(r.center.x,r.center.y,label,16,selected?Ink:Cream);
        }

        void DrawDevice()
        {
            var v=Visit;
            float x=mid-366;
            Frame(mid-398,54,796,612,Ink);
            Frame(mid-394,58,788,604,RGB(0x152d41));
            Star(x+8,97,8,Gold);
            Text(x+30,96,v.title,25,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+212,77,154,40),"Fermer   [Échap]",MenuAction.SkyClose);
            if (v.kind==VisitKind.Choir) { DrawBells(v); return; }
            if (v.kind==VisitKind.Chart) { DrawChartPuzzle(v); return; }
            if (SkyStory.Rotary(v)) { DrawRotors(v); return; }
            bool diary=v.kind==VisitKind.Camp;
            bool solved=Story.Solved(v) || diary;
            string sub=diary?"Journal de l’expédition":v.kind==VisitKind.Trust?"À toi de gagner sa confiance":
                v.kind==VisitKind.Heat?"Règle les trois foyers. Chaque trait blanc marque la chaleur à atteindre.":
                v.kind==VisitKind.Water?(CurrentLeg!=0?"Raccorde les conduits de l’atelier jusqu’à la sortie.":"Oriente les coudes pour conduire l’eau jusqu’au jardin."):
                "Fais rebondir la lumière sur tous les miroirs, jusqu’à l’étoile.";
            Text(mid,151,sub,17,Mint);
            if (diary)
            {
                Frame(x+36,204,660,274,RGB(0xffe6b2));
                Box(x+65,217,3,242,RGB(0xcb8860));
                Text(mid,255,"FEUILLET    0"+(v.number+1)+"    /    03",17,RGB(0x893e31));
                string note=SkyStory.NotesFromCamp[v.number];
                int cut=note.IndexOf(". ");
                Text(mid,319,note.Substring(0,cut+1),18,Ink);
                Text(mid,362,note.Substring(cut+2),17,Ink);
                Text(mid+220,435,"Les Éclaireurs",16,RGB(0x893e31));
            }
            else if (v.kind==VisitKind.Trust)
            {
                DragonPortrait(mid-62,186,14,4);
                for (int j=0;j<3;j++) Star(mid-25+j*25,337,7,Story.progress>j?Gold:Soft);
                Text(mid,382,solved?"Floréal se blottit contre toi.":TrustQuestions[Story.progress],19,Cream);
                if (!solved)
                    for (int j=0;j<3;j++) Piece(new Rect(x+j*247,428,237,50),j,TrustOptions[Story.progress,j],j==deviceCursor);
            }
            else if (v.kind==VisitKind.Heat)
            {
                for (int j=0;j<3;j++)
                {
                    float cx=mid+(j-1)*222;
                    int target=SkyStory.Temperatures[j],heat=Story.Warmth(j);
                    Color hue=heat==target?Mint:heat>target?Coral:Gold;
                    Text(cx,204,"PILIER "+(j+1),17,Cream);
                    for (int k=0;k<5;k++) Frame(cx-41,386-k*34,82,30,k<heat?hue:Ink);
                    Box(cx-54,385-(target-1)*34,108,3,Cream);
                    Piece(new Rect(cx-82,443,164,44),j,"Feu "+heat+" / "+target,deviceCursor==j);
                }
            }
            else DrawCircuit(v);
            string feedback=solved?(diary?"Conserve ce message pour retrouver le prochain site.":"C’est prêt ! Appuie sur Entrée pour continuer."):
                deviceFeedback??SkyDeviceHint(v);
            Text(mid,526,feedback,16,solved?Mint:Gold);
            Text(mid,562,diary?"Entrée   •   Emporter cette page":"Clic ou flèches et Espace   •   Tu peux fermer puis reprendre.",15,Soft);
            if (!diary) CraftButton(new Rect(x,593,192,42),"Recommencer",MenuAction.SkyReset);
            CraftButton(new Rect(mid+84,593,282,42),diary?"Garder la page   [Entrée]":"Valider   [Entrée]",MenuAction.SkyCommit,solved,true);
        }

        string SkyDeviceHint(SkyVisit v)
        {
            if (v.kind==VisitKind.Trust) return Story.help>=3?"Essaie de "+TrustOptions[Story.progress,SkyStory.TrustChoice[Story.progress]].ToLowerInvariant()+".":"Observe la réaction du petit dragon.";
            if (v.kind==VisitKind.Heat) return "Après le cinquième cran, le foyer revient à zéro.";
            var puzzle=SkyStory.Circuit(v);
            if (Story.help>=3)
                for(int j=0;j<puzzle.parts.Length;j++)
                    if (puzzle.Rotation(Story.turns,j)!=0)
                        return "Tourne la pièce "+(j+1)+" de "+((puzzle.laser?2:4)-puzzle.Rotation(Story.turns,j))+" cran(s).";
            return puzzle.laser?"Un miroir incliné change la direction du rayon.":"Observe le premier endroit où l’eau s’arrête.";
        }

        void DrawCircuit(SkyVisit v)
        {
            var puzzle=SkyStory.Circuit(v);
            bool lit=puzzle.Trace(Story.turns,rayCells);
            const int size=62;
            int w=SkyCircuit.Width;
            float left=mid-w*size/2,top=186;
            Color energy=puzzle.laser?Gold:RGB(0x58e6fd);
            for (int n=0;n<rayCells.Length;n++)
            {
                int k=puzzle.Index(n);
                float x=left+n%w*size,y=top+n/w*size;
                var r=new Rect(x,y,size-2,size-2);
                bool highlight=k>=0 && (k==deviceCursor || r.Contains(overlay.Pointer));
                Frame(x,y,size-2,size-2,highlight?Gold:k>=0?RGB(0x50849a):RGB(0x1e3a4b));
                Frame(x+3,y+3,size-8,size-8,Ink);
                int shape=puzzle.Shape(Story.turns,n);
                float cx=x+30,cy=y+30;
                if (!puzzle.laser) DrawLinks(cx,cy,shape,13,RGB(0x6491a5));
                DrawLinks(cx,cy,rayCells[n],puzzle.laser?5:7,energy);
                if (k<0) continue;
                buttons.Add((r,MenuAction.SkyPiece,k));
                if (puzzle.laser)
                    for (int t=-4;t<=4;t++) Box(cx+t*4-3,cy+(shape==1?t:-t)*4-3,7,7,RGB(0xbde7ff));
                Box(x+3,y+3,15,16,Ink);
                Text(x+10,y+11,(k+1).ToString(),13,highlight?Gold:Cream);
            }
            float input=top+size*puzzle.start+30,output=top+size*puzzle.finish+30;
            Text(left-65,input,puzzle.laser?"Soleil":"Source",17,energy);
            Box(left-21,input-3,21,6,energy);
            Box(left+size*w-2,output-3,23,6,lit?energy:Soft);
            Star(left+size*w+35,output,12,lit?energy:Soft);
        }
        void DrawLinks(float cx,float cy,int mask,float width,Color tone)
        {
            float h=width*.5f;
            if ((mask&1)!=0) Box(cx-h,cy-31,width,31+h,tone);
            if ((mask&2)!=0) Box(cx-h,cy-h,32+h,width,tone);
            if ((mask&4)!=0) Box(cx-h,cy-h,width,32+h,tone);
            if ((mask&8)!=0) Box(cx-31,cy-h,31+h,width,tone);
        }
    }
}
