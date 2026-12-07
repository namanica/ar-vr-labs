using UnityEngine;

// Дані платівки: назва треку і мелодія, яку грає грамофон.
public class VinylRecord : MonoBehaviour
{
    [SerializeField] private string title;
    [SerializeField] private AudioClip clip;

    public string Title => title;
    public AudioClip Clip => clip;
}
