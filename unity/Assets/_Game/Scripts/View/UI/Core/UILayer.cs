using UnityEngine;
using UnityEngine.UI;

namespace FPSDemo.View.UI.Core
{
    /// <summary>
    /// UI 层级容器，挂在 Canvas 子节点上，管理一层面板
    /// </summary>
    [RequireComponent(typeof(Canvas), typeof(GraphicRaycaster))]
    public class UILayer : MonoBehaviour
    {
        [SerializeField] private UILayerType m_layerType;

        /// <summary>
        /// 这一层的类型
        /// </summary>
        public UILayerType LayerType => m_layerType;

        private void Awake()
        {
            // 双保险：开启独立排序，按层级设 sortingOrder
            // 不依赖 Hierarchy 兄弟顺序，避免顺序反了导致弹窗被盖住
            Canvas canvas = GetComponent<Canvas>();
            canvas.overrideSorting = true;
            canvas.sortingOrder = (int)m_layerType * 100;
        }
    }
}