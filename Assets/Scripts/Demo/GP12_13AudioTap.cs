using System.Collections.Generic;
using UnityEngine;

namespace RollaBallAfter.Demo
{
    /// <summary>
    /// AudioListener（Main Camera 等）に一時アタッチし、Unity の出力ミキシング音声を
    /// スレッドセーフにキャプチャして MediaEncoder へ供給するタップコンポーネント。
    /// </summary>
    public class GP12_13AudioTap : MonoBehaviour
    {
        private readonly object bufferLock = new object();
        private readonly List<float> sampleBuffer = new List<float>(32768);

        public int DetectedChannels { get; private set; } = 2;

        private void OnAudioFilterRead(float[] data, int channels)
        {
            if (data == null || data.Length == 0) return;

            DetectedChannels = channels;
            lock (bufferLock)
            {
                for (int i = 0; i < data.Length; i++)
                {
                    sampleBuffer.Add(data[i]);
                }
            }
        }

        public float[] DrainSamples()
        {
            lock (bufferLock)
            {
                if (sampleBuffer.Count == 0)
                {
                    return System.Array.Empty<float>();
                }
                float[] result = sampleBuffer.ToArray();
                sampleBuffer.Clear();
                return result;
            }
        }
    }
}
