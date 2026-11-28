using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

public enum BedroomMilestone
{
    OpenedPc = 1,
    PlacedFirstNote = 2,
    KeptFirstTake = 3,
    UsedMixer = 4,
    BoughtEquipment = 5,
    PublishedSingle = 6
}

public enum BetaOrder { Tutorial, Neon }
public enum NeonDecision { Undecided, Revise, KeepOriginal, Decline }
public enum BetaGenre { LoFi, DrumAndBass }

[Serializable]
public sealed class BedroomTrackVersion
{
    public string id;
    public BetaGenre genre;
    public int bpm;
    public string projectId;
    public string title;
    public string owner;
    public bool[] steps;
    public float[] volumes;
    public bool[] muted;
}

public sealed class BedroomProgress : MonoBehaviour
{
    [Serializable]
    private sealed class SaveData
    {
        public int schema = 1;
        public int day = 1;
        public bool betaComplete;
        public int energy = 100;
        public int money = 500;
        public int reputation;
        public int popularity;
        public int fans;
        public int plays;
        public int unpaidPlays;
        public int noise;
        public int warnings;
        public int blockedThroughDay;
        public string playerName = "";
        public string artistName = "";
        public List<int> milestones = new List<int>();
        public bool tutorialAccepted;
        public string tutorialSubmissionId;
        public bool neonAccepted;
        public string neonOriginalId;
        public NeonDecision neonDecision;
        public string neonSubmissionId;
        public string singleVersionId;
        public bool headphonesOwned;
        public List<BedroomTrackVersion> drafts = new List<BedroomTrackVersion>();
        public List<BedroomTrackVersion> versions = new List<BedroomTrackVersion>();
    }
    public void MarkPcOpened()
    {
        MarkDone(BedroomMilestone.OpenedPc);
    }

    [SerializeField, Min(1)] private int betaLastDay = 3;
    [SerializeField] private bool freshTestRun;
    private SaveData state;

    public event Action Changed;
    public bool IsReady => state != null;
    public int Day => state.day;
    public int LastDay => betaLastDay;
    public bool BetaComplete => state.betaComplete;
    public int Energy => state.energy;
    public int Money => state.money;
    public int Reputation => state.reputation;
    public int Popularity => state.popularity;
    public int Fans => state.fans;
    public int Plays => state.plays;
    public int Noise => state.noise;
    public int Warnings => state.warnings;
    public string PlayerName => state.playerName;
    public string ArtistName => state.artistName;
    public bool HasProfile => !string.IsNullOrEmpty(state.artistName);
    public bool HeadphonesOwned => state.headphonesOwned;
    public bool TutorialAccepted => state.tutorialAccepted;
    public bool TutorialCompleted => !string.IsNullOrEmpty(state.tutorialSubmissionId);
    public bool NeonAccepted => state.neonAccepted;
    public bool NeonCompleted => !string.IsNullOrEmpty(state.neonSubmissionId);
    public bool NeonChangedBrief => !string.IsNullOrEmpty(state.neonOriginalId);
    public NeonDecision NeonChoice => state.neonDecision;
    public string NeonOriginalVersionId => state.neonOriginalId;
    public string SingleVersionId => state.singleVersionId;
    public bool SinglePublished => !string.IsNullOrEmpty(state.singleVersionId);
    public string SavePath => Path.Combine(Application.persistentDataPath, "bedroom-beta.json");

    private void Awake()
    {
        state = freshTestRun ? new SaveData() : Load(SavePath) ?? Load(SavePath + ".bak") ?? new SaveData();
    }

    public bool HasDone(BedroomMilestone action) => state.milestones.Contains((int)action);

    public bool MarkDone(BedroomMilestone action)
    {
        return HasDone(action) || Commit(save => AddMilestone(save, action));
    }

    public bool SaveProfile(string playerName, string artistName)
    {
        string player = playerName?.Trim();
        string artist = artistName?.Trim();
        if (string.IsNullOrEmpty(player) || string.IsNullOrEmpty(artist))
            return false;
        return Commit(save =>
        {
            save.playerName = player;
            save.artistName = artist;
        });
    }

    public bool TryBeginTake(int cost, bool loud)
    {
        if (cost <= 0 || state.energy < cost || (loud && state.blockedThroughDay >= Day))
            return false;

        return Commit(save =>
        {
            save.energy -= cost;
            if (loud)
            {
                save.noise += 35;
                if (save.noise >= 100)
                {
                    save.noise = 0;
                    save.warnings++;
                    if (save.warnings >= 3)
                        save.blockedThroughDay = save.day + 1;
                }
            }
        });
    }

    public bool BuyHeadphones()
    {
        const int price = 450;
        if (Day < 2 || state.headphonesOwned || state.money < price)
            return false;
        return Commit(save =>
        {
            save.money -= price;
            save.headphonesOwned = true;
            AddMilestone(save, BedroomMilestone.BoughtEquipment);
        });
    }

    public BedroomTrackVersion GetVersion(string versionId)
    {
        var version = state.versions.Find(item => item.id == versionId);
        return version == null ? null
            : JsonUtility.FromJson<BedroomTrackVersion>(JsonUtility.ToJson(version));
    }

    public List<BedroomTrackVersion> GetVersions(string projectId)
    {
        var copies = new List<BedroomTrackVersion>();
        foreach (var version in state.versions)
        {
            if (version.projectId == projectId)
                copies.Add(JsonUtility.FromJson<BedroomTrackVersion>(JsonUtility.ToJson(version)));
        }
        return copies;
    }

    public BedroomTrackVersion GetDraft(string projectId)
    {
        var draft = state.drafts.Find(item => item.projectId == projectId);
        return draft == null ? null
            : JsonUtility.FromJson<BedroomTrackVersion>(JsonUtility.ToJson(draft));
    }

    public bool SaveDraft(BedroomTrackVersion draft, BedroomMilestone? action = null)
    {
        if (draft == null || !IsValidProject(draft.projectId, draft.owner)
            || draft.steps == null || draft.steps.Length != 48
            || draft.bpm < 60 || draft.bpm > 190)
            return false;

        var copy = JsonUtility.FromJson<BedroomTrackVersion>(JsonUtility.ToJson(draft));
        copy.id = "";
        return Commit(save =>
        {
            int index = save.drafts.FindIndex(item => item.projectId == copy.projectId);
            if (index < 0)
                save.drafts.Add(copy);
            else
                save.drafts[index] = copy;

            if (action.HasValue)
                AddMilestone(save, action.Value);
        });
    }

    public string PrepareVersion(string projectId)
    {
        var draft = GetDraft(projectId);
        if (draft == null)
            return null;
        return PrepareVersion(draft.projectId, draft.title, draft.owner, draft.genre,
            draft.bpm, draft.steps, draft.volumes, draft.muted);
    }

    private string PrepareVersion(string projectId, string title, string owner,
        BetaGenre genre, int bpm, bool[] steps, float[] volumes, bool[] muted)
    {
        if (!IsValidProject(projectId, owner) || steps == null || steps.Length != 48
            || bpm < 60 || bpm > 190)
            return null;

        bool canUseOwner = owner == "personal"
            || (owner == "tutorial" && TutorialAccepted && !TutorialCompleted && Day <= 2)
            || (owner == "neon" && NeonAccepted && !NeonCompleted && Day == 3
                && NeonChoice != NeonDecision.Decline);
        if (!canUseOwner)
            return null;

        var version = new BedroomTrackVersion
        {
            id = Guid.NewGuid().ToString("N"),
            projectId = projectId,
            title = string.IsNullOrWhiteSpace(title) ? "Без названия" : title.Trim(),
            owner = owner,
            genre = genre,
            bpm = bpm,
            steps = (bool[])steps.Clone(),
            volumes = volumes?.Length == 3 ? (float[])volumes.Clone() : new[] { 1f, 1f, 1f },
            muted = muted?.Length == 3 ? (bool[])muted.Clone() : new bool[3]
        };

        return Commit(save =>
        {
            save.versions.Add(version);
            if (owner == "neon" && string.IsNullOrEmpty(save.neonOriginalId)
                && Matches(version, BetaGenre.LoFi, 70, 90))
                save.neonOriginalId = version.id;
        }) ? version.id : null;
    }

    public bool PublishSingle(string versionId)
    {
        var version = GetVersion(versionId);
        if (Day < 2 || SinglePublished || !HasParts(version) || version.owner != "personal")
            return false;
        return Commit(save =>
        {
            save.singleVersionId = version.id;
            AddMilestone(save, BedroomMilestone.PublishedSingle);
        });
    }

    public bool AcceptOrder(BetaOrder order)
    {
        if (!HasProfile)
            return false;
        if (order == BetaOrder.Tutorial && Day <= 2 && !state.tutorialAccepted)
            return Commit(save => save.tutorialAccepted = true);
        if (order == BetaOrder.Neon && Day == 3 && !state.neonAccepted)
            return Commit(save => save.neonAccepted = true);
        return false;
    }

    public bool DecideNeon(NeonDecision decision)
    {
        if (!NeonChangedBrief || state.neonDecision != NeonDecision.Undecided
            || (decision != NeonDecision.Revise && decision != NeonDecision.KeepOriginal
                && decision != NeonDecision.Decline))
            return false;
        return Commit(save => save.neonDecision = decision);
    }

    public string SubmitOrder(BetaOrder order, string versionId)
    {
        if (BetaComplete)
            return "Бета завершена.";

        var version = GetVersion(versionId);
        if (order == BetaOrder.Tutorial)
        {
            if (!state.tutorialAccepted || TutorialCompleted || Day > 2)
                return "Учебный заказ недоступен для сдачи.";
            if (!Matches(version, BetaGenre.LoFi, 70, 90) || version.owner != "tutorial")
                return "Нужен Lo-fi, 70–90 BPM, ударные и мелодия.";

            return Commit(save =>
            {
                save.tutorialSubmissionId = version.id;
                save.money += 300;
                save.reputation += 5;
            }) ? "Сдано. +300 и +5 репутации." : "Ошибка сохранения.";
        }

        if (order != BetaOrder.Neon || Day != 3 || !NeonChangedBrief || NeonCompleted || version == null || version.owner != "neon")
            return "NEON пока не принимает версии.";

        if (state.neonDecision == NeonDecision.KeepOriginal
            && HasParts(version) && version.id == state.neonOriginalId)
        {
            return RewardNeon(version.id, 300, 3);
        }

        if (state.neonDecision == NeonDecision.Revise
            && Matches(version, BetaGenre.DrumAndBass, 160, 180))
        {
            return RewardNeon(version.id, 600, 8);
        }

        return "Проверь выбранный ответ NEON и версию трека.";
    }

    public bool TrySleep(int expectedDay)
    {
        if (BetaComplete || expectedDay != Day)
            return false;

        return Commit(save =>
        {
            if (!string.IsNullOrEmpty(save.singleVersionId))
            {
                int newPlays = 12 + save.fans / 5;
                save.plays += newPlays;
                save.fans += 2;
                save.popularity += 4;
                save.unpaidPlays += newPlays;
                save.money += save.unpaidPlays / 20;
                save.unpaidPlays %= 20;
            }

            save.energy = 100;
            save.noise = 0;
            if (save.day >= betaLastDay)
                save.betaComplete = true;
            else
                save.day++;

            if (save.blockedThroughDay > 0 && save.day > save.blockedThroughDay)
            {
                save.blockedThroughDay = 0;
                save.warnings = 0;
            }
        });
    }

    private string RewardNeon(string versionId, int money, int reputation)
    {
        return Commit(save =>
        {
            save.neonSubmissionId = versionId;
            save.money += money;
            save.reputation += reputation;
        }) ? $"NEON принял трек. +{money} и +{reputation} репутации." : "Ошибка сохранения.";
    }

    private static bool IsValidProject(string projectId, string owner)
    {
        return !string.IsNullOrWhiteSpace(projectId)
            && (owner == "tutorial" || owner == "personal" || owner == "neon");
    }

    private static bool HasParts(BedroomTrackVersion version)
    {
        if (version == null || version.steps == null || version.steps.Length != 48)
            return false;
        int drums = Array.FindIndex(version.steps, 0, 32, step => step);
        int melody = Array.FindIndex(version.steps, 32, 16, step => step);
        return drums >= 0 && melody >= 0;
    }

    private static bool Matches(BedroomTrackVersion version, BetaGenre genre, int min, int max)
    {
        return HasParts(version) && version.genre == genre
            && version.bpm >= min && version.bpm <= max;
    }

    private static void AddMilestone(SaveData save, BedroomMilestone action)
    {
        int id = (int)action;
        if (!save.milestones.Contains(id))
            save.milestones.Add(id);
    }

    private bool Commit(Action<SaveData> change)
    {
        if (BetaComplete)
            return false;

        var next = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(state));
        change(next);
        if (freshTestRun)
        {
            state = next;
            Changed?.Invoke();
            return true;
        }

        string temporary = SavePath + ".tmp";

        try
        {
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temporary, JsonUtility.ToJson(next, true));
            if (File.Exists(SavePath))
                File.Replace(temporary, SavePath, Load(SavePath) != null ? SavePath + ".bak" : null);
            else
                File.Move(temporary, SavePath);
        }
        catch (Exception error) when (error is IOException || error is UnauthorizedAccessException)
        {
            Debug.LogError($"Не удалось сохранить прогресс: {error.Message}");
            return false;
        }

        state = next;
        Changed?.Invoke();
        return true;
    }

    private static SaveData Load(string path)
    {
        if (!File.Exists(path))
            return null;
        try
        {
            var loaded = JsonUtility.FromJson<SaveData>(File.ReadAllText(path));
            return loaded != null && loaded.schema == 1 && loaded.day >= 1
                && loaded.energy >= 0 && loaded.energy <= 100
                && loaded.milestones != null && loaded.versions != null
                && loaded.drafts != null ? loaded : null;
        }
        catch (Exception error) when (error is IOException
            || error is UnauthorizedAccessException || error is ArgumentException)
        {
            Debug.LogWarning($"Не удалось прочитать прогресс: {error.Message}");
            return null;
        }
    }
}