using System.Collections.Generic;
using FMOD.Studio;
using FMODUnity;
using UnityEngine;

public class PlaylistManager : MonoBehaviour
{
    [SerializeField] private List<GameObject> playlist;
    [SerializeField] private MusicVisualizer musicVisualizer;
    
    
    private int currentTrackID = 0;

    private EventInstance _musicInstance;
    private bool _hasEnded;
    private bool _hasFade;

    private const string ParamTag = "CurrentMusicState";
    private const float FadeTagValue = 1f;
    private const float EndTagValue = 2f;
    
    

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

        FMOD.RESULT result = _musicInstance.getParameterByName(ParamTag, out float value, out float finalValue);

        if (result == FMOD.RESULT.OK && Mathf.Approximately(finalValue, EndTagValue))
        {
            Debug.Log("Music Ended");
            _hasEnded = true;
            StopPreviousTrack();
        }
        
        if (result == FMOD.RESULT.OK && Mathf.Approximately(finalValue, FadeTagValue) && !_hasFade)
        {
            Debug.Log("Music Fade");
            _hasFade = true;
            FadeTrack();
        }
    }

    private void ActivateTrack(int index)
    {
        currentTrackID = index;
        _hasEnded = false;
        _hasFade = false;
        _musicInstance.clearHandle();

        GameObject trackObj = playlist[currentTrackID];
        if (trackObj == null) return;

        TrackInfo trackInfo = trackObj.GetComponent<TrackInfo>();
        trackObj.SetActive(true);

        if (trackObj.TryGetComponent<StudioEventEmitter>(out var emitter))
        {
            if (!emitter.IsPlaying())
            {
                emitter.Play();
            }
            _musicInstance = emitter.EventInstance;

            if (trackInfo != null && musicVisualizer != null)
            {
                musicVisualizer.Show(trackInfo.TrackName, trackInfo.ArtistName, trackInfo.Cover);
            }
            else
            {
                Debug.Log("Track has no infos");
            }
        }
        else
        {
            Debug.LogWarning($"Aucun StudioEventEmitter trouvé sur {trackObj.name}");
        }
    }

    private void FadeTrack()
    {
        if (playlist.Count == 0) return;
        
        int nextIndex = (currentTrackID + 1) % playlist.Count;
        if (playlist[nextIndex] != null) ActivateTrack(nextIndex);
    }

    private void StopPreviousTrack()
    {
        if (playlist.Count == 0) return;
        
        if (playlist[currentTrackID-1] != null)
        {
            playlist[currentTrackID - 1].SetActive(false);
        }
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