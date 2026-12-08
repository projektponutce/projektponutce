using UnityEngine;

public class EightBitAudioRelay : MonoBehaviour
{
    [HideInInspector]
    public MusicPlayer owner;

    private void OnAudioFilterRead(float[] data, int channels)
    {
        if (owner != null)
        {
            owner.ProcessEightBitAudioBuffer(data, channels);
        }
    }
}
