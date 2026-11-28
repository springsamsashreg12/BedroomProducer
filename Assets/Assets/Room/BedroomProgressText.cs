using TMPro;
using UnityEngine;

public sealed class BedroomProgressText : MonoBehaviour
{
    [SerializeField] private BedroomProgress progress;
    [SerializeField] private TMP_Text label;

    private void Start() => Refresh();

    private void OnEnable()
    {
        progress.Changed += Refresh;
        if (progress.IsReady)
            Refresh();
    }

    private void OnDisable() => progress.Changed -= Refresh;

    private void Refresh()
    {
        label.text = $"День {progress.Day}/{progress.LastDay}  •  Энергия {progress.Energy}/100\n"
            + $"Деньги {progress.Money}  •  Репутация {progress.Reputation}\n"
            + $"Популярность {progress.Popularity}  •  Фанаты {progress.Fans}"
            + $"  •  Прослушивания {progress.Plays}";
    }
}