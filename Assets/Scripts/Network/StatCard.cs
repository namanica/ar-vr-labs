using TMPro;
using UnityEngine;

public class StatCard : MonoBehaviour
{
    [SerializeField] private TMP_Text valueText;
    [SerializeField] private TMP_Text captionText;

    public void Set(string value, string caption)
    {
        valueText.text = value;
        captionText.text = caption;
    }
}