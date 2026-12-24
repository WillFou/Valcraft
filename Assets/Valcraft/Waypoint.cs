using UnityEngine;

namespace Valcraft
{
    internal static class Waypoint
    {
        public const int Radius=5;
        public static bool Arrived(Progress state,bool peerPresent,Vector3 peer)
        {
            if (!state.marked) return false;
            bool Near(Vector3 p)
            {
                float dx=state.markerX+.5f-p.x,dz=state.markerZ+.5f-p.z;
                return dx*dx+dz*dz<=Radius*Radius;
            }
            bool local=Near(state.feet), remote=peerPresent && Near(peer);
            // A beacon placed under one's feet must remain useful for the companion.
            if ((state.markerOrigin==1 && !local) || (state.markerOrigin==2 && peerPresent && !remote))
                state.markerOrigin=0;
            if ((!local || state.markerOrigin==1) && (!remote || state.markerOrigin==2)) return false;
            state.marked=false;
            state.markerOrigin=0;
            return true;
        }
    }
}
