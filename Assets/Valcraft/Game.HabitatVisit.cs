using UnityEngine;
using static UnityEngine.Mathf;
using static Valcraft.Palette;

namespace Valcraft
{
    public sealed partial class Game
    {
        float visitClock,visitBearing;
        bool autoVisit;
        const float Stay=7.5f;

        // Only move the camera. The player, the day/night clock and the dragons' timers stay put.
        void BeginHavenVisit(int id,bool automatic)
        {
            if (lanOptions!=null || !CanObserve(id)) return;
            mode=ScreenMode.HabitatVisit;
            autoVisit=automatic;
            resident=id;
            visitClock=0;
            focusBox.SetActive(false);
            Cursor.lockState=CursorLockMode.Locked;
            Cursor.visible=false;
            var center=(Vector3)Breed(id).roost+new Vector3(.5f,1.35f,.5f);
            var toward=player.Eyes-center;
            float aim=Atan2(toward.x,toward.z)*Rad2Deg;
            float best=-100;
            for(int i=0;i<8;i++)
            {
                float angle=i*45;
                float free=CameraReach(center,ViewDirection(angle,16),7.3f);
                float score=free*.65f+CameraReach(center,ViewDirection(angle,7),5f)*.35f-
                    Abs(DeltaAngle(angle,aim))*.004f;
                if (score>best) { best=score; visitBearing=angle; }
            }
            VisitFrame(0);
        }

        static Vector3 ViewDirection(float angle,float pitch) =>
            Quaternion.Euler(-pitch,angle,0)*Vector3.forward;

        float CameraReach(Vector3 origin,Vector3 direction,float reach)
        {
            for(float d=.15f;d<reach+.12f;d+=.12f)
                if (!valley.Passage(Vector3Int.FloorToInt(origin+direction*d))) return Max(.18f,d-.25f);
            return reach;
        }

        void NextVisit(int delta,bool auto)
        {
            for(int j=1;j<=Dragon.Species;j++)
            {
                int next=(resident+delta*j+Dragon.Species)%Dragon.Species;
                if (CanObserve(next)) { BeginHavenVisit(next,auto); return; }
            }
            Play();
        }

        void HavenVisitInput()
        {
            if (Input.GetKeyDown(KeyCode.Escape)) { Play(); return; }
            if (Input.GetKeyDown(KeyCode.U)) { site=Vector3Int.zero; Play(); OpenHabitats(); return; }
            if (Input.GetKeyDown(KeyCode.LeftArrow)) { NextVisit(-1,false); return; }
            if (Input.GetKeyDown(KeyCode.RightArrow)) { NextVisit(1,false); return; }
            if (Input.GetKeyDown(KeyCode.Space)) { autoVisit=!autoVisit; visitClock=0; }
            if (!CanObserve(resident)) { Play(); return; }
            VisitFrame(Min(Time.unscaledDeltaTime,.06f));
            if (autoVisit && visitClock>=Stay) NextVisit(1,true);
        }

        void VisitFrame(float dt)
        {
            visitClock+=dt;
            wingTime+=6*dt;
            AdvanceRefuge(dt,true);
            var nest=Breed(resident).roost;
            var pivot=(Vector3)nest+new Vector3(.5f,1.35f,.5f);
            float t=SmoothStep(0,1,visitClock/Stay);
            var direction=ViewDirection(visitBearing+10*Sin(visitClock*.75f),19-12*t);
            float distance=CameraReach(pivot,direction,7.3f-3.1f*t);
            var view=pivot+direction*distance;
            var model=residents[resident];
            var target=Vector3.Lerp(pivot,model.body.position+Vector3.up*.29f,.22f+t*.48f);
            var face=view-model.body.position;
            if (face.x*face.x+face.z*face.z>.001f)
            {
                float yaw=Atan2(face.x,face.z)*Rad2Deg;
                model.body.rotation=Quaternion.Euler(0,yaw+Sin(wingTime*.24f)*20,Sin(wingTime*.3f)*5);
            }
            eye.fieldOfView=58-9*t;
            var look=target-view;
            eye.transform.SetPositionAndRotation(view,Quaternion.LookRotation(look.sqrMagnitude>.001f?look:-direction));
        }

        void HavenVisitHud()
        {
            var d=Breed(resident);
            var kind=DragonHabitat.Favorite(resident);
            var report=InspectHome(resident,d.roost);
            string name=string.IsNullOrEmpty(d.name)?DefaultNames[resident]:d.name;
            Frame(mid-298,24,596,86,Glass);
            Text(mid,52,DragonHabitat.Titles[(int)kind]+"   •   "+Races[resident],22,RGB(HomeTints[(int)kind]));
            Text(mid,84,name+"   •   "+(report.Ready(kind)?HomeDances[(int)kind]:"Habitat à compléter"),16,Cream);
            if (autoVisit) Box(mid-298,107,596*Clamp01(visitClock/Stay),3,Mint);
            Frame(mid-368,638,736,52,Glass);
            Text(mid,664,"Gauche / Droite   •   "+(autoVisit?"Espace pour rester":"Espace pour défiler")+"   •   U pour l’habitat   •   Échap pour jouer",16,Cream);
        }
    }
}
