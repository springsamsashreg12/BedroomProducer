using UnityEngine;

public sealed class BedroomMusic : MonoBehaviour
{
    [SerializeField] private AudioClip kick;
    [SerializeField] private AudioClip snare;
    [SerializeField] private AudioClip melody;
    [SerializeField] private AudioClip click;

    private AudioClip[] samples;
    private AudioSource[] voices;
    private double[] busyUntil;
    private BedroomTrackVersion song;
    private Object owner;
    private double startAt;
    private double nextAt;
    private double duration;
    private int nextStep;

    public float StudioGain { get; set; } = 1f;
    public int Playhead
    {
        get
        {
            double elapsed = AudioSettings.dspTime - startAt;
            return song == null || elapsed < 0 ? -1 : (int)(elapsed / duration) % 16;
        }
    }

    private void Awake()
    {
        AudioListener.volume = BedroomSettings.MasterGain;
        StudioGain = BedroomSettings.MusicGain;
        samples = new[] { kick, snare, melody };
        voices = new AudioSource[32];
        busyUntil = new double[voices.Length];
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i] = gameObject.AddComponent<AudioSource>();
            voices[i].playOnAwake = false;
            voices[i].spatialBlend = 0;
        }
    }

    public void Play(BedroomTrackVersion version, Object requester)
    {
        if (version == null || version.steps == null || version.steps.Length != 48)
            return;

        Stop();
        song = version;
        owner = requester;
        duration = 60.0 / Mathf.Clamp(version.bpm, 60, 190) / 4.0;
        startAt = AudioSettings.dspTime + 0.16;
        nextAt = startAt;
        nextStep = 0;
    }

    public void Claim(Object requester)
    {
        Stop();
        owner = requester;
    }

    public bool IsOwnedBy(Object requester) => owner == requester;

    public void StopFor(Object requester)
    {
        if (IsOwnedBy(requester))
            Stop();
    }

    public void Stop()
    {
        song = null;
        owner = null;
        if (voices == null)
            return;
        for (int i = 0; i < voices.Length; i++)
        {
            voices[i].Stop();
            busyUntil[i] = 0;
        }
    }

    public void Beat(double at)
    {
        Schedule(click, at, 0.35f);
    }

    public void Pad(int row)
    {
        if (row >= 0 && row < 2)
            Schedule(samples[row], AudioSettings.dspTime + 0.015, 0.4f);
    }

    private void Update()
    {
        if (song == null)
            return;

        double now = AudioSettings.dspTime;
        if (nextAt < now)
        {
            int skipped = Mathf.CeilToInt((float)((now - nextAt) / duration));
            nextAt += skipped * duration;
            nextStep = (nextStep + skipped) % 16;
        }

        while (nextAt < now + 0.12)
        {
            for (int row = 0; row < 3; row++)
            {
                bool muted = song.muted != null && song.muted.Length == 3 && song.muted[row];
                float volume = song.volumes != null && song.volumes.Length == 3
                    ? song.volumes[row] : 1f;
                if (!muted && song.steps[row * 16 + nextStep])
                    Schedule(samples[row], nextAt, volume * 0.3f * StudioGain);
            }
            nextAt += duration;
            nextStep = (nextStep + 1) % 16;
        }
    }

    private void Schedule(AudioClip clip, double at, float volume)
    {
        if (clip == null || at <= AudioSettings.dspTime)
            return;

        double now = AudioSettings.dspTime;
        for (int i = 0; i < voices.Length; i++)
        {
            if (busyUntil[i] > now)
                continue;
            voices[i].clip = clip;
            voices[i].volume = Mathf.Clamp01(volume);
            voices[i].PlayScheduled(at);
            busyUntil[i] = at + clip.length;
            return;
        }
    }
}