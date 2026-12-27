// The sound of the game: short sounds from their place in the world, loops, music, the muffled hearing of S5, and spoken lines.
using System;
using System.Collections.Generic;
using CM.Contracts;
using CM.Core;
using UnityEngine;
using Object = UnityEngine.Object;

namespace CM.Audio
{
    public sealed class GameAudio : IGameAudio, IGameMusic, IDisposable
    {
        public const int PoolSize = 24;
        const float LoopFadeSeconds = 0.7f, MuffleSeconds = 1.2f, OpenCutoff = 22000, MuffledCutoff = 480;
        const string BedLine = "goddess.owner";     // behind this line there are only the children of the village

        sealed class Loop
        {
            public Voice Voice;
            public float Target, Gain;
            public bool Running;       // own note: Unity says "not playing" while the sound is paused
            public ClipLoader Loader;  // null = the clip is there from the start
        }

        readonly Services services;
        readonly GameObject root;
        readonly Voice[] pool = new Voice[PoolSize];
        readonly Dictionary<string, Loop> loops = new Dictionary<string, Loop>();
        readonly List<Loop> loopList = new List<Loop>();
        readonly Dictionary<Pcm, AudioClip> clips = new Dictionary<Pcm, AudioClip>();
        readonly Dictionary<string, float> lastStart = new Dictionary<string, float>();
        readonly HashSet<string> unknown = new HashSet<string>();
        readonly System.Random random = new System.Random(11);
        readonly AudioSource speaker;
        readonly CaptionView captions;
        readonly GameMusic music;

        float now;                  // real seconds: how sounds run
        float storyNow;             // game seconds: how the story runs
        float speakingUntil, bedUntil, stingUntil, muffle, muffleTarget;
        float effects;              // the volume settings of this frame
        bool listenerChecked;

        public GameAudio(Services s)
        {
            services = s;
            root = new GameObject("CM Audio");
            root.AddComponent<AudioRunner>().Audio = this;
            for (int i = 0; i < pool.Length; i++) pool[i] = NewVoice("sound " + i);
            speaker = NewVoice("voice").Source;
            speaker.priority = 0;
            captions = new CaptionView(s, root.transform, StopVoice);
            s.Captions = captions;
            music = new GameMusic(s, NewVoice, Muffle, v => Destroy(v.Source.gameObject));
            effects = EffectsVolume();
            SoundBank.Prepare();
        }

        public bool Speaking => storyNow < speakingUntil;
        /// 0 = clear hearing, 1 = as under water.
        public float MuffleAmount => muffle;
        public AudioClip VoiceClip => speaker.clip;
        public GameObject Root => root;
        public GameMusic Music => music;

        // ---------------------------------------------------------------- music and volume

        public void SetMusic(string theme, float war01) => music.Set(theme, war01);
        public void StopMusic() => music.Stop();

        /// Settings.Volume is the whole, the others are parts of it. A change is heard at once, also in sounds that already run.
        float EffectsVolume() => Mathf.Clamp01(services.Settings.Volume) * Mathf.Clamp01(services.Settings.EffectsVolume);
        float VoiceVolume() => Mathf.Clamp01(services.Settings.Volume) * Mathf.Clamp01(services.Settings.VoiceVolume);
        float Part(Profile p) => p.Music ? Mathf.Clamp01(services.Settings.Volume) * Mathf.Clamp01(services.Settings.MusicVolume) : effects;

        /// Behind a voice the music steps back. Behind the owner's line there are only the children, and "win", "lose" and
        /// "conditions met" stand nearly alone.
        float MusicBehind() => bedUntil > 0 ? 0 : now < stingUntil ? GameMusic.BehindSting : Speaking ? GameMusic.BehindVoice : 1;

        // ---------------------------------------------------------------- short sounds

        public void Play(string id, Vector3 position, float volume = 1f)
        {
            Profile profile = SoundBank.Get(id);
            if (profile == null || profile.Music) { Warn(id); return; }      // a piece of music is no short sound: SetMusic
            if (lastStart.TryGetValue(id, out float last) && now - last < profile.Gap) return;
            Voice voice = Pick(id, profile);
            if (voice == null) return;
            lastStart[id] = now;

            AudioSource source = voice.Source;
            source.Stop();
            voice.Id = id;
            voice.Profile = profile;
            source.clip = Clip(id, SoundBank.Shot(id));
            source.loop = false;
            source.pitch = 1 + profile.Jitter * ((float)random.NextDouble() * 2 - 1);
            voice.Asked = Mathf.Clamp01(volume * profile.Volume);
            source.volume = voice.Asked * EffectsVolume();
            source.priority = profile.Priority;
            source.spatialBlend = profile.Spatial ? 1 : 0;
            source.transform.position = position;
            Distances(voice);
            Muffle(voice);
            voice.Started = now;
            voice.Until = now + source.clip.length / source.pitch;
            if (id == "win" || id == "lose" || id == "letters.tone") stingUntil = now + source.clip.length * 0.75f;
            source.Play();
        }

        /// A free source, or one that matters less. null = the new sound is not played.
        Voice Pick(string id, Profile profile)
        {
            Voice free = null, same = null, weakest = null;
            int count = 0;
            foreach (Voice v in pool)
            {
                if (now >= v.Until) { if (free == null) free = v; continue; }
                if (v.Id == id)
                {
                    count++;
                    if (same == null || v.Started < same.Started) same = v;
                }
                if (weakest == null || v.Profile.Priority > weakest.Profile.Priority ||
                    v.Profile.Priority == weakest.Profile.Priority && v.Started < weakest.Started) weakest = v;
            }
            // Many fighters at once: the sounds that already run are enough. A rare important sound starts again.
            if (count >= profile.Voices) return profile.Priority < 100 ? same : null;
            if (free != null) return free;
            return weakest != null && weakest.Profile.Priority >= profile.Priority ? weakest : null;
        }

        /// How many sources play this id now.
        public int Playing(string id)
        {
            int n = 0;
            foreach (Voice v in pool) if (v.Id == id && now < v.Until) n++;
            return n;
        }

        /// The source that started this id last, or null.
        public AudioSource SourceOf(string id)
        {
            Voice best = null;
            foreach (Voice v in pool) if (v.Id == id && now < v.Until && (best == null || v.Started >= best.Started)) best = v;
            if (best != null) return best.Source;
            return loops.TryGetValue(id, out Loop l) ? l.Voice.Source : null;
        }

        // ---------------------------------------------------------------- loops

        public void SetLoop(string id, bool on, float volume = 1f)
        {
            if (id == SoundIds.Muffled) { muffleTarget = on ? Mathf.Clamp01(volume) : 0; return; }
            if (!loops.TryGetValue(id, out Loop loop))
            {
                if (!on) return;
                Profile profile = SoundBank.Get(id);
                if (profile == null) { Warn(id); return; }
                loop = new Loop { Voice = NewVoice("loop " + id) };
                loop.Voice.Id = id;
                loop.Voice.Profile = profile;
                loop.Voice.Source.loop = true;
                loop.Voice.Source.priority = profile.Priority;
                if (profile.Late) loop.Loader = new ClipLoader(id);
                else loop.Voice.Source.clip = Clip(id + " loop", SoundBank.Loop(id));
                loops[id] = loop;
                loopList.Add(loop);
            }
            loop.Target = on ? Mathf.Clamp01(volume * loop.Voice.Profile.Volume) : 0;
            if (on) Begin(loop);
        }

        void Begin(Loop loop)
        {
            if (!loop.Running && loop.Target > 0 && loop.Voice.Source.clip != null)
            {
                // the air and the rain come slowly, a heart or a breath is there at once
                loop.Gain = Synth.IsAmbient(loop.Voice.Id) ? 0 : loop.Target;
                loop.Voice.Source.volume = loop.Gain * Part(loop.Voice.Profile);
                Muffle(loop.Voice);
                loop.Voice.Source.Play();
                loop.Running = true;
            }
        }

        /// True while the loop is on (not while it only fades out).
        public bool Looping(string id) => loops.TryGetValue(id, out Loop l) && l.Target > 0;
        /// The loudness of the loop now, after fading.
        public float LoopGain(string id) => loops.TryGetValue(id, out Loop l) ? l.Gain : 0;

        /// Waits until all wanted loops and the wanted music are computed. Only for tests: the game never waits.
        public void FinishLoading()
        {
            foreach (Loop loop in loopList) if (loop.Loader != null) { loop.Loader.Finish(); Loaded(loop); }
            music.FinishLoading();
        }

        void Loaded(Loop loop)
        {
            if (loop.Loader == null || loop.Loader.Clip == null || loop.Voice.Source.clip != null) return;
            loop.Voice.Source.clip = loop.Loader.Clip;
            Begin(loop);
        }

        // ---------------------------------------------------------------- spoken lines

        public float Say(string lineId)
        {
            string text = GameText.Get(lineId);
            AudioClip clip = VoiceFiles.Load(lineId);
            float seconds = clip != null ? clip.length + 0.35f : 0.06f * text.Length + 1.2f;

            speaker.Stop();
            speaker.clip = clip;
            if (clip != null)
            {
                speaker.volume = VoiceVolume();
                speaker.Play();
            }
            speakingUntil = storyNow + seconds;
            // The letters of the game are already there to read. Without captions the words are heard; a line that has no voice is always shown.
            bool shown = services.Settings.Captions || clip == null;
            if (!shown) captions.Hide();
            if (shown && !lineId.StartsWith("letters.")) captions.Show(text, seconds, CaptionView.StyleOf(lineId));

            if (lineId == BedLine) { bedUntil = speakingUntil; SetLoop(Synth.Children, true); }
            else EndBed();
            return seconds;
        }

        void StopVoice()
        {
            speaker.Stop();
            speakingUntil = storyNow;
            EndBed();
        }

        void EndBed()
        {
            bedUntil = 0;
            SetLoop(Synth.Children, false);
        }

        // ---------------------------------------------------------------- every frame

        /// deltaTime = game seconds, realDeltaTime = clock seconds. AudioRunner calls it; edit mode tests call it themselves.
        public void Tick(float deltaTime, float realDeltaTime)
        {
            now += realDeltaTime;
            storyNow += deltaTime;
            CheckListener();
            if (bedUntil > 0 && storyNow >= bedUntil) EndBed();

            bool muffleMoves = muffle != muffleTarget;
            if (muffleMoves)
            {
                muffle = Mathf.MoveTowards(muffle, muffleTarget, realDeltaTime / MuffleSeconds);
                foreach (Voice v in music.Voices) Muffle(v);
            }
            effects = EffectsVolume();
            speaker.volume = VoiceVolume();

            foreach (Voice v in pool)
            {
                if (now >= v.Until) continue;
                v.Source.volume = v.Asked * effects;
                if (v.Profile.Spatial) Distances(v);       // the player may have grown or shrunk
                if (muffleMoves) Muffle(v);
            }

            for (int i = 0; i < loopList.Count; i++)
            {
                Loop loop = loopList[i];
                if (loop.Loader != null && loop.Voice.Source.clip == null) { loop.Loader.Step(); Loaded(loop); if (!loop.Running) continue; }
                if (muffleMoves) Muffle(loop.Voice);
                float target = bedUntil > 0 && loop.Voice.Id != Synth.Children && !loop.Voice.Profile.Inside ? 0 : loop.Target;
                if (loop.Gain != target) loop.Gain = Mathf.MoveTowards(loop.Gain, target, realDeltaTime / LoopFadeSeconds);
                loop.Voice.Source.volume = loop.Gain * Part(loop.Voice.Profile);
                if (loop.Gain <= 0 && loop.Target <= 0 && loop.Running)
                {
                    loop.Voice.Source.Stop();
                    loop.Running = false;
                }
            }

            music.Tick(realDeltaTime, MusicBehind());
            captions.Tick(deltaTime);
        }

        /// Without an ear nothing is heard. The player package puts one on the head; this is for the case that it does not.
        void CheckListener()
        {
            if (listenerChecked || services.Rig == null || services.Rig.Camera == null) return;
            listenerChecked = true;
            if (Object.FindAnyObjectByType<AudioListener>() == null) services.Rig.Camera.gameObject.AddComponent<AudioListener>();
        }

        // ---------------------------------------------------------------- helpers

        Voice NewVoice(string name)
        {
            var go = new GameObject(name);
            go.SetActive(false);                    // or the new source plays at once, without a sound in it, and Unity warns
            go.transform.SetParent(root.transform, false);
            var source = go.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.dopplerLevel = 0;
            source.spread = 40;
            source.rolloffMode = AudioRolloffMode.Logarithmic;
            var filter = go.AddComponent<AudioLowPassFilter>();
            filter.enabled = false;
            go.SetActive(true);
            return new Voice { Source = source, Filter = filter };
        }

        /// A giant hears as far as he is tall.
        void Distances(Voice v)
        {
            if (!v.Profile.Spatial) return;
            float scale = services.Rig != null ? Mathf.Max(1, services.Rig.Scale) : 1;
            v.Source.minDistance = v.Profile.Reach * scale;
            v.Source.maxDistance = v.Profile.Reach * scale * 60;
        }

        void Muffle(Voice v)
        {
            bool on = muffle > 0.001f && !v.Profile.Inside;
            v.Filter.enabled = on;
            if (on) v.Filter.cutoffFrequency = OpenCutoff * Mathf.Pow(MuffledCutoff / OpenCutoff, muffle);
        }

        AudioClip Clip(string name, Pcm pcm)
        {
            if (clips.TryGetValue(pcm, out AudioClip clip)) return clip;
            clip = AudioClip.Create(name, pcm.Samples.Length / pcm.Channels, pcm.Channels, pcm.Rate, false);
            clip.SetData(pcm.Samples, 0);
            clips[pcm] = clip;
            return clip;
        }

        void Warn(string id)
        {
            if (unknown.Add(id ?? "")) Debug.LogWarning("CM AUDIO unknown sound id: " + id);
        }

        public void Dispose()
        {
            captions.Dispose();
            music.Dispose();
            foreach (Loop loop in loopList) loop.Loader?.Dispose();
            foreach (AudioClip clip in clips.Values) Destroy(clip);
            clips.Clear();
            Destroy(root);
        }

        static void Destroy(Object thing)
        {
            if (thing == null) return;
            if (Application.isPlaying) Object.Destroy(thing);
            else Object.DestroyImmediate(thing);
        }
    }
}
