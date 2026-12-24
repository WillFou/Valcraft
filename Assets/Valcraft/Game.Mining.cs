using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        AudioClip stoneHit,dirtHit,woodHit,iceHit;
        AudioClip ImpactSound(Block b) => Mining.Profile(b).sound switch
        {
            Mining.Sound.Stone => stoneHit,
            Mining.Sound.Dirt => dirtHit,
            Mining.Sound.Wood => woodHit,
            Mining.Sound.Ice => iceHit,
            _ => chip
        };

        readonly Mining mining=new Mining();
        readonly BreakVisuals breakVisuals=new BreakVisuals();
        int miningTargetFrame=-2;
        bool fastCreative;

        void ToggleFastMining()
        {
            if (Adventure) return;
            fastCreative=!fastCreative;
            mining.Cancel();
            PlayerPrefs.SetInt("VC.FastBreak",fastCreative?1:0);
            PlayerPrefs.Save();
        }

        void HandleBlockInput(bool sprint)
        {
            bool leftDown=Input.GetMouseButtonDown(0);
            bool left=leftDown || Input.GetMouseButton(0);
            bool rightDown=Input.GetMouseButtonDown(1);
            bool right=rightDown || Input.GetMouseButton(1);
            if (!left && !right) waitForRelease=false;
            if (Input.GetMouseButtonUp(0) || Input.GetMouseButtonUp(1)) nextPlacement=0;
            if (waitForRelease) return;

            if (!left && rightDown)
            {
                if (DragonClick(sprint) || FarmClick(sprint) || (!sprint && targeting && HomeClick()))
                {
                    waitForRelease=true;
                    UpdateTarget();
                    return;
                }
                if (targeting && valley.Get(hit)==Block.Chest && !sprint)
                {
                    OpenInventory(valley.ChestAt(hit));
                    return;
                }
            }

            bool harvestTool=Equipped>=Tool.Pick && Equipped<=Tool.Shears;
            if (targeting)
            {
                // A valid aim keeps cracks visible through idle frames and button releases.
                miningTargetFrame=Time.frameCount;
                if (leftDown || (!left && harvestTool && rightDown))
                {
                    MineClick(group: !leftDown);
                    return;
                }
                if (mining.Hits>0) mining.Track(hit.x,hit.y,hit.z,valley.Get(hit),Equipped);
            }
            if (left || harvestTool) return;
            if (Equipped!=Tool.None && rightDown)
            {
                mining.Cancel();
                UseTool(sprint);
                UpdateTarget();
            }
            else if (Equipped==Tool.None && targeting && right && Time.time>=nextPlacement)
            {
                mining.Cancel();
                if (Edit(false)) UpdateTarget();
                nextPlacement=Time.time+.16f;
            }
        }

        void MineClick(bool group)
        {
            Block b=valley.Get(hit);
            if (hit.y==0 || b==Block.Air) { mining.Cancel(); return; }
            if (RefuseTownEdit(hit)) { mining.Cancel(); return; }
            if (group && !Harvestable(Equipped,b))
            {
                Notify("Matériau incompatible");
                mining.Cancel();
                return;
            }
            if (!valley.CanRemove(hit))
            {
                Notify(valley.IsLocked(hit)?"Site protégé • F2 pour interagir":"Vide le coffre avant de le casser");
                mining.Cancel();
                return;
            }
            if (!Adventure && fastCreative) mining.Cancel();
            else if (!mining.Hit(hit.x,hit.y,hit.z,b,Equipped,group))
            {
                strike=1;
                speaker.pitch=BreakPitch(b);
                speaker.PlayOneShot(ImpactSound(b),.24f);
                if (!testing) breakVisuals.Burst(hit,adjacent-hit,b,3);
                return;
            }

            // Only the final hit reaches the existing inventory and world transactions.
            if (group) UseTool(false);
            else Edit(true);
            UpdateTarget();
        }

        static float BreakPitch(Block b) => Mining.Profile(b).sound==Mining.Sound.Stone ? .78f :
            b==Block.Ice || b==Block.Polar ? 1.46f : b==Block.Cedar || b==Block.Planks ? .95f : 1.21f;

        static readonly Color EmptyHit=Palette.RGB(0x465f70);

        void DrawBreakProgress()
        {
            if (mining.Hits==0 || miningTargetFrame!=Time.frameCount) return;
            Frame(mid-53,383,106,11,Glass);
            float step=102f/mining.Required;
            for (int i=0;i<mining.Required;i++)
                Box(mid-50+i*step,386,step-2,5,i<mining.Hits ? Mint : EmptyHit);
        }
    }
}
