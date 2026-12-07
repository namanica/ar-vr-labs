using UnityEngine;

public class QuizReportSender : MonoBehaviour
{
    [SerializeField] private ApiClient api;
    [SerializeField] private NetworkStatusView status;
    [SerializeField] private RoomStatsService roomStats;
    [SerializeField] private string reportsUrl = "http://localhost:8080/reports";

    public void HideStatus()
    {
        status.gameObject.SetActive(false);
    }

    public void Send(QuizReport report)
    {
        status.gameObject.SetActive(true);
        status.Show(NetworkState.Loading, "Sending report...");
        api.PostJson(reportsUrl, JsonUtility.ToJson(report), OnReportSent);
    }

    private void OnReportSent(ApiResponse response)
    {
        if (!response.success)
        {
            status.Show(NetworkState.Error, $"Report not sent: {response.error}");
            return;
        }

        status.Show(NetworkState.Success, "Report sent");
        roomStats.Refresh();
    }
}