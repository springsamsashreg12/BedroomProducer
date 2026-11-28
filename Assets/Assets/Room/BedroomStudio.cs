using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BedroomStudio : MonoBehaviour
{
    public static readonly string[] ProjectIds = { "tutorial-1", "personal-1", "neon-1" };
    private static readonly string[] Owners = { "tutorial", "personal", "neon" };

    [SerializeField] private BedroomProgress progress;
    [SerializeField] private BedroomMusic music;
    [SerializeField] private TMP_Dropdown project;
    [SerializeField] private TMP_Dropdown genre;
    [SerializeField] private TMP_InputField title;
    [SerializeField] private TMP_Text status;
    [SerializeField] private TMP_Text tempoLabel;
    [SerializeField] private Slider tempo;
    [SerializeField] private RectTransform grid;
    [SerializeField] private Button stepButton;
    [SerializeField] private Slider[] volumes;
    [SerializeField] private Toggle[] mute;

    private readonly Image[] cells = new Image[48];
    private BedroomTrackVersion draft;
    private int lastPlayhead = -2;

    public static BedroomTrackVersion LoadDraft(BedroomProgress progress, int index)
    {
        return progress.GetDraft(ProjectIds[index]) ?? new BedroomTrackVersion
        {
            projectId = ProjectIds[index],
            owner = Owners[index],
            title = index == 0 ? "Учебный бит" : index == 1 ? "Мой сингл" : "Заказ NEON",
            genre = BetaGenre.LoFi,
            bpm = 82,
            steps = new bool[48],
            volumes = new[] { 1f, 1f, 1f },
            muted = new bool[3]
        };
    }

    private void Awake()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            int index = i;
            var button = Instantiate(stepButton, grid);
            cells[i] = button.image;
            button.onClick.AddListener(() => ToggleStep(index));
        }

        project.onValueChanged.AddListener(_ => ShowProject());
        genre.onValueChanged.AddListener(value =>
        {
            draft.genre = (BetaGenre)value;
            draft.bpm = draft.genre == BetaGenre.DrumAndBass ? 170 : 82;
            Save(null, true);
        });
        title.onEndEdit.AddListener(value =>
        {
            draft.title = value;
            Save(null, false);
        });
        tempo.onValueChanged.AddListener(value =>
        {
            draft.bpm = Mathf.RoundToInt(value);
            Save(null, true);
        });

        for (int i = 0; i < 3; i++)
        {
            int row = i;
            volumes[i].onValueChanged.AddListener(value =>
            {
                draft.volumes[row] = value;
                Save(BedroomMilestone.UsedMixer, false);
            });
            mute[i].onValueChanged.AddListener(value =>
            {
                draft.muted[row] = value;
                Save(BedroomMilestone.UsedMixer, false);
            });
        }
    }

    private void OnEnable()
    {
        progress.Changed += RefreshExternal;
        if (progress.IsReady) ShowProject();
    }

    private void Start()
    {
        if (draft == null) ShowProject();
    }

    private void OnDisable()
    {
        progress.Changed -= RefreshExternal;
        music.StopFor(this);
    }

    private void Update()
    {
        int head = music.IsOwnedBy(this) ? music.Playhead : -1;
        if (draft != null && head != lastPlayhead)
            DrawGrid(head);
    }

    public void Play() => music.Play(draft, this);
    public void Stop() => music.StopFor(this);

    public void Prepare()
    {
        if (draft == null || !progress.SaveDraft(draft))
        {
            status.text = "Сохранение недоступно.";
            return;
        }

        string id = progress.PrepareVersion(draft.projectId);
        status.text = id == null
            ? "Проверь доступность проекта в Браузере."
            : "Версия сохранена. Открой нужную вкладку Браузера.";
    }

    private void ShowProject()
    {
        music.StopFor(this);
        LoadIntoView();
        status.text = "";
    }

    private void RefreshExternal()
    {
        bool resume = music.IsOwnedBy(this);
        LoadIntoView();
        if (resume)
            Play();
    }

    private void LoadIntoView()
    {
        draft = LoadDraft(progress, project.value);
        genre.SetValueWithoutNotify((int)draft.genre);
        title.SetTextWithoutNotify(draft.title);
        tempo.SetValueWithoutNotify(draft.bpm);
        tempoLabel.text = draft.bpm + " BPM";
        for (int i = 0; i < 3; i++)
        {
            volumes[i].SetValueWithoutNotify(draft.volumes[i]);
            mute[i].SetIsOnWithoutNotify(draft.muted[i]);
        }
        DrawGrid(-1);
    }

    private void ToggleStep(int index)
    {
        draft.steps[index] = !draft.steps[index];
        Save(BedroomMilestone.PlacedFirstNote, false);
    }

    private void Save(BedroomMilestone? milestone, bool restart)
    {
        bool wasPlaying = music.IsOwnedBy(this);
        progress.Changed -= RefreshExternal;
        bool success;
        try
        {
            success = progress.SaveDraft(draft, milestone);
        }
        finally
        {
            progress.Changed += RefreshExternal;
        }
        if (!success)
        {
            LoadIntoView();
            if (wasPlaying)
                Play();
            status.text = "Не удалось сохранить правку.";
            return;
        }
        tempo.SetValueWithoutNotify(draft.bpm);
        tempoLabel.text = draft.bpm + " BPM";
        DrawGrid(wasPlaying ? music.Playhead : -1);
        if (restart && wasPlaying)
            Play();
    }

    private void DrawGrid(int head)
    {
        lastPlayhead = head;
        for (int i = 0; i < cells.Length; i++)
        {
            Color color = draft.steps[i] ? new Color(0.15f, 0.70f, 0.95f)
                : new Color(0.15f, 0.18f, 0.23f);
            cells[i].color = i % 16 == head ? Color.Lerp(color, Color.white, 0.4f) : color;
        }
    }
}