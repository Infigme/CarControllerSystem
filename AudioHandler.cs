using UnityEngine;

public class AudioHandler : MonoBehaviour
{
    [Range(0f, 1f)]public float masterVolume = 1f;
    public float sfx_volume = 0.25f;

    public void PlayAudio(AudioSource _source, AudioClip _clip, float _vol){
        _source.clip = _clip;
        _source.volume = _vol * masterVolume;
        _source.Play();
    }//play audio
}//class
