using UnityEngine;

namespace FPSDemo.View
{
    /// <summary>
    /// 军械库门状态指示灯：锁定亮红、解锁亮绿。
    /// 主线实现 open_door 动作时调用 SetUnlocked(true) 即可切换。
    /// </summary>
    public class DoorStatusLight : MonoBehaviour
    {
        [SerializeField] private Renderer m_lampRenderer;
        [SerializeField] private Material m_lockedMaterial;
        [SerializeField] private Material m_unlockedMaterial;
        [SerializeField] private bool m_isUnlocked;

        public bool IsUnlocked => m_isUnlocked;

        private void Start() => Apply();

        public void SetUnlocked(bool unlocked)
        {
            m_isUnlocked = unlocked;
            Apply();
        }

        [ContextMenu("Toggle Unlocked")]
        private void ToggleInEditor() => SetUnlocked(!m_isUnlocked);

        private void Apply()
        {
            if (m_lampRenderer == null) return;
            var mat = m_isUnlocked ? m_unlockedMaterial : m_lockedMaterial;
            if (mat != null) m_lampRenderer.sharedMaterial = mat;
        }
    }
}
