using System;
using System.Globalization;
using UnityEngine;

[Serializable]
public class MusicStats
{
    public int totalPlays;
    public string mostPlayed;
    public int mostPlayedCount;
}

[Serializable]
public class PickupStats
{
    public int pickups;
}

[Serializable]
public class TeaStats
{
    public int cupsDrunk;
}

[Serializable]
public class QuizStats
{
    public int completions;
    public int bestScore;
    public int bestScoreOf;
}

[Serializable]
public class RoomStats
{
    public float roomTemperature;
    public MusicStats music;
    public PickupStats books;
    public PickupStats guitar;
    public TeaStats tea;
    public QuizStats quiz;
}

public class RoomStatsService : MonoBehaviour
{
    private const string TimeFormat = "HH:mm:ss";
    private const string TemperatureFormat = "0.0";

    [SerializeField] private ApiClient api;
    [SerializeField] private NetworkStatusView status;
    [SerializeField] private string statsUrl = "http://localhost:8080/stats";
    [SerializeField] private float refreshIntervalSeconds = 10f;

    [Header("Cards")]
    [SerializeField] private StatCard musicCard;
    [SerializeField] private StatCard booksCard;
    [SerializeField] private StatCard guitarCard;
    [SerializeField] private StatCard teaCard;
    [SerializeField] private StatCard quizCard;
    [SerializeField] private StatCard roomCard;

    private bool isLoading;

    private void Start()
    {
        InvokeRepeating(nameof(Refresh), 0f, refreshIntervalSeconds);
    }

    public void Refresh()
    {
        if (isLoading) return;

        isLoading = true;
        status.Show(NetworkState.Loading, "Loading stats...");
        api.Get(statsUrl, OnStatsReceived);
    }

    private void OnStatsReceived(ApiResponse response)
    {
        isLoading = false;

        if (!response.success)
        {
            status.Show(NetworkState.Error, $"Server unavailable: {response.error}");
            return;
        }

        var stats = Parse(response.body);
        if (stats == null)
        {
            status.Show(NetworkState.Error, "Invalid data from server");
            return;
        }

        ShowStats(stats);
        status.Show(NetworkState.Success, $"Updated {DateTime.Now.ToString(TimeFormat)}");
    }

    private static RoomStats Parse(string json)
    {
        try
        {
            var stats = JsonUtility.FromJson<RoomStats>(json);
            return stats != null && stats.music != null && stats.quiz != null ? stats : null;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[RoomStatsService] Invalid JSON: {e.Message}");
            return null;
        }
    }

    private void ShowStats(RoomStats stats)
    {
        musicCard.Set(stats.music.totalPlays.ToString(), GetMusicCaption(stats.music));
        booksCard.Set(stats.books.pickups.ToString(), "times a book was read");
        guitarCard.Set(stats.guitar.pickups.ToString(), "times the guitar was played");
        teaCard.Set(stats.tea.cupsDrunk.ToString(), "cups of tea drunk");
        quizCard.Set(stats.quiz.completions.ToString(), GetQuizCaption(stats.quiz));
        roomCard.Set(FormatTemperature(stats.roomTemperature), "room temperature");
    }

    private static string GetMusicCaption(MusicStats music)
    {
        return string.IsNullOrEmpty(music.mostPlayed)
            ? "No records played yet"
            : $"Top: {music.mostPlayed} ({music.mostPlayedCount})";
    }

    private static string GetQuizCaption(QuizStats quiz)
    {
        return quiz.completions == 0
            ? "Not taken yet"
            : $"Best score: {quiz.bestScore}/{quiz.bestScoreOf}";
    }

    private static string FormatTemperature(float temperature)
    {
        return temperature.ToString(TemperatureFormat, CultureInfo.InvariantCulture) + "°C";
    }
}