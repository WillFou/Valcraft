using System;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        static readonly int WeatherId=Shader.PropertyToID("_ValWeather");
        static readonly string[] WeatherChoices={"AUTO","NON","PLUIE","ORAGE","NEIGE","SABLE","CENDRES"};
        static readonly string[] WeatherNames={"Ciel clair","Pluie","Orage","Neige","Sable","Cendres"};
        WeatherChoice weatherChoice;
        WeatherKind weatherKind;
        double weatherClock;
        float weatherStrength,weatherStormClock,weatherNextThunder=12,weatherPulse;
        bool weatherCheck,weatherOutside,weatherShaderUnavailable;
        Vector3 lastWeatherEye;
        float nextWeatherShelter,weatherCarry;
        System.Random weatherRandom;
        ParticleSystem weatherParticles;
        ParticleSystemRenderer weatherRenderer;
        WeatherKind weatherRenderKind=WeatherKind.Clear;
        Material weatherMaterial;
        AudioSource weatherRainSource,weatherThunderSource;
        AudioClip weatherRainClip,weatherThunderClip;

        void InitWeather()
        {
            weatherCheck=testing && Array.IndexOf(Environment.GetCommandLineArgs(),"-valcraftWeatherCheck")>=0;
            weatherChoice=testing ? WeatherChoice.Off : (WeatherChoice)Clamp(PlayerPrefs.GetInt(GraphicsPrefs+"Weather",0),0,6);
            ResetWeather();
        }
        void ResetWeather()
        {
            weatherClock=0;
            weatherKind=WeatherKind.Clear;
            weatherStrength=weatherStormClock=weatherPulse=0;
            weatherNextThunder=12;
            weatherOutside=false;
            nextWeatherShelter=0;
            lastWeatherEye=Vector3.one*100000;
            weatherRandom=new System.Random(unchecked((valley?.Seed ?? 0)^0x5EED271));
            HideWeather();
        }
        void CycleWeather()
        {
            if (graphicsQuality==0) return;
            weatherChoice=(WeatherChoice)(((int)weatherChoice+1)%WeatherChoices.Length);
            if (weatherChoice==WeatherChoice.Off) { weatherKind=WeatherKind.Clear; weatherStrength=0; HideWeather(); }
            SaveGraphics();
        }
        void HideWeather()
        {
            Shader.SetGlobalVector(WeatherId,Vector4.zero);
            ClearWeatherParticles();
            if (weatherRainSource) { weatherRainSource.volume=0; if (weatherRainSource.isPlaying) weatherRainSource.Stop(); }
            if (weatherThunderSource && weatherThunderSource.isPlaying) weatherThunderSource.Stop();
            weatherPulse=0;
        }
        void ReleaseWeather()
        {
            HideWeather();
            if (weatherParticles) Destroy(weatherParticles.gameObject);
            if (weatherMaterial) Destroy(weatherMaterial);
            if (weatherRainSource) Destroy(weatherRainSource);
            if (weatherThunderSource) Destroy(weatherThunderSource);
            if (weatherRainClip) Destroy(weatherRainClip);
            if (weatherThunderClip) Destroy(weatherThunderClip);
        }
        // Step the visual state separately from emission/audio, so the real player tests can drive it.
        void StepWeather(int region,float dt)
        {
            weatherClock+=Max(0,dt);
            WeatherKind target=WeatherClimate.Resolve(weatherChoice,valley.Seed,region,weatherClock);
            if (target!=weatherKind)
            {
                weatherStrength=MoveTowards(weatherStrength,0,dt*.65f);
                if (weatherStrength<=0)
                {
                    weatherKind=target;
                    weatherStormClock=weatherPulse=0;
                    weatherNextThunder=12;
                    ClearWeatherParticles();
                }
            }
            else weatherStrength=MoveTowards(weatherStrength,target==WeatherKind.Clear ? 0 : 1,dt*.32f);
        }
        bool OpenToSky(Vector3 p)
        {
            int x=FloorToInt(p.x),z=FloorToInt(p.z);
            // Only inspect loaded columns; an atmospheric effect must never generate distant sectors.
            return p.y>Valley.Sea+.2f && Valley.Inside(x,0,z) && terrain.Loaded(x,z) && p.y>(p.y<Valley.Layer ? valley.GroundTop(x,z) : valley.Top(x,z))+.35f;
        }
        void UpdateWeather(int region,Vector3 position,float dt)
        {
            // Historical gameplay and G1 graphics tests remain free of weather; the dedicated suite opts in.
            if (!graphicsInitialized || graphicsQuality==0 || (testing && !weatherCheck) ||
                mode!=ScreenMode.Playing || weatherChoice==WeatherChoice.Off)
            {
                HideWeather();
                return;
            }
            dt=Clamp(dt,0,.1f);
            StepWeather(region,dt);
            if (weatherStrength<=0) { HideWeather(); return; }
            if ((position-lastWeatherEye).sqrMagnitude>18*18)
            {
                ClearWeatherParticles(); nextWeatherShelter=0;
            }
            lastWeatherEye=position;
            if (Time.unscaledTime>=nextWeatherShelter)
            {
                weatherOutside=OpenToSky(position);
                nextWeatherShelter=Time.unscaledTime+.15f;
            }
            bool wet=weatherKind==WeatherKind.Rain || weatherKind==WeatherKind.Storm;
            // A gentle, infrequent distant sky glow. No full-screen white flash or damage.
            weatherPulse=MoveTowards(weatherPulse,0,dt*1.6f);
            if (weatherKind==WeatherKind.Storm && weatherStrength>.7f)
            {
                weatherStormClock+=dt;
                if (weatherStormClock>=weatherNextThunder)
                {
                    weatherPulse=.45f;
                    weatherNextThunder=weatherStormClock+24+(float)weatherRandom.NextDouble()*18;
                    if (!testing && ambience!=Soundscape.Quiet)
                    {
                        EnsureWeatherAudio();
                        weatherThunderSource.PlayOneShot(weatherThunderClip,weatherOutside ? .24f : .09f);
                    }
                }
            }
            // Weather remains visible in the distant sky from a shelter, but no precipitation is emitted inside.
            Shader.SetGlobalVector(WeatherId,new Vector4((int)weatherKind,weatherStrength,weatherPulse,0));
            if (weatherOutside) EmitWeather(position,dt); else ClearWeatherParticles();
            UpdateWeatherAudio(wet,dt);
        }
        void EnsureWeatherParticles()
        {
            if (weatherParticles || weatherShaderUnavailable) return;
            Shader shader=Resources.Load<Shader>("WeatherParticles");
            if (!shader || !shader.isSupported)
            {
                weatherShaderUnavailable=true;
                Debug.LogWarning("Valcraft: weather particle shader unavailable; atmosphere remains available.");
                return;
            }
            var obj=new GameObject("Valcraft - météo");
            obj.SetActive(false);
            obj.transform.SetParent(transform,false);
            weatherParticles=obj.AddComponent<ParticleSystem>();
            var main=weatherParticles.main;
            main.loop=true; main.playOnAwake=false;
            main.simulationSpace=ParticleSystemSimulationSpace.World;
            main.maxParticles=800;
            main.startSpeed=0;
            main.gravityModifier=0;
            main.cullingMode=ParticleSystemCullingMode.AlwaysSimulate;
            var emission=weatherParticles.emission; emission.enabled=false;
            var shape=weatherParticles.shape; shape.enabled=false;
            weatherRenderer=obj.GetComponent<ParticleSystemRenderer>();
            weatherRenderer.alignment=ParticleSystemRenderSpace.View;
            weatherRenderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            weatherRenderer.receiveShadows=false;
            weatherMaterial=new Material(shader);
            weatherRenderer.sharedMaterial=weatherMaterial;
            obj.SetActive(true);
            weatherParticles.Play();
        }
        void ClearWeatherParticles()
        {
            weatherCarry=0;
            if (weatherParticles && weatherParticles.particleCount>0) weatherParticles.Clear();
        }
        float WeatherRandom(float min,float max) => min+(max-min)*(float)weatherRandom.NextDouble();
        void EmitWeather(Vector3 center,float dt)
        {
            EnsureWeatherParticles();
            if (!weatherParticles) return;
            bool rain=weatherKind==WeatherKind.Rain || weatherKind==WeatherKind.Storm;
            if (weatherRenderKind!=weatherKind)
            {
                weatherRenderer.renderMode=rain ? ParticleSystemRenderMode.Stretch : ParticleSystemRenderMode.Billboard;
                weatherRenderer.lengthScale=rain ? 5f : 1f;
                weatherRenderer.velocityScale=rain ? .035f : 0f;
                weatherRenderKind=weatherKind;
            }
            float quality=graphicsQuality>=2 ? 1f : .65f;
            int budget=graphicsQuality>=2 ? 800 : 450;
            float rate=weatherKind==WeatherKind.Storm ? 420 : weatherKind==WeatherKind.Rain ? 280 :
                weatherKind==WeatherKind.Snow ? 95 : weatherKind==WeatherKind.Sand ? 110 : 75;
            weatherCarry+=rate*quality*weatherStrength*dt;
            // Never catch up unboundedly after a slow frame or emit beyond the selected budget.
            int count=Min(Min(32,FloorToInt(weatherCarry)),Max(0,budget-weatherParticles.particleCount));
            weatherCarry-=FloorToInt(weatherCarry);
            for (int i=0;i<count;i++)
            {
                float x=center.x+WeatherRandom(-12,12),z=center.z+WeatherRandom(-12,12);
                int bx=FloorToInt(x),bz=FloorToInt(z);
                if (!Valley.Inside(bx,0,bz) || !terrain.Loaded(bx,bz)) continue;
                float floor=Max(Valley.Sea+.03f,(center.y<Valley.Layer ? valley.GroundTop(bx,bz) : valley.Top(bx,bz))+1f);
                float y=center.y+(rain ? WeatherRandom(4,11) : WeatherRandom(-2,8));
                if (y<=floor+.1f) continue;
                Vector3 speed; Color color; float size;
                switch(weatherKind)
                {
                    case WeatherKind.Storm: speed=new Vector3(2,-23,.35f); color=new Color(.69f,.81f,.94f,.66f); size=.085f; break;
                    case WeatherKind.Rain: speed=new Vector3(.65f,-18,.15f); color=new Color(.72f,.86f,1,.62f); size=.075f; break;
                    case WeatherKind.Snow: speed=new Vector3(.20f,-2.8f,.12f); color=new Color(.93f,.97f,1,.86f); size=WeatherRandom(.09f,.19f); break;
                    case WeatherKind.Sand: speed=new Vector3(4.3f,-3.3f,.45f); color=new Color(.87f,.67f,.39f,.48f); size=WeatherRandom(.08f,.18f); break;
                    default: speed=new Vector3(.65f,-2.6f,.25f); color=new Color(.67f,.62f,.60f,.70f); size=WeatherRandom(.07f,.15f); break;
                }
                float lifetime=Min((y-floor)/(-speed.y),rain ? 1.15f : 4.5f);
                // Conservative second height sample at the projected landing point; no physics raycasts.
                int ex=FloorToInt(x+speed.x*lifetime),ez=FloorToInt(z+speed.z*lifetime);
                if (!Valley.Inside(ex,0,ez) || !terrain.Loaded(ex,ez)) continue;
                float landing=Max(floor,(center.y<Valley.Layer ? valley.GroundTop(ex,ez) : valley.Top(ex,ez))+1f);
                lifetime=Min(lifetime,(y-landing)/(-speed.y));
                if (lifetime<.08f) continue;
                var drop=new ParticleSystem.EmitParams { position=new Vector3(x,y,z),velocity=speed,
                    startLifetime=lifetime,startSize=size,startColor=color };
                weatherParticles.Emit(drop,1);
            }
        }
        void EnsureWeatherAudio()
        {
            if (weatherRainSource) return;
            const int rate=22050;
            var rng=new System.Random(179);
            var rain=new float[rate*6]; var thunder=new float[rate*3];
            float low=0,rumble=0;
            for (int i=0;i<rain.Length;i++)
            {
                float white=(float)rng.NextDouble()*2-1;
                low=Lerp(low,white,.16f);
                float t=i/(float)rate;
                rain[i]=(white*.16f+low*.34f)*(.85f+.15f*Sin(t*PI*2/6))*Clamp01(Min(t,6-t)*16);
            }
            for (int i=0;i<thunder.Length;i++)
            {
                float t=i/(float)rate;
                rumble=Lerp(rumble,(float)rng.NextDouble()*2-1,.018f);
                thunder[i]=(.48f*rumble+.14f*Sin(2*PI*(43*t-2*t*t)))*Clamp01(t*4)*Pow(Clamp01(1-t/3),1.6f);
            }
            weatherRainClip=AudioClip.Create("Valcraft pluie",rain.Length,1,rate,false); weatherRainClip.SetData(rain,0);
            weatherThunderClip=AudioClip.Create("Valcraft tonnerre",thunder.Length,1,rate,false); weatherThunderClip.SetData(thunder,0);
            weatherRainSource=eye.gameObject.AddComponent<AudioSource>(); weatherRainSource.clip=weatherRainClip;
            weatherRainSource.playOnAwake=false; weatherRainSource.loop=true; weatherRainSource.volume=0;
            weatherThunderSource=eye.gameObject.AddComponent<AudioSource>(); weatherThunderSource.playOnAwake=false;
        }
        void UpdateWeatherAudio(bool wet,float dt)
        {
            if (testing) return;
            bool audible=wet && ambience!=Soundscape.Quiet;
            if (ambience!=Soundscape.Quiet)
            {
                // SyncLife resets the normal ambient volumes before this presentation-only adjustment.
                if (birds) birds.volume*=1-weatherStrength*.78f;
                if (crickets) crickets.volume*=1-weatherStrength*.60f;
                if (breeze && weatherOutside && (weatherKind==WeatherKind.Storm || weatherKind==WeatherKind.Sand || weatherKind==WeatherKind.Ash))
                    breeze.volume=Max(breeze.volume,weatherStrength*.32f);
            }
            if (audible) EnsureWeatherAudio();
            if (!weatherRainSource) return;
            if (ambience==Soundscape.Quiet && weatherThunderSource.isPlaying) weatherThunderSource.Stop();
            float target=audible ? weatherStrength*(weatherOutside ? (weatherKind==WeatherKind.Storm ? .36f : .25f) : .065f) : 0;
            weatherRainSource.volume=MoveTowards(weatherRainSource.volume,target,dt*.7f);
            if (target>0 && !weatherRainSource.isPlaying) weatherRainSource.Play();
            if (target==0 && weatherRainSource.volume<=0 && weatherRainSource.isPlaying) weatherRainSource.Stop();
        }
    }
}
