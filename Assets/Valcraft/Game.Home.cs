using UnityEngine;

namespace Valcraft
{
    public sealed partial class Game
    {
        bool Night => player.State.elapsed>=DayLength*.41f && player.State.elapsed<DayLength*.91f;

        string HomeHint(Vector3Int p)
        {
            var block=valley.Get(p);
            if (valley.InSettlement(p))
            {
                if (block==Block.Bed) return Night ? "Clic droit pour dormir" : "Lit";
                if (block!=Block.Roost && block!=Block.Door) return null;
            }
            bool switched=(valley.Style(p)&Valley.Switched)!=0;
            switch (block)
            {
                case Block.Pavers when Adoptions.Unlocked(player.State): return "Pavés d’aurore   •   N pour changer la couleur";
                case Block.Roost: return "Nid de dragon • Clic droit pour ouvrir le refuge";
                case Block.Lamp: return switched ? "Clic droit pour allumer" : "Clic droit pour éteindre";
                case Block.Door: return switched ? "Clic droit pour fermer" : "Clic droit pour ouvrir";
                case Block.Bed: return Night ? "Clic droit pour dormir  •  N : couleur" : "Lit • Nuit : dormir • N : couleur";
                case Block.Chair: return "Chaise • N : couleur";
                default: return null;
            }
        }

        bool HomeClick()
        {
            var b=valley.Get(hit);
            if (b==Block.Roost) { OpenRefuge(); return true; }
            if (b==Block.Bed)
            {
                if (!Night) Notify("Il fait encore jour !");
                else
                {
                    player.State.elapsed=0;
                    Sky();
                    dirty=true;
                    Notify("Bonjour ! Le soleil se lève");
                }
                return true;
            }
            if (b!=Block.Door && b!=Block.Lamp) return false;
            if (b==Block.Lamp && RefuseTownEdit(hit)) return true;
            int style=valley.Style(hit);
            var p=hit;
            if (b==Block.Door)
            {
                if ((style&Valley.Second)!=0) p-=Vector3Int.up;
                style&=~Valley.Second;
                var frame=new Bounds((Vector3)p+new Vector3(.5f,1,.5f),new Vector3(1,2,1));
                if ((style&Valley.Switched)!=0 &&
                    (frame.Intersects(new Bounds(player.State.feet+Vector3.up*.9f,new Vector3(.6f,1.8f,.6f))) ||
                    animals.Exists(a=>frame.Contains(a.body.position) || frame.Contains(a.target))))
                {
                    Notify("Le passage est occupé");
                    return true;
                }
                if (!valley.TogglePassage(p)) { Notify("Passage bloqué"); return true; }
            }
            else valley.Set(p,b,style^Valley.Switched);
            terrain.Refresh(p);
            dirty=true;
            speaker.PlayOneShot(set,.55f);
            return true;
        }
    }
}
