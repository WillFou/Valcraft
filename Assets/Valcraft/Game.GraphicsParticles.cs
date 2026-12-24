using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        ParticleSystem ambientParticles;
        Material ambientParticleMaterial;
        int particleKind=-1,particleQuality;
        float nextParticleSurvey;
        Vector3 lastParticleEye;

        void CreateAmbientParticles()
        {
            var shader=Resources.Load<Shader>("AmbientParticles");
            if (!shader || !shader.isSupported) return;
            var obj=new GameObject("Valcraft - particules d’ambiance");
            obj.SetActive(false);
            obj.transform.SetParent(transform,false);
            ambientParticles=obj.AddComponent<ParticleSystem>();
            var main=ambientParticles.main;
            main.loop=true; main.playOnAwake=false;
            main.maxParticles=220;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.startSpeed=0;
            main.startLifetime=new ParticleSystem.MinMaxCurve(3f,6f);
            main.startSize=new ParticleSystem.MinMaxCurve(.045f,.095f);
            var shape=ambientParticles.shape;
            shape.enabled=true; shape.shapeType=ParticleSystemShapeType.Box;
            shape.scale=new Vector3(14,8,14);
            shape.position=new Vector3(0,2,0);
            var velocity=ambientParticles.velocityOverLifetime;
            velocity.enabled=true; velocity.space=ParticleSystemSimulationSpace.World;
            var renderer=obj.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode=ParticleSystemRenderMode.Billboard;
            renderer.alignment=ParticleSystemRenderSpace.View;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows=false;
            ambientParticleMaterial=new Material(shader);
            renderer.sharedMaterial=ambientParticleMaterial;
        }

        void StopAmbientParticles()
        {
            particleKind=-1;
            if (!ambientParticles || !ambientParticles.gameObject.activeSelf) return;
            ambientParticles.Stop(true,ParticleSystemStopBehavior.StopEmittingAndClear);
            ambientParticles.gameObject.SetActive(false);
        }

        void UpdateAmbientParticles(int region,Vector3 position)
        {
            // Effects are visual only and do not enter the deterministic gameplay checks.
            if (testing || !particlesEnabled || graphicsQuality==0 || mode!=ScreenMode.Playing ||
                position.y<Valley.Sea+.2f && immersion<.3f && chamber<.45f)
            {
                StopAmbientParticles();
                return;
            }
            // World simulation keeps old particles in place while the emitter follows the camera.
            // Clear on teleport so no particles are carried between islands/worlds.
            if ((position-lastParticleEye).sqrMagnitude>18*18) { StopAmbientParticles(); nextParticleSurvey=0; }
            lastParticleEye=position;
            if (ambientParticles) ambientParticles.transform.position=position;
            if (Time.unscaledTime<nextParticleSurvey) return;
            nextParticleSurvey=Time.unscaledTime+.30f;
            // Do not create atmospheric weather inside caves or below a roof.
            if (!Valley.Inside(FloorToInt(position.x),FloorToInt(position.y),FloorToInt(position.z)) ||
                immersion<.3f && chamber<.45f && position.y<(position.y<Valley.Layer ? valley.GroundTop(FloorToInt(position.x),FloorToInt(position.z)) : valley.Top(FloorToInt(position.x),FloorToInt(position.z)))+.35f)
            {
                StopAmbientParticles();
                return;
            }
            int kind=immersion>=.3f?7:chamber>=.45f?8:region>=0 && region<=4 ? region : daylight<.25f ? 6 : 5;
            if (!ambientParticles) CreateAmbientParticles();
            if (!ambientParticles) return;
            if (particleKind==kind && particleQuality==graphicsQuality && ambientParticles.gameObject.activeSelf) return;
            StopAmbientParticles();
            ambientParticles.transform.position=position;
            var main=ambientParticles.main;
            var velocity=ambientParticles.velocityOverLifetime;
            var emission=ambientParticles.emission;
            float rate,fall,drift,size;
            Color color,other;
            switch(kind)
            {
                case 7:
                    color=new Color(.64f,.98f,1,.6f); other=new Color(.43f,.78f,.94f,.31f);
                    rate=19; fall=-.68f; drift=.07f; size=.058f; break;
                case 8:
                    color=new Color(.83f,.66f,1,.62f); other=new Color(.48f,.89f,1,.43f);
                    rate=11; fall=-.023f; drift=.057f; size=.043f; break;
                case 0: // Sand drifting in the desert.
                    color=new Color(.91f,.72f,.42f,.38f); other=new Color(.76f,.58f,.33f,.22f);
                    rate=15; fall=.04f; drift=.8f; size=.085f; break;
                case 1: // Embers rising near volcanic ground.
                    color=new Color(1,.38f,.06f,.74f); other=new Color(1,.77f,.18f,.76f);
                    rate=12; fall=-.38f; drift=.26f; size=.085f; break;
                case 2: // Snow.
                    color=new Color(.92f,.97f,1,.85f); other=new Color(.7f,.87f,1,.60f);
                    rate=24; fall=.62f; drift=.24f; size=.10f; break;
                case 3: // Enchanted forest motes.
                    color=new Color(.69f,.42f,1,.74f); other=new Color(.42f,1,.81f,.72f);
                    rate=9; fall=-.09f; drift=.15f; size=.075f; break;
                case 4: // Tropical pollen.
                    color=new Color(.97f,.88f,.43f,.65f); other=new Color(.62f,.98f,.7f,.55f);
                    rate=9; fall=.03f; drift=.28f; size=.07f; break;
                case 6: // Fireflies in the original valley at night.
                    color=new Color(.90f,1,.36f,.72f); other=new Color(.42f,1,.55f,.52f);
                    rate=8; fall=-.08f; drift=.13f; size=.07f; break;
                default: // Subtle daytime pollen.
                    color=new Color(1,.93f,.58f,.38f); other=new Color(.82f,.91f,.5f,.28f);
                    rate=5; fall=.05f; drift=.19f; size=.055f; break;
            }
            main.startColor=new ParticleSystem.MinMaxGradient(color,other);
            main.startSize=new ParticleSystem.MinMaxCurve(size*.55f,size*1.35f);
            velocity.x=new ParticleSystem.MinMaxCurve(drift*.4f,drift*1.3f);
            velocity.y=new ParticleSystem.MinMaxCurve(-fall-.04f,-fall+.04f);
            velocity.z=new ParticleSystem.MinMaxCurve(-drift*.5f,drift*.5f);
            emission.rateOverTime=rate*(graphicsQuality>=2 ? 1f : .65f);
            particleKind=kind; particleQuality=graphicsQuality;
            ambientParticles.gameObject.SetActive(true);
            ambientParticles.Play();
        }
    }
}
