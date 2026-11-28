using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public sealed class BedroomRecorder : MonoBehaviour
{
    [SerializeField] private BedroomProgress progress;
    [SerializeField] private BedroomMusic music;
    [SerializeField] private TMP_Dropdown project;
    [SerializeField] private Toggle loud;
    [SerializeField] private TMP_Text status;

    private const int TakeCost = 1;

    private enum Phase { Idle, CountIn, Recording, Review }

    private Phase phase;
    private string targetId;
    private double begins;
    private double beat;
    private int nextClick;
    private readonly bool[] hits = new bool[4];
    private int misses;
    private int extras;

    public void Begin()
    {
        if (!isActiveAndEnabled || phase == Phase.CountIn || phase == Phase.Recording)
            return;

        var draft = BedroomStudio.LoadDraft(progress, project.value);
        targetId = draft.projectId;
        beat = 60.0 / draft.bpm;

        double countIn = AudioSettings.dspTime + 0.18;
        begins = countIn + 4 * beat;

        Array.Clear(hits, 0, hits.Length);
        misses = 0;
        extras = 0;
        nextClick = 1;

        phase = Phase.CountIn;
        project.interactable = false;
        music.Claim(this);

        for (int i = 0; i < 4; i++)
            music.Beat(countIn + i * beat);

        music.Beat(begins);
        status.text = "Отсчёт: 1–2–3–4";
    }

    private void Update()
    {
        double now = AudioSettings.dspTime;

        if ((phase == Phase.CountIn || phase == Phase.Recording) && !music.IsOwnedBy(this))
        {
            CancelTake();
            return;
        }

        if (phase == Phase.CountIn && now >= begins)
        {
            if (!progress.TryBeginTake(TakeCost, loud.isOn))
            {
                CancelTake();
                status.text = "Запись недоступна. Проверь энергию и режим «Громко».";
                return;
            }

            phase = Phase.Recording;
        }

        if (phase != Phase.Recording)
            return;

        while (nextClick < 4 && begins + nextClick * beat < now + 0.12)
        {
            music.Beat(begins + nextClick * beat);
            nextClick++;
        }

        int current = Mathf.Clamp((int)((now - begins) / beat), 0, 3);
        string pad = current % 2 == 0 ? "Бочка" : "Снейр";

        status.text = BedroomSettings.VisualBeat
            ? $"Доля {current + 1}/4 — жми «{pad}»"
            : "Идёт запись";

        if (now < begins + 4 * beat)
            return;

        phase = Phase.Review;
        music.StopFor(this);

        foreach (bool hit in hits)
        {
            if (!hit)
                misses++;
        }

        status.text = $"Совпадения: {4 - misses}/4. Лишних: {extras}.";
    }

    public void Kick() => Hit(0);
    public void Snare() => Hit(1);

    private void Hit(int row)
    {
        if (phase != Phase.Recording || !music.IsOwnedBy(this))
            return;

        music.Pad(row);

        double now = AudioSettings.dspTime;
        double best = beat * (BedroomSettings.WideWindow ? 0.75 : 0.65);
        int target = -1;

        for (int i = row; i < hits.Length; i += 2)
        {
            double error = Math.Abs(now - (begins + i * beat));

            if (hits[i] || error > best)
                continue;

            target = i;
            best = error;
        }

        if (target >= 0)
            hits[target] = true;
        else
            extras++;
    }

    public void KeepTake()
    {
        if (phase != Phase.Review)
            return;

        if (misses == 4)
        {
            status.text = "В дубле нет попаданий. Попробуй ещё раз.";
            return;
        }

        var draft = progress.GetDraft(targetId)
            ?? BedroomStudio.LoadDraft(progress, project.value);

        Array.Clear(draft.steps, 0, 32);

        for (int i = 0; i < hits.Length; i++)
        {
            if (hits[i])
                draft.steps[(i % 2) * 16 + i * 4] = true;
        }

        if (!progress.SaveDraft(draft, BedroomMilestone.KeptFirstTake))
        {
            status.text = "Не удалось сохранить дубль.";
            return;
        }

        CancelTake();
        status.text = "Дубль сохранён. Открой этот проект в Студии.";
    }

    public void CancelTake()
    {
        phase = Phase.Idle;
        music.StopFor(this);
        project.interactable = true;
        status.text = "Выбери проект и начни запись.";
    }

    private void OnDisable() => CancelTake();
}