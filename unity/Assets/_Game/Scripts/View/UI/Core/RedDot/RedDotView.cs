using UnityEngine;
using FPSDemo.Logic.RedDot;
using TMPro;

namespace FPSDemo.View.UI.Core
{
    /// <summary>
    /// 红点显示组件：挂在 UI 红点物体上
    /// 数量 > 0 显示，= 0 隐藏，可选显示数字
    /// </summary>
    public class RedDotView : MonoBehaviour
    {
        [SerializeField] private string m_path;              // 红点路径，如 "MainMenu/Settings"
        [SerializeField] private TMP_Text m_countText;       // 数量文本（可选，不填就不显示数字）

        private RedDotNode m_node;

        private void Start()
        {
            m_node = RedDotManager.Instance.EnsureNode(m_path);
            m_node.OnCountChanged += OnCountChanged;
            OnCountChanged(m_node);   // 初始化状态
        }

        private void OnCountChanged(RedDotNode node)
        {
            gameObject.SetActive(node.IsShow);              // 数量>0 → 显示，否则隐藏
            if (m_countText != null)
                m_countText.text = node.Count.ToString();   // 显示数字
        }

        private void OnDestroy()
        {
            if (m_node != null)
                m_node.OnCountChanged -= OnCountChanged;    // 退订防泄漏
        }
    }
}