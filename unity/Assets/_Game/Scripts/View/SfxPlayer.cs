using UnityEngine;

namespace FPSDemo.View
{
    /// <summary>
    /// 音效播放器：用对象池复用 AudioSource，避免 PlayClipAtPoint 每次 Instantiate/Destroy。
    /// </summary>
    public class SfxPlayer : MonoBehaviour
    {
        [SerializeField] private int m_poolSize = 6;
        private AudioSource[] m_sources;
        private int m_index;

        private void Awake()
        {
            m_sources = new AudioSource[m_poolSize];
            for (int i = 0; i < m_poolSize; i++)
            {
                var go = new GameObject($"sfx_{i:00}");
                go.transform.SetParent(transform, false);
                var src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.spatialBlend = 1f;                       // 1 = 完全 3D
                src.rolloffMode = AudioRolloffMode.Linear;
                src.minDistance = 2f;
                src.maxDistance = 40f;
                m_sources[i] = src;
            }
        }

        public void PlayAt(AudioClip clip, Vector3 position, float pitchJitter = 0.05f)
        {
            if (clip == null) return;

            var src = m_sources[m_index];
            m_index = (m_index + 1) % m_sources.Length;      // 轮转复用，永不新建

            src.transform.position = position;
            src.clip = clip;
            src.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);   // 连打不机械
            src.Play();
        }
    }
}