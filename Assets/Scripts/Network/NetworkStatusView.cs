using TMPro;
using UnityEngine;
using UnityEngine.UI;

public enum NetworkState { Idle, Loading, Success, Error }

public class NetworkStatusView : MonoBehaviour
{
    private const float PulseSpeed = 2f;
    private const float MinPulseAlpha = 0.3f;

    [SerializeField] private Image indicator;
    [SerializeField] private TMP_Text label;
    [SerializeField] private Color idleColor = new Color(0.60f, 0.55f, 0.50f);
    [SerializeField] private Color loadingColor = new Color(0.878f, 0.659f, 0.282f);
    [SerializeField] private Color successColor = new Color(0.298f, 0.686f, 0.314f);
    [SerializeField] private Color errorColor = new Color(0.839f, 0.267f, 0.204f);

    public NetworkState State { get; private set; }

    public void Show(NetworkState state, string message)
    {
        State = state;
        label.text = message;
        indicator.color = GetColor(state);
    }

    private Color GetColor(NetworkState state)
    {
        return state switch
        {
            NetworkState.Loading => loadingColor,
            NetworkState.Success => successColor,
            NetworkState.Error => errorColor,
            _ => idleColor
        };
    }

    private void Update()
    {
        if (State != NetworkState.Loading) return;

        var color = loadingColor;
        color.a = Mathf.Lerp(MinPulseAlpha, 1f, Mathf.PingPong(Time.time * PulseSpeed, 1f));
        indicator.color = color;
    }
}