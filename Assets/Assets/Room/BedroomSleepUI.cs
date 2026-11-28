using TMPro;
using UnityEngine;

public sealed class BedroomSleepUI : MonoBehaviour
{
    [SerializeField] private BedroomProgress progress;
    [SerializeField] private GameObject roomButtons;
    [SerializeField] private GameObject sleepYes;
    [SerializeField] private GameObject sleepNo;
    [SerializeField] private GameObject betaEndPanel;
    [SerializeField] private TMP_Text summary;
    [SerializeField] private TMP_Text sleepMessage;

    private int confirmingDay;
    private bool confirming;

    private void Start()
    {
        SetConfirmationVisible(false);
        ShowBetaEndIfNeeded();
    }

    public void OpenConfirmation()
    {
        if (confirming || progress.BetaComplete)
            return;

        confirmingDay = progress.Day;
        confirming = true;
        sleepMessage.text = "";
        roomButtons.SetActive(false);
        SetConfirmationVisible(true);
    }

    public void CancelSleep()
    {
        if (!confirming)
            return;

        confirming = false;
        SetConfirmationVisible(false);
        roomButtons.SetActive(true);
    }

    public void ConfirmSleep()
    {
        if (!confirming)
            return;

        confirming = false;
        SetConfirmationVisible(false);

        if (!progress.TrySleep(confirmingDay))
        {
            sleepMessage.text = "День не изменился. Проверь Console или попробуй снова.";
            roomButtons.SetActive(!progress.BetaComplete);
            ShowBetaEndIfNeeded();
            return;
        }

        roomButtons.SetActive(!progress.BetaComplete);
        sleepMessage.text = progress.BetaComplete ? "" : $"День {progress.Day}";
        ShowBetaEndIfNeeded();
    }

    private void ShowBetaEndIfNeeded()
    {
        bool complete = progress.BetaComplete;
        betaEndPanel.SetActive(complete);
        if (!complete)
            return;

        roomButtons.SetActive(false);
        string neon = progress.NeonCompleted ? "трек принят"
            : progress.NeonChoice == NeonDecision.Decline ? "отказ"
            : "заказ не завершён";
        summary.text = $"День {progress.Day} • Деньги {progress.Money}\n"
            + $"Репутация {progress.Reputation} • Популярность {progress.Popularity}\n"
            + $"Прослушивания {progress.Plays} • Фанаты {progress.Fans}\nNEON: {neon}";
    }

    private void SetConfirmationVisible(bool visible)
    {
        sleepYes.SetActive(visible);
        sleepNo.SetActive(visible);
    }
}