using UnityEngine;
using UnityEngine.UI;

public sealed class BedroomSettings : MonoBehaviour
{
    private const string Prefix = "Bedroom.Settings.";
    [SerializeField] private BedroomMusic music;
    [SerializeField] private Slider master;
    [SerializeField] private Slider studio;
    [SerializeField] private Toggle metronome;
    [SerializeField] private Toggle wide;

    public static bool VisualBeat => PlayerPrefs.GetInt(Prefix + "Visual", 1) == 1;
    public static bool WideWindow => PlayerPrefs.GetInt(Prefix + "Wide", 0) == 1;
    public static float MasterGain => PlayerPrefs.GetFloat(Prefix + "Master", 1f);
    public static float MusicGain => PlayerPrefs.GetFloat(Prefix + "Studio", 1f);

    private void Awake()
    {
        master.onValueChanged.AddListener(value =>
        {
            PlayerPrefs.SetFloat(Prefix + "Master", value);
            AudioListener.volume = value;
        });
        studio.onValueChanged.AddListener(value =>
        {
            PlayerPrefs.SetFloat(Prefix + "Studio", value);
            music.StudioGain = value;
        });
        metronome.onValueChanged.AddListener(value => PlayerPrefs.SetInt(Prefix + "Visual", value ? 1 : 0));
        wide.onValueChanged.AddListener(value => PlayerPrefs.SetInt(Prefix + "Wide", value ? 1 : 0));
    }

    private void OnEnable() => Refresh();
    private void OnDisable() => PlayerPrefs.Save();

    public void ResetValues()
    {
        PlayerPrefs.SetFloat(Prefix + "Master", 1f);
        PlayerPrefs.SetFloat(Prefix + "Studio", 1f);
        PlayerPrefs.SetInt(Prefix + "Visual", 1);
        PlayerPrefs.SetInt(Prefix + "Wide", 0);
        Refresh();
        PlayerPrefs.Save();
    }

    private void Refresh()
    {
        master.SetValueWithoutNotify(MasterGain);
        studio.SetValueWithoutNotify(MusicGain);
        metronome.SetIsOnWithoutNotify(VisualBeat);
        wide.SetIsOnWithoutNotify(WideWindow);
        AudioListener.volume = MasterGain;
        music.StudioGain = MusicGain;
    }
}