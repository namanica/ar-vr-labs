using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;

public struct ApiResponse
{
    public bool success;
    public long statusCode;
    public string body;
    public string error;
}

public class ApiClient : MonoBehaviour
{
    [SerializeField] private int timeoutSeconds = 10;

    public void Get(string url, Action<ApiResponse> onDone)
    {
        StartCoroutine(Send(UnityWebRequest.Get(url), onDone));
    }

    public void PostJson(string url, string json, Action<ApiResponse> onDone)
    {
        StartCoroutine(Send(UnityWebRequest.Post(url, json, "application/json"), onDone));
    }

    private IEnumerator Send(UnityWebRequest request, Action<ApiResponse> onDone)
    {
        using (request)
        {
            request.timeout = timeoutSeconds;
            request.SetRequestHeader("Accept", "application/json");

            yield return request.SendWebRequest();

            var response = new ApiResponse
            {
                success = request.result == UnityWebRequest.Result.Success,
                statusCode = request.responseCode,
                body = request.downloadHandler != null ? request.downloadHandler.text : null,
                error = request.error
            };

            if (response.success)
                Debug.Log($"[ApiClient] {request.method} {request.url} -> {response.statusCode}");
            else
                Debug.LogWarning($"[ApiClient] {request.method} {request.url} failed: {response.error} ({response.statusCode})");

            onDone?.Invoke(response);
        }
    }
}