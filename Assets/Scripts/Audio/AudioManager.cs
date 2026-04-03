using System.Collections.Generic;
using UnityEngine;
using ClaudeCode3D.Core;
using ClaudeCode3D.Agents;

namespace ClaudeCode3D.Audio
{
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        AudioSource sfxSource;
        EventBridge eventBridge;

        // Generated audio clips
        readonly Dictionary<string, AudioClip> clips = new();

        void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.spatialBlend = 0.5f;
            GenerateClips();
        }

        void Start()
        {
            eventBridge = FindAnyObjectByType<EventBridge>();
            if (eventBridge != null)
                eventBridge.OnEvent += HandleEvent;
        }

        void HandleEvent(VisualizationEvent evt)
        {
            switch (evt.type)
            {
                case VizEventType.ToolStart:
                    PlayClip("tool_start");
                    break;
                case VizEventType.ToolEnd:
                    PlayClip("tool_end");
                    break;
                case VizEventType.AgentSpawn:
                    PlayClip("construction");
                    break;
                case VizEventType.Error:
                    PlayClip("error");
                    break;
                case VizEventType.AgentComplete:
                    PlayClip("complete");
                    break;
                case VizEventType.ContextCompact:
                    PlayClip("shredder");
                    break;
                case VizEventType.LLMTurn:
                    PlayClip("typing");
                    break;
            }
        }

        void PlayClip(string name)
        {
            if (clips.TryGetValue(name, out var clip))
                sfxSource.PlayOneShot(clip, 0.3f);
        }

        void GenerateClips()
        {
            // Generate simple procedural audio clips
            clips["typing"] = GenerateTone(0.1f, 800, 0.05f);
            clips["tool_start"] = GenerateTone(0.15f, 600, 0.1f);
            clips["tool_end"] = GenerateTone(0.1f, 1000, 0.08f);
            clips["construction"] = GenerateNoise(0.3f, 0.15f);
            clips["error"] = GenerateTone(0.3f, 300, 0.2f);
            clips["complete"] = GenerateChime();
            clips["shredder"] = GenerateNoise(0.5f, 0.1f);
            clips["footstep"] = GenerateNoise(0.05f, 0.08f);
        }

        static AudioClip GenerateTone(float duration, float frequency, float volume)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = 1f - (t / duration); // fade out
                data[i] = Mathf.Sin(2f * Mathf.PI * frequency * t) * volume * envelope;
            }
            var clip = AudioClip.Create("tone", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip GenerateNoise(float duration, float volume)
        {
            int sampleRate = 44100;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float envelope = 1f - ((float)i / samples);
                data[i] = Random.Range(-1f, 1f) * volume * envelope;
            }
            var clip = AudioClip.Create("noise", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip GenerateChime()
        {
            int sampleRate = 44100;
            float duration = 0.4f;
            int samples = (int)(sampleRate * duration);
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                float envelope = 1f - (t / duration);
                data[i] = (Mathf.Sin(2f * Mathf.PI * 1200 * t) * 0.3f +
                           Mathf.Sin(2f * Mathf.PI * 1500 * t) * 0.2f +
                           Mathf.Sin(2f * Mathf.PI * 1800 * t) * 0.1f) * envelope;
            }
            var clip = AudioClip.Create("chime", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        void OnDestroy()
        {
            if (eventBridge != null)
                eventBridge.OnEvent -= HandleEvent;
        }
    }
}
