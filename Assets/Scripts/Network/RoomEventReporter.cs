using System;
using UnityEngine;

// Відправляє події кімнати на сервер, показує тост зі статусом над предметом і оновлює панель Room Stats.
public class RoomEventReporter : MonoBehaviour
{
    private const string DateFormat = "o";

    [SerializeField] private ApiClient api;
    [SerializeField] private RoomStatsService roomStats;
    [SerializeField] private ToastView toast;
    [SerializeField] private string eventsUrl = "http://localhost:8080/events";

    public void Report(RoomEventType type, string item, string message, Transform source)
    {
        var roomEvent = new RoomEvent
        {
            type = type.ToApiName(),
            item = item,
            timestamp = DateTime.UtcNow.ToString(DateFormat)
        };

        toast.Show(NetworkState.Loading, message, source);
        api.PostJson(eventsUrl, JsonUtility.ToJson(roomEvent), response => OnEventSent(response, message, source));
    }

    private void OnEventSent(ApiResponse response, string message, Transform source)
    {
        if (!response.success)
        {
            toast.Show(NetworkState.Error, $"Not saved: {response.error}", source);
            return;
        }

        toast.Show(NetworkState.Success, message, source);
        roomStats.Refresh();
    }
}
