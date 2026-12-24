using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using static UnityEngine.Mathf;

namespace Valcraft
{
    public sealed partial class Game
    {
        void CheckClimate()
        {
            for (int seed=-5;seed<=5;seed++)
            {
                Require(WeatherClimate.At(seed,0,0)==WeatherKind.Clear && WeatherClimate.At(seed,4,27.99)==WeatherKind.Clear &&
                    WeatherClimate.At(seed,2,82)==WeatherKind.Clear,"Calm boundaries seed "+seed);
                Require(WeatherClimate.At(seed,0,60)==WeatherKind.Sand && WeatherClimate.At(seed,1,60)==WeatherKind.Ash &&
                    WeatherClimate.At(seed,2,60)==WeatherKind.Snow,"Biome precipitation seed "+seed);
                var valleyWeather=WeatherClimate.At(seed,-1,60);
                Require(valleyWeather==WeatherKind.Rain || valleyWeather==WeatherKind.Storm,"Temperate precipitation seed "+seed);
                var first=WeatherClimate.At(seed,4,163);
                WeatherClimate.At(seed+1,3,179);
                Require(first==WeatherClimate.At(seed,4,163),"Weather clock independent of other queries");
            }
            for (int choice=2;choice<=6;choice++)
                Require(WeatherClimate.Resolve((WeatherChoice)choice,0,0,0)==(WeatherKind)(choice-1),"Forced weather "+choice);
            Require(WeatherClimate.Resolve(WeatherChoice.Off,0,0,60)==WeatherKind.Clear,"Weather off");
            Require(WeatherClimate.At(0,-1,double.NaN)==WeatherKind.Clear && WeatherClimate.At(0,-1,-1)==WeatherKind.Clear,"Invalid weather clock");
        }
        static void CheckLightIndex()
        {
            var rng=new System.Random(271);
            var sources=new List<(Vector3 center,Vector3 color,bool warm)>();
            var index=new LightBands();
            for (int i=0;i<240;i++)
            {
                var p=new Vector3(rng.Next(-5,21)+.5f,rng.Next(1,Valley.Height)+.5f,rng.Next(-5,21)+.5f);
                sources.Add((p,new Vector3((float)rng.NextDouble(),(float)rng.NextDouble(),(float)rng.NextDouble()),i%2==0));
            }
            // Explicit light/band boundaries as well as deterministic random inputs.
            sources.Add((new Vector3(0,7.5f,0),Vector3.one,true));
            sources.Add((new Vector3(0,159.5f,0),Vector3.one,false));
            index.Build(sources);
            int candidates=0,comparisons=0;
            for (int i=0;i<5000;i++)
            {
                Vector3 v=i<328 ? new Vector3(0,i*.5f-2,0) :
                    new Vector3((float)rng.NextDouble()*28-6,(float)rng.NextDouble()*166-3,(float)rng.NextDouble()*28-6);
                // Independent baseline, copied verbatim from the original full scan.
                var expected=Vector3.zero;
                foreach (var source in sources)
                {
                    float f=1-(v-source.center).sqrMagnitude/(source.warm ? 25 : 18);
                    if (f>0) expected=Vector3.Max(expected,source.color*(f*f*(source.warm ? .72f : .38f)));
                }
                if (!expected.Equals(index.At(v,sources))) throw new InvalidOperationException("Light index mismatch at "+v);
                candidates+=index.Candidates(v.y); comparisons+=sources.Count;
            }
            Require(candidates<comparisons,"Light index excludes zero-contribution sources");
            Debug.Log($"Light index: 5000 exact comparisons; {candidates} / {comparisons} candidate pairs");
            sources.Clear(); index.Build(sources);
            Require(index.At(Vector3.zero,sources).Equals(Vector3.zero) && index.Candidates(0)==0,"Empty light index after rebuild");
        }
        IEnumerator CheckWeatherAndLighting()
        {
            string folder="Weather-check";
            var frame=new WaitForEndOfFrame();
            for (int i=0;i<8;i++) yield return frame;
            try
            {
                Directory.CreateDirectory(Path.Combine(Application.dataPath,"..",folder));
                CheckClimate(); CheckLightIndex();
                Require(GraphicsReady,"G2 graphics assets ready");
                Require(terrain.Visible>0 && terrain.TotalBakes>=terrain.Visible && terrain.PendingCount==0 &&
                    terrain.PeakBakeMs>=terrain.LastBakeMs && terrain.LastBakeMs>=0,"Sector telemetry");
                RenderPreview(); ClickMenu(new Vector2(mid,610)); RenderPreview();
                Require(mode==ScreenMode.Graphics,"G2 graphics menu");
                ClickMenu(new Vector2(mid+208,188));
                Require(graphicsQuality==2,"Ultra selected");
                ClickMenu(new Vector2(mid,503));
                Require(weatherChoice==WeatherChoice.Rain,"Weather option cycles from Off to Rain");
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            yield return frame; yield return frame;
            Vector3 outdoor=new Vector3(96.5f,Max(Valley.Sea+3,valley.GroundTop(96,96)+7f),96.5f);
            mode=ScreenMode.Playing;
            eye.transform.SetPositionAndRotation(outdoor,Quaternion.Euler(12,10,0));
            for (int kind=1;kind<=5;kind++)
            {
                try
                {
                    ResetWeather(); weatherChoice=(WeatherChoice)(kind+1);
                    StepWeather(-1,4); StepWeather(-1,4);
                    Require(weatherKind==(WeatherKind)kind && Approximately(weatherStrength,1),"Weather transition "+kind);
                    Require(OpenToSky(outdoor),"Outdoor sample "+kind);
                    UpdateWeather(-1,outdoor,.1f);
                    Require(Shader.GetGlobalVector(WeatherId).x==kind && weatherOutside,"Weather globals "+kind);
                    Require(weatherParticles && weatherMaterial && weatherMaterial.shader.isSupported,"Weather material available");
                }
                catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
                for (int i=0;i<24;i++) { UpdateWeather(-1,outdoor,.1f); yield return frame; }
                try
                {
                    Require(weatherParticles.particleCount>0 && weatherParticles.particleCount<=800,"Bounded precipitation "+kind);
                    Capture(Path.Combine(folder,WeatherNames[kind]));
                }
                catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); yield break; }
            }
            try
            {
                // The camera is under the highest block in this column, and below the water line.
                var sheltered=new Vector3(96.5f,valley.GroundTop(96,96)-1,96.5f);
                Require(!OpenToSky(sheltered) && !OpenToSky(new Vector3(96.5f,Valley.Sea-1,96.5f)),"Roof and water shelter");
                nextWeatherShelter=0; UpdateWeather(-1,sheltered,.1f);
                Require(!weatherOutside && weatherParticles.particleCount==0,"Precipitation cleared under roof");
                nextWeatherShelter=0; UpdateWeather(-1,outdoor,.1f);
                mode=ScreenMode.Pause; UpdateWeather(-1,outdoor,.1f);
                Require(Shader.GetGlobalVector(WeatherId)==Vector4.zero && weatherParticles.particleCount==0,"Pause clears weather visuals");
                mode=ScreenMode.Playing; UpdateWeather(-1,outdoor,.1f);
                ApplyGraphics(0);
                Require(Shader.GetGlobalVector(WeatherId)==Vector4.zero && weatherParticles.particleCount==0,"Classic profile clears weather");
                ApplyGraphics(2);
                weatherChoice=WeatherChoice.Auto; CycleWeather();
                Require(weatherChoice==WeatherChoice.Off && Shader.GetGlobalVector(WeatherId)==Vector4.zero,"Weather off clears effects immediately");
                ResetWeather();
                Require(weatherClock==0 && weatherStrength==0 && weatherKind==WeatherKind.Clear,"World weather reset");
                Debug.Log("VALCRAFT WEATHER CHECK PASSED");
                Application.Quit();
            }
            catch (Exception ex) { Debug.LogException(ex); Application.Quit(1); }
        }
    }
}
