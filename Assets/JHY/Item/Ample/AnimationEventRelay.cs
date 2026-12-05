using UnityEngine;
using UnityEngine.Events;

public class AnimationEventRelay : MonoBehaviour
{
    public AudioSource audioSource;
    public AudioClip[] sounds;
    public UnityEvent onFinished;

    public void Finished()
    {
        onFinished?.Invoke();
    }

    public void PlaySound(int index)
    {
        if (sounds == null || index < 0 || index >= sounds.Length || sounds[index] == null) return;
        if (audioSource != null) audioSource.PlayOneShot(sounds[index]);
        else AudioSource.PlayClipAtPoint(sounds[index], transform.position);
    }
}
