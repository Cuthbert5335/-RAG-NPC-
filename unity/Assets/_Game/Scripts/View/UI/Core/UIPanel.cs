using FPSDemo.Logic.RedDot;
using UnityEngine;

namespace FPSDemo.View.UI.Core
{
    /// <summary>
    /// 所有 UI 面板的基类，定义统一的生命周期和层级声明
    /// </summary>
    public abstract class UIPanel : MonoBehaviour
    {
        /// <summary>
        /// 面板所属层级，编译期确定，由子类实现
        /// </summary>
        public abstract UILayerType Layer { get; }

        /// <summary>
        /// 红点路径占位，W5 后半补红点系统时使用
        /// 面板通过此路径注册红点节点，如 "Shop/Weapon/New"
        /// </summary>
        public virtual string RedDotPath => null;

        /// <summary>
        /// 面板进入（显示）
        /// </summary>
        public virtual void OnEnter()
        {
            gameObject.SetActive(true);
            // 打开面板 = 已读：清掉对应红点（RedDotPath 由子类声明）
            if (RedDotPath != null)
                RedDotManager.Instance.SetCount(RedDotPath, 0);
        }

        /// <summary>
        /// 面板暂停（被其他面板盖住）
        /// </summary>
        public virtual void OnPause()
        {
            gameObject.SetActive(false);
        }

        /// <summary>
        /// 面板恢复（盖住它的面板关闭了）
        /// </summary>
        public virtual void OnResume()
        {
            gameObject.SetActive(true);
        }

        /// <summary>
        /// 面板退出（关闭）
        /// </summary>
        public virtual void OnExit()
        {
            gameObject.SetActive(false);
        }
    }
}