using System.Collections.Generic;
using TMPro;
using UnityEngine;

public sealed class BedroomBrowser : MonoBehaviour
{
    [SerializeField] private BedroomProgress progress;
    [SerializeField] private BedroomMusic music;
    [SerializeField] private TMP_InputField playerName;
    [SerializeField] private TMP_InputField artistName;
    [SerializeField] private TMP_Dropdown order;
    [SerializeField] private TMP_Dropdown orderVersion;
    [SerializeField] private TMP_Dropdown singleVersion;
    [SerializeField] private TMP_Text brief;
    [SerializeField] private TMP_Text inbox;
    [SerializeField] private TMP_Text equipment;
    [SerializeField] private TMP_Text audience;
    [SerializeField] private TMP_Text status;

    private List<BedroomTrackVersion> orderVersions = new List<BedroomTrackVersion>();
    private List<BedroomTrackVersion> singleVersions = new List<BedroomTrackVersion>();
    private BetaOrder SelectedOrder => order.value == 0 ? BetaOrder.Tutorial : BetaOrder.Neon;

    private void Awake() => order.onValueChanged.AddListener(_ => Refresh());

    private void OnEnable()
    {
        progress.Changed += Refresh;
        if (progress.IsReady) RefreshView();
    }

    private void Start() => RefreshView();

    private void RefreshView()
    {
        Refresh();
        playerName.SetTextWithoutNotify(progress.PlayerName);
        artistName.SetTextWithoutNotify(progress.ArtistName);
    }

    private void OnDisable()
    {
        progress.Changed -= Refresh;
        music.StopFor(this);
    }

    public void SaveProfile()
    {
        status.text = progress.SaveProfile(playerName.text, artistName.text)
            ? "Профиль сохранён." : "Заполни имя и ник. При ошибке проверь Console.";
    }

    public void Accept()
    {
        status.text = progress.AcceptOrder(SelectedOrder)
            ? "Заказ взят. Выбери соответствующий проект в Студии."
            : "Проверь день, профиль и статус заказа.";
    }

    public void Submit()
    {
        string id = VersionId(orderVersions, orderVersion);
        status.text = id == null ? "Сначала подготовь версию в Студии."
            : progress.SubmitOrder(SelectedOrder, id);
    }

    public void Revise() => Choose(NeonDecision.Revise);

    public void KeepOriginal()
    {
        if (SelectedOrder != BetaOrder.Neon)
            return;
        if (progress.NeonChoice == NeonDecision.Undecided)
            Choose(NeonDecision.KeepOriginal);
        if (progress.NeonChoice == NeonDecision.KeepOriginal)
            status.text = progress.SubmitOrder(BetaOrder.Neon, progress.NeonOriginalVersionId);
    }

    public void Decline() => Choose(NeonDecision.Decline);

    public void Buy()
    {
        status.text = progress.BuyHeadphones()
            ? "Наушники куплены." : "Проверь день, баланс и статус покупки.";
    }

    public void Publish()
    {
        status.text = progress.PublishSingle(VersionId(singleVersions, singleVersion))
            ? "Сингл опубликован. Статистика обновится после сна."
            : "Проверь день и наличие личной версии с ударными и мелодией.";
    }

    public void PlayOrder() => music.Play(progress.GetVersion(VersionId(orderVersions, orderVersion)), this);

    public void PlaySingle()
    {
        string id = progress.SinglePublished ? progress.SingleVersionId
            : VersionId(singleVersions, singleVersion);
        music.Play(progress.GetVersion(id), this);
    }

    private void Choose(NeonDecision choice)
    {
        if (SelectedOrder != BetaOrder.Neon)
            return;
        status.text = progress.DecideNeon(choice)
            ? "Ответ сохранён." : "Проверь, пришло ли сообщение NEON о смене брифа.";
    }

    private void Refresh()
    {
        string orderId = VersionId(orderVersions, orderVersion);
        string singleId = VersionId(singleVersions, singleVersion);
        int index = SelectedOrder == BetaOrder.Tutorial ? 0 : 2;
        orderVersions = progress.GetVersions(BedroomStudio.ProjectIds[index]);
        singleVersions = progress.GetVersions(BedroomStudio.ProjectIds[1]);
        Fill(orderVersion, orderVersions, orderId);
        Fill(singleVersion, singleVersions, singleId);

        if (SelectedOrder == BetaOrder.Tutorial)
        {
            brief.text = progress.TutorialCompleted ? "Учебный заказ сдан."
                : progress.Day > 2 ? "Срок учебного заказа вышел."
                : "Учебный Lo-fi: 70–90 BPM, ударные и мелодия, срок — день 2. "
                    + (progress.TutorialAccepted ? "В работе." : "Доступен.");
        }
        else
        {
            brief.text = progress.NeonCompleted ? "NEON принял трек."
                : progress.NeonChoice == NeonDecision.Decline ? "Заказ NEON отклонён."
                : progress.Day < 3 ? "NEON появится на дне 3."
                : progress.NeonChangedBrief ? "Новый бриф: Drum and Bass, 160–180 BPM. "
                    + (progress.NeonChoice == NeonDecision.Revise
                        ? "Подготовь новую версию." : "Выбери ответ ниже.")
                : "NEON: подготовь версию Lo-fi, 70–90 BPM, с ударными и мелодией.";
        }

        inbox.text = "Бабушка: удачи с твоей музыкой!"
            + (progress.NeonChangedBrief ? "\nNEON: планы поменялись. Теперь нужен Drum and Bass." : "");
        equipment.text = progress.HeadphonesOwned ? "Наушники установлены." : "Наушники — 450, с дня 2.";
        audience.text = $"Прослушивания {progress.Plays} • Фанаты {progress.Fans} • Популярность {progress.Popularity}";
    }

    private static string VersionId(List<BedroomTrackVersion> versions, TMP_Dropdown dropdown)
    {
        int index = dropdown.value;
        return index < versions.Count ? versions[index].id : null;
    }

    private static void Fill(TMP_Dropdown dropdown, List<BedroomTrackVersion> versions, string previousId)
    {
        dropdown.ClearOptions();
        if (versions.Count == 0)
        {
            dropdown.AddOptions(new List<string> { "Нет готовых версий" });
            dropdown.interactable = false;
            return;
        }
        var names = new List<string>();
        foreach (var version in versions)
            names.Add($"{version.title} • {version.genre} • {version.bpm} BPM");

        dropdown.AddOptions(names);
        int index = versions.FindIndex(version => version.id == previousId);
        dropdown.SetValueWithoutNotify(index >= 0 ? index : versions.Count - 1);
        dropdown.RefreshShownValue();
        dropdown.interactable = true;
    }
}