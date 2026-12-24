using UnityEngine;
namespace Valcraft
{
    public sealed partial class Valley
    {
        public static bool Ore(Block b) => b>=Block.Ruby && b<=Block.Diamond;
        public bool WaterAt(Vector3 p) => InBasin(p) || Wet(Mathf.FloorToInt(p.x),Mathf.FloorToInt(p.z));
    }
}
