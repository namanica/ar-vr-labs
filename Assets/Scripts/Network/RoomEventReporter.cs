using System;
using UnityEngine;

// Відправляє події кімнати на сервер, показує тост зі статусом і оновлює панель Room Stats.
public class RoomEventReporter : MonoBehaviour
{
    private const string DateFormat = "o";

    [SerializeField] private ApiClient api;
    [SerializeField] private RoomStatsService roomStats;
    [SerializeField] private ToastView toast;
    [SerializeField] private string eventsUrl = "http://localhost:8080/events";

    public void Report(RoomEventType type, string item, string message)
    {
        var roomEvent = new RoomEvent
        {
            type = type.ToApiName(),
            item = item,
            timestamp = DateTime.UtcNow.ToString(DateFormat)
        };

        toast.Show(NetworkState.Loading, message);
        api.PostJson(eventsUrl, JsonUtility.ToJson(roomEvent), response => OnEventSent(response, message));
    }

    private void OnEventSent(ApiResponse response, string message)
    {
        if (!response.success)
        {
            toast.Show(NetworkState.Error, $"Not saved: {response.error}");
            return;
        }

        toast.Show(NetworkState.Success, message);
        roomStats.Refresh();
    }
}
