using System;
using System.Collections.Generic;
using System.IO;
using HarmonyLib;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace Pudding.Slimes
{
    // Use a fresh native modal, but never call the victory/retirement callbacks.
    internal static class PrincessCinema
    {
        internal static string DirectoryPath;
        static readonly System.Reflection.FieldInfo stack=AccessTools.Field(typeof(KScreenManager),"screenStack");
        internal static bool TryShow(System.Action onFinish)
        {
            if(GameScreenManager.Instance==null || KScreenManager.Instance==null || ScreenPrefabs.Instance==null ||
               PrincessFlight.Current==null || SpeedControlScreen.Instance==null || SpeedControlScreen.Instance.IsPaused) return false;
            if(stack?.GetValue(KScreenManager.Instance) is List<KScreen> screens)
                foreach(var s in screens)
                    if(s!=null && s.IsScreenActive() && s.IsModal()) return false;
            string intro=Path.Combine(DirectoryPath,SlimeText.Movie("Anomaly",".webm"));
            string loop=Path.Combine(DirectoryPath,SlimeText.Movie("Anomaly_loop",".webm"));
            if(!File.Exists(intro))
            {
                Debug.LogWarning("[PuddingSlimes] Missing cinematic. Continuing with the anomaly notification.");
                onFinish?.Invoke();
                return true;
            }
            VideoScreen screen=null;
            try
            {
                screen=GameScreenManager.Instance.StartScreen(ScreenPrefabs.Instance.VideoScreen.gameObject).GetComponent<VideoScreen>();
                screen.pause=true;
                screen.Show(true);
                screen.DisableAllMedia();
                screen.gameObject.AddComponent<PrincessPlayback>().Begin(screen,intro,loop,onFinish);
            }
            catch(Exception e)
            {
                Debug.LogWarning("[PuddingSlimes] Cannot play anomaly: "+e);
                if(screen!=null) screen.Stop();
            }
            // Video failure never consumes a second launch or prevents the rescue.
            return true;
        }
    }

    public sealed class PrincessPlayback : MonoBehaviour
    {
        VideoScreen modal;
        VideoPlayer intro,loop;
        RawImage surface;
        KButton proceed;
        RenderTexture first,tail;
        System.Action finished;
        float lastProgress;
        long lastFrame=-1;
        bool ending,closed;
        FramePlayback frames;
        public void Begin(VideoScreen screen,string movie,string repeat,System.Action onFinish)
        {
            modal=screen;
            finished=onFinish;
            modal.OnStop+=Release;
            var fields=Traverse.Create(screen);
            var original=fields.Field("videoPlayer").GetValue<VideoPlayer>();
            surface=original.GetComponent<RawImage>();
            original.playOnAwake=false;
            original.gameObject.SetActive(true);
            original.Stop();
            fields.Field("videoSkippable").SetValue(true);
            fields.Field("closeButton").GetValue<KButton>().gameObject.SetActive(true);
            proceed=fields.Field("proceedButton").GetValue<KButton>();
            proceed.gameObject.SetActive(false);
            fields.Field("fadeOverlay").GetValue<Image>().color=Color.clear;
            // Moono implements VideoClip but cannot stream a local URL.
            if(typeof(VideoPlayer).GetProperty("url")?.CanWrite!=true)
            {
                frames=new FramePlayback();
                frames.Open(Path.GetDirectoryName(movie),surface,Volume());
                return;
            }
            lastProgress=Time.realtimeSinceStartup;
            first=MakeTexture();
            surface.texture=first;
            intro=Player(movie,first,false);
            intro.loopPointReached+=ToLoop;
            intro.prepareCompleted+=StartMovie;
            if(File.Exists(repeat))
            {
                tail=MakeTexture();
                loop=Player(repeat,tail,true);
                loop.Prepare();
            }
            intro.Prepare();
        }
        static RenderTexture MakeTexture()
        {
            var rt=new RenderTexture(1920,1080,0,RenderTextureFormat.ARGB32);
            rt.Create();
            var old=RenderTexture.active;
            RenderTexture.active=rt;
            GL.Clear(true,true,Color.black);
            RenderTexture.active=old;
            return rt;
        }
        VideoPlayer Player(string filename,RenderTexture output,bool repeats)
        {
            var go=new GameObject(repeats?"AnomalyHold":"AnomalyIntro");
            go.transform.SetParent(transform,false);
            var p=go.AddComponent<VideoPlayer>();
            p.playOnAwake=false;
            var type=typeof(VideoPlayer);
            type.GetProperty("source")?.SetValue(p,VideoSource.Url);
            type.GetProperty("url").SetValue(p,new Uri(Path.GetFullPath(filename)).AbsoluteUri);
            type.GetProperty("renderMode")?.SetValue(p,VideoRenderMode.RenderTexture);
            p.targetTexture=output;
            p.audioOutputMode=repeats?VideoAudioOutputMode.None:VideoAudioOutputMode.Direct;
            p.timeReference=VideoTimeReference.Freerun;
            p.waitForFirstFrame=true;
            p.isLooping=repeats;
            return p;
        }
        static float Volume()
        {
            float v=1f;
            var levels=AudioMixer.instance?.userVolumeSettings;
            if(levels!=null)
                foreach(var bus in levels)
                    if(string.Equals(bus.Key,"Master",StringComparison.OrdinalIgnoreCase) ||
                       string.Equals(bus.Key,"Music",StringComparison.OrdinalIgnoreCase)) v*=Mathf.Clamp01(bus.Value.busLevel);
            return v;
        }
        void StartMovie(VideoPlayer p)
        {
            if(closed) return;
            var type=typeof(VideoPlayer);
            if(type.GetProperty("canSetDirectAudioVolume")?.GetValue(p) is bool can && can &&
                Convert.ToInt32(type.GetProperty("audioTrackCount")?.GetValue(p))>0)
                type.GetMethod("SetDirectAudioVolume")?.Invoke(p,new object[]{(ushort)0,Volume()});
            p.Play();
        }
        void ToLoop(VideoPlayer p)
        {
            if(closed || ending) return;
            ending=true;
            proceed.gameObject.SetActive(true);
            if(loop!=null && loop.isPrepared) loop.Play();
            // The last rendered frame also works as a still if the optional loop is unavailable.
        }
        void Update()
        {
            if(closed) return;
            if(frames!=null)
            {
                try
                {
                    if(frames.Tick() && !ending)
                    {
                        ending=true;
                        proceed.gameObject.SetActive(true);
                    }
                }
                catch(Exception e)
                {
                    Debug.LogWarning("[PuddingSlimes] Anomaly frames: "+e.Message);
                    modal.Stop();
                }
                return;
            }
            if(intro==null) return;
            if(ending)
            {
                if(loop!=null && loop.isPlaying && loop.frame>=0) surface.texture=tail;
                return;
            }
            if(intro.frame!=lastFrame)
            {
                lastFrame=intro.frame;
                lastProgress=Time.realtimeSinceStartup;
            }
            if(Time.realtimeSinceStartup-lastProgress>12) modal.Stop();
        }
        void OnDestroy()=>Release();
        void Release()
        {
            if(closed) return;
            closed=true;
            if(modal!=null) modal.OnStop-=Release;
            if(surface!=null) surface.texture=null;
            frames?.Dispose();
            frames=null;
            foreach(var p in new[]{intro,loop})
                if(p!=null)
                {
                    p.prepareCompleted-=StartMovie;
                    p.loopPointReached-=ToLoop;
                    p.Stop();
                    p.targetTexture=null;
                    Destroy(p.gameObject);
                }
            foreach(var rt in new[]{first,tail})
                if(rt!=null) {rt.Release();Destroy(rt);}
            finished?.Invoke();
            finished=null;
            Destroy(this);
        }
    }
}
