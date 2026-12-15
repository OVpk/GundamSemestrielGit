using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class AudioManager : MonoBehaviour
{
    [SerializeField] private List<GameObject> playlist;
    private int currentTrackID = 0;

    private EventInstance _musicInstance;
    private bool _hasEnded;

    private const string PARAM_NAME = "CurrentMusicState";
    private const float END_VALUE = 1f;

    private void Start()
    {
        if (playlist == null || playlist.Count == 0)
            return;

        Shuffle(playlist);
        ActivateTrack(0);
    }

    private void Update()
    {
        if (!_musicInstance.isValid() || _hasEnded)
            return;

        FMOD.RESULT result = _musicInstance.getParameterByName(PARAM_NAME, out float value, out float finalValue);

        if (result == FMOD.RESULT.OK && Mathf.Approximately(finalValue, END_VALUE))
        {
            Debug.Log("Music State Changed");
            _hasEnded = true;
            PlayNextTrack();
        }
    }

    private void ActivateTrack(int index)
    {
        currentTrackID = index;
        _hasEnded = false;
        _musicInstance.clearHandle();

        GameObject trackObj = playlist[currentTrackID];
        if (trackObj == null) return;

        trackObj.SetActive(true);

        if (trackObj.TryGetComponent<StudioEventEmitter>(out var emitter))
        {
            if (!emitter.IsPlaying())
            {
                emitter.Play();
            }
            _musicInstance = emitter.EventInstance;
        }
        else
        {
            Debug.LogWarning($"Aucun StudioEventEmitter trouvé sur {trackObj.name}");
        }
    }

    private void PlayNextTrack()
    {
        if (playlist.Count == 0) return;

        if (playlist[currentTrackID] != null)
        {
            playlist[currentTrackID].SetActive(false);
        }

        int nextIndex = (currentTrackID + 1) % playlist.Count;
        ActivateTrack(nextIndex);
    }

    public void Shuffle<T>(List<T> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Random.Range(0, i + 1);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }
}