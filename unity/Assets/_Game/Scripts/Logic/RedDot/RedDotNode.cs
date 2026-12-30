using System;
using System.Collections.Generic;

namespace FPSDemo.Logic.RedDot
{
    /// <summary>
    /// 红点树节点：叶子数量可设置，父节点自动聚合子节点之和
    /// 纯逻辑：不碰 Unity API，可单测
    /// </summary>
    public class RedDotNode
    {
        public string Path { get; }                    // 完整路径 "Shop/Weapon/New"
        public RedDotNode Parent { get; }
        public List<RedDotNode> Children { get; } = new();

        public int Count { get; private set; }
        public bool IsShow => Count > 0;

        // 事件：数量变化时触发（参数：本节点）
        public event Action<RedDotNode> OnCountChanged;

        public RedDotNode(string path, RedDotNode parent = null)
        {
            Path = path;
            Parent = parent;
        }

        /// <summary>
        /// 底层：设置叶子数量（外部只对叶子调用）
        /// </summary>
        public void SetCount(int count)
        {
            if (count < 0) count = 0;
            if (Count == count) return;

            Count = count;
            OnCountChanged?.Invoke(this);
            Parent?.OnChildChanged();   // 向上通知父节点聚合
        }

        /// <summary>
        /// 父节点：子节点变化时重算自己 = 所有子节点之和
        /// </summary>
        private void OnChildChanged()
        {
            int sum = 0;
            foreach (RedDotNode child in Children) sum += child.Count;
            if (Count == sum) return;

            Count = sum;
            OnCountChanged?.Invoke(this);
            Parent?.OnChildChanged();   // 继续向上
        }
    }
}