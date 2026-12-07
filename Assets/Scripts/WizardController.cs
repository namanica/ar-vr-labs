using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Покроковий майстер-вікторина. Машина станів: Question -> Feedback -> (наступне питання) ... -> Result.
// Після завершення формує звіт (час, помилки, ідентифікатор сесії) і відправляє його на сервер.
public class WizardController : MonoBehaviour
{
    private enum State { Question, Feedback, Result }

    private const string PlayerNameKey = "PlayerName";
    private const string DateFormat = "o";

    [Serializable]
    public class Step
    {
        public string question;
        public string[] answers = new string[3];
        public int correctIndex;
    }

    [SerializeField] private TMP_Text stepText;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text feedbackText;
    [SerializeField] private Button[] answerButtons;   // 3 кнопки відповідей
    [SerializeField] private Button nextButton;
    [SerializeField] private QuizReportSender reportSender;

    // Питання можна редагувати прямо в Inspector.
    [SerializeField]
    private Step[] steps =
    {
        new Step { question = "How do you open or close this tablet?",
                   answers = new[] { "Press M or Menu", "Clap your hands", "Look at the ceiling" }, correctIndex = 0 },
        new Step { question = "How do you move around the room?",
                   answers = new[] { "Walk through walls", "Teleport with the thumbstick", "Press Reset" }, correctIndex = 1 },
        new Step { question = "Where should you put a vinyl disc?",
                   answers = new[] { "On the TV", "On the pouf", "On the gramophone" }, correctIndex = 2 },
        new Step { question = "What appears when you point at the guitar?",
                   answers = new[] { "An info card", "A new room", "Nothing" }, correctIndex = 0 },
    };

    private readonly List<QuizAnswerReport> answers = new List<QuizAnswerReport>();

    private State state;
    private int current;
    private int score;
    private string sessionId;
    private DateTime startedAt;
    private float questionStartTime;

    // Щоразу, коли майстер відкривається, починаємо спочатку.
    private void OnEnable()
    {
        Restart();
    }

    public void Restart()
    {
        current = 0;
        score = 0;
        sessionId = Guid.NewGuid().ToString();
        startedAt = DateTime.UtcNow;
        answers.Clear();

        if (reportSender != null)
            reportSender.HideStatus();

        ShowQuestion();
    }

    private void ShowQuestion()
    {
        state = State.Question;
        Step step = steps[current];

        stepText.text = "Step " + (current + 1) + " of " + steps.Length;
        questionText.text = step.question;
        feedbackText.text = "";

        for (int i = 0; i < answerButtons.Length; i++)
        {
            answerButtons[i].gameObject.SetActive(true);
            answerButtons[i].interactable = true;
            answerButtons[i].GetComponentInChildren<TMP_Text>().text = step.answers[i];
        }
        nextButton.gameObject.SetActive(false);
        questionStartTime = Time.time;
    }

    // Викликають кнопки відповідей з номером 0, 1 або 2.
    public void SelectAnswer(int index)
    {
        if (state != State.Question)
            return;

        state = State.Feedback;
        Step step = steps[current];
        bool correct = index == step.correctIndex;

        RecordAnswer(step, index, correct);

        if (correct)
        {
            score++;
            feedbackText.text = "Correct!";
        }
        else
        {
            feedbackText.text = "Not quite. Right answer: " + step.answers[step.correctIndex];
        }

        foreach (Button button in answerButtons)
            button.interactable = false;

        nextButton.gameObject.SetActive(true);
        nextButton.GetComponentInChildren<TMP_Text>().text = current + 1 < steps.Length ? "Next" : "Finish";
    }

    public void Next()
    {
        if (state == State.Result)
        {
            Restart();
            return;
        }
        if (state != State.Feedback)
            return;

        current++;
        if (current < steps.Length)
            ShowQuestion();
        else
            ShowResult();
    }

    private void RecordAnswer(Step step, int index, bool correct)
    {
        answers.Add(new QuizAnswerReport
        {
            step = current + 1,
            question = step.question,
            selectedAnswer = step.answers[index],
            correct = correct,
            timeSeconds = Time.time - questionStartTime
        });
    }

    private void ShowResult()
    {
        state = State.Result;
        string playerName = PlayerPrefs.GetString(PlayerNameKey, RoomSettings.DefaultName);

        stepText.text = "Result";
        questionText.text = playerName + ", your score: " + score + " of " + steps.Length;
        feedbackText.text = score == steps.Length ? "Perfect! You know this room." : "Press Restart to try again.";

        foreach (Button button in answerButtons)
            button.gameObject.SetActive(false);

        nextButton.GetComponentInChildren<TMP_Text>().text = "Restart";

        if (reportSender != null)
            reportSender.Send(BuildReport(playerName));
    }

    private QuizReport BuildReport(string playerName)
    {
        DateTime finishedAt = DateTime.UtcNow;

        return new QuizReport
        {
            sessionId = sessionId,
            playerName = playerName,
            startedAt = startedAt.ToString(DateFormat),
            finishedAt = finishedAt.ToString(DateFormat),
            durationSeconds = (float)(finishedAt - startedAt).TotalSeconds,
            score = score,
            totalQuestions = steps.Length,
            mistakes = steps.Length - score,
            answers = new List<QuizAnswerReport>(answers)
        };
    }
}