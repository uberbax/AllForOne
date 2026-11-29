using System;
using UnityEngine;

public class PlaySound : MonoBehaviour
{
    public string soundName = "";
    [SerializeField, Range(0f, 1f)] private float volumeScale = 1f;
    private void OnEnable()
    {
        SoundManager.instance.PlayAny(soundName, 0, volumeScale);
    }
}
