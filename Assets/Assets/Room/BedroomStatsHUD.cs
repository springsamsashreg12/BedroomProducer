using TMPro;
using UnityEngine;

public sealed class BedroomStatsHUD : MonoBehaviour
{
    [SerializeField] private BedroomProgress progress;
    [SerializeField] private TMP_Text day;
    [SerializeField] private TMP_Text energy;
    [SerializeField] private TMP_Text money;
    [SerializeField] private TMP_Text reputation;
    [SerializeField] private TMP_Text popularity;
    [SerializeField] private TMP_Text fans;
    [SerializeField] private TMP_Text plays;

    private void OnEnable()
    {
        if (progress == null)
            return;

        progress.Changed += Refresh;

        if (progress.IsReady)
            Refresh();
    }

    private void Start()
    {
        if (progress != null && progress.IsReady)
            Refresh();
    }

    private void OnDisable()
    {
        if (progress != null)
            progress.Changed -= Refresh;
    }

    private void Refresh()
    {
        SetValue(day, $"{progress.Day}/{progress.LastDay}");
        SetValue(energy, $"{progress.Energy}/100");
        SetValue(money, $"{progress.Money}");
        SetValue(reputation, $"{progress.Reputation}");
        SetValue(popularity, $"{progress.Popularity}");
        SetValue(fans, $"{progress.Fans}");
        SetValue(plays, $"{progress.Plays}");
    }

    private static void SetValue(TMP_Text label, string value)
    {
        if (label != null)
            label.text = value;
    }
}