using System.Collections.Generic;

namespace FPSDemo.Logic.RedDot
{
    /// <summary>
    /// 红点管理器：路径接口，自动建树
    /// 用法：SetCount("Shop/Weapon/New", 3) → 自动建 Shop→Weapon→New 三层
    /// </summary>
    public class RedDotManager
    {
        public static RedDotManager Instance { get; } = new RedDotManager();
        private readonly Dictionary<string, RedDotNode> m_nodes = new();

        /// <summary>
        /// 确保路径存在（自动创建缺失的中间节点）
        /// </summary>
        public RedDotNode EnsureNode(string path)
        {
            if (m_nodes.TryGetValue(path, out RedDotNode existing))
                return existing;

            // 找到父路径，递归确保父节点存在
            int lastSlash = path.LastIndexOf('/');
            RedDotNode parent = lastSlash >= 0 ? EnsureNode(path.Substring(0, lastSlash)) : null;

            RedDotNode node = new RedDotNode(path, parent);
            parent?.Children.Add(node);
            m_nodes[path] = node;
            return node;
        }

        /// <summary>
        /// 设置叶子数量（高层接口）
        /// </summary>
        public void SetCount(string path, int count)
        {
            EnsureNode(path).SetCount(count);
        }

        public int GetCount(string path)
        {
            return m_nodes.TryGetValue(path, out RedDotNode node) ? node.Count : 0;
        }

        public bool IsShow(string path) => GetCount(path) > 0;
    }
}