using System.Collections.Generic;
using UnityEngine;

namespace FPSDemo.View.UI.Core
{
    /// <summary>
    /// UI 管理器：栈式面板管理 + 层级自动收集 + 动态加载
    /// </summary>
    public class UIManager : MonoBehaviour
    {
        // 单例
        public static UIManager Instance { get; private set; }

        // 层字典：类型 → 层容器
        private Dictionary<UILayerType, UILayer> m_layers;

        // 面板栈：栈顶是当前显示在最上面的面板
        private Stack<UIPanel> m_panelStack;

        // 面板缓存：面板名 → 已实例化的面板（避免重复加载）
        private Dictionary<string, UIPanel> m_panelCache;

        private void Awake()
        {
            // 单例初始化
            Instance = this;

            // 自动收集所有子节点上的 UILayer，不需要手填引用
            m_layers = new Dictionary<UILayerType, UILayer>();
            foreach (UILayer layer in GetComponentsInChildren<UILayer>(true))
            {
                m_layers[layer.LayerType] = layer;
            }

            m_panelStack = new Stack<UIPanel>();
            m_panelCache = new Dictionary<string, UIPanel>();
        }

        /// <summary>
        /// 打开面板（入栈），之前的面板自动暂停
        /// </summary>
        public T Push<T>() where T : UIPanel
        {
            string panelName = typeof(T).Name;

            // 1. 从缓存取或加载面板
            if (!m_panelCache.TryGetValue(panelName, out UIPanel panel))
            {
                panel = LoadPanelPrefab(panelName);
                if (panel == null) return null;   // 加载失败：已报错，Push 直接返回
                m_panelCache[panelName] = panel;
            }
            // 兜底：面板已在栈中 → 拒绝重复入栈（防双击/误调堆死栈）
            if (m_panelStack.Contains(panel))
            {
                Debug.LogWarning($"[UIManager] {panelName} 已在栈中，忽略重复 Push");
                return panel as T;
            }
            // 2. 之前的栈顶面板暂停（如果有）
            if (m_panelStack.Count > 0)
            {
                m_panelStack.Peek().OnPause();
            }

            // 3. 放到对应层容器下
            UILayer layer = m_layers[panel.Layer];
            panel.transform.SetParent(layer.transform, false);

            // 4. 新面板进入
            panel.OnEnter();

            // 5. 入栈
            m_panelStack.Push(panel);

            return panel as T;
        }
        public bool IsTop<T>() where T : UIPanel
        {
            return m_panelStack.Count > 0 && m_panelStack.Peek() is T;
        }

        /// <summary>
        /// 关闭当前面板（出栈），下面的面板自动恢复
        /// </summary>
        public void Pop()
        {
            if (m_panelStack.Count == 0) return;

            // 1. 当前栈顶面板退出
            UIPanel current = m_panelStack.Pop();
            current.OnExit();

            // 2. 新的栈顶面板恢复（如果有）
            if (m_panelStack.Count > 0)
            {
                m_panelStack.Peek().OnResume();
            }
        }
        /// <summary>
        /// 清空所有面板（逐个 OnExit）
        /// </summary>
        public void PopAll()
        {
            while (m_panelStack.Count > 0)
                m_panelStack.Pop().OnExit();
        }

        /// <summary>
        /// 加载面板预制体（Resources 路径唯一入口，W9 迁 Addressables 只改这一处）
        /// </summary>
        private UIPanel LoadPanelPrefab(string panelName)
        {
            GameObject prefab = Resources.Load<GameObject>($"UI/{panelName}");
            GameObject instance = Instantiate(prefab);
            instance.name = panelName;
            return instance.GetComponent<UIPanel>();
        }
    }
}
