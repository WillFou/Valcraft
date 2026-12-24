using UnityEngine;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly string[] QuestTabs={"EXPLORATION","CONSTRUCTION","DRAGONS"};
        int questTab;

        void OpenQuests()
        {
            if (planPreview) return;
            var s=player.State;
            if (QuestJournal.Observe(s)) dirty=true;
            int tracked=s.quests.tracked-1;
            if (QuestJournal.ValidId(tracked)) questTab=QuestJournal.Catalog[tracked].Category;
            mode=ScreenMode.Quests;
            openChest=null;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.None;
            Cursor.visible=true;
            SaveNow();
        }
        void QuestsInput()
        {
            if (Input.GetKeyDown(KeyCode.Y) || Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.Tab)) questTab=(questTab+1)%QuestTabs.Length;
            else if (Input.GetMouseButtonUp(0)) ClickMenu(overlay.ToUI(Input.mousePosition));
        }
        void SelectQuestTab(int tab)
        {
            if ((uint)tab<QuestTabs.Length) questTab=tab;
        }
        void TrackQuest(int id)
        {
            if (!QuestJournal.Track(player.State,id)) return;
            dirty=true;
            SaveNow();
        }
        void ClaimQuest(int id)
        {
            var s=player.State;
            if (!QuestJournal.ValidId(id)) return;
            var d=QuestJournal.Catalog[id];
            if (!QuestJournal.Ready(s,d)) return;
            if (!QuestJournal.TryClaim(s,player.Workshop,id)) { Notify("Sac plein pour cette récompense"); return; }
            player.CheckSelection();
            dirty=true;
            SaveNow();
            Notify(dirty?"Récompense reçue • sauvegarde à réessayer":"Une étoile et une récompense !");
            speaker.pitch=1.35f;
            speaker.PlayOneShot(tap,.8f);
        }
        void QuestButton(Rect bounds,string label,MenuAction action,int id,bool enabled=true,bool primary=false)
        {
            CraftButton(bounds,label,action,enabled,primary);
            if (enabled) buttons[buttons.Count-1]=(bounds,action,id);
        }
        void DrawQuests()
        {
            var s=player.State;
            int total=QuestJournal.Total(s), stars=QuestJournal.Total(s,true);
            Frame(mid-408,56,816,609,Ink);
            Frame(mid-404,60,808,601,RGB(0x152d41));
            Star(mid-363,97,9,Gold);
            Text(mid-340,97,"JOURNAL DES QUÊTES",25,Cream,TextAnchor.MiddleLeft);
            CraftButton(new Rect(mid+242,77,136,39),"Retour [Y]",MenuAction.Play);
            Text(mid,135,$"{stars} / {total} étoiles du Val   •   {(stars==total?"Toutes tes quêtes sont terminées !":stars>=8?"Légende du Val":stars>=4?"Ami du Val": "Jeune aventurier")}",17,Gold);
            for (int i=0;i<QuestTabs.Length;i++) QuestButton(new Rect(mid-378+i*254,158,246,36),QuestTabs[i],MenuAction.QuestTab,i,true,questTab==i);
            int row=0;
            foreach (var d in QuestJournal.Catalog)
            {
                if (d.Category!=questTab) continue;
                float x=mid-376,y=205+row++*78;
                bool available=QuestJournal.Available(s,d), claimed=QuestJournal.Claimed(s,d), ready=QuestJournal.Ready(s,d);
                int value=QuestJournal.Value(s,d);
                Frame(x,y,752,72,RGB(0x0e2234));
                Star(x+23,y+19,claimed?8:5,claimed?Gold:ready?Mint:Soft);
                Text(x+43,y+18,d.Name,19,available?Cream:Soft,TextAnchor.MiddleLeft);
                Text(x+43,y+40,available?d.Hint:QuestJournal.UnavailableHint(d),13,Soft,TextAnchor.MiddleLeft);
                Text(x+43,y+59,$"+{d.RewardCount} {Names[(int)d.Reward]}",14,Gold,TextAnchor.MiddleLeft);
                if (available)
                {
                    Text(x+460,y+20,claimed?"Étoile obtenue":$"{value} / {d.Target}",15,claimed?Gold:Mint);
                    Box(x+404,y+34,112,5,Ink);
                    Box(x+404,y+34,112f*value/d.Target,5,claimed?Gold:Mint);
                    if (claimed) Text(x+636,y+37,"TERMINÉE",16,Gold);
                    else
                    {
                        bool tracked=s.quests.tracked==(int)d.Id+1;
                        QuestButton(new Rect(x+532,y+12,92,42),tracked?"Masquer":"Suivre",MenuAction.QuestTrack,(int)d.Id,true,tracked);
                        bool room=player.Workshop.CanCollect(d.Reward,d.RewardCount);
                        QuestButton(new Rect(x+630,y+12,110,42),ready?(room?"Réclamer":"Sac plein"):"À faire",MenuAction.QuestClaim,(int)d.Id,ready&&room,true);
                    }
                }
                else Text(x+635,y+36,"Non disponible",16,Soft);
            }
            Text(mid,611,"Des objectifs libres : aucun délai, aucune perte de progression.",16,Soft);
            if (Time.time<toastUntil) Text(mid,637,toast,15,Mint);
            else Text(mid,637,"Les récompenses vont dans ton sac. Chaque étoile est unique.",15,Soft);
        }
        void DrawQuestHud()
        {
            var s=player.State;
            int id=(s.quests?.tracked??0)-1;
            float y=showFps?442:318;
            if (!QuestJournal.ValidId(id) || !QuestJournal.Available(s,QuestJournal.Catalog[id]) || QuestJournal.Claimed(s,QuestJournal.Catalog[id]))
            {
                Frame(20,y,145,35,Glass);
                Frame(26,y+5,25,25,Gold);
                Text(38,y+17,"Y",16,Ink);
                Text(108,y+17,"Quêtes",16,Cream);
                return;
            }
            var d=QuestJournal.Catalog[id];
            int value=QuestJournal.Value(s,d);
            Frame(20,y,250,71,Glass);
            Text(145,y+15,"QUÊTE SUIVIE [Y]",13,Gold);
            Text(145,y+34,d.Name,15,Cream);
            Text(145,y+51,value>=d.Target?"Récompense disponible !":$"{value} / {d.Target}",14,Mint);
            Box(30,y+63,230,4,Ink);
            Box(30,y+63,230f*value/d.Target,4,Mint);
        }
    }
}
