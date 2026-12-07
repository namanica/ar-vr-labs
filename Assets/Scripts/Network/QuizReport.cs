using System;
using System.Collections.Generic;

[Serializable]
public class QuizAnswerReport
{
    public int step;
    public string question;
    public string selectedAnswer;
    public bool correct;
    public float timeSeconds;
}

[Serializable]
public class QuizReport
{
    public string sessionId;
    public string playerName;
    public string startedAt;
    public string finishedAt;
    public float durationSeconds;
    public int score;
    public int totalQuestions;
    public int mistakes;
    public List<QuizAnswerReport> answers = new List<QuizAnswerReport>();
}