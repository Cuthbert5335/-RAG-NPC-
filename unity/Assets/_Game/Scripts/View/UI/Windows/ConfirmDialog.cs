using System;
using FPSDemo.View.UI.Core;
using UnityEngine;
using TMPro;

namespace FPSDemo.View.UI.Windows
{
    /// <summary>
    /// 通用确认弹窗：显示消息 + 确定/取消，通过回调返回结果
    /// 用法：ConfirmDialog.Show("确定退出？", (ok) => { if (ok) ... });
    /// </summary>
    public class ConfirmDialog : UIPanel
    {
        public override UILayerType Layer => UILayerType.Window;

        [SerializeField] private TMP_Text m_messageText;   // 消息文本
        [SerializeField] private TMP_Text m_confirmText;   // 确定按钮文字（可选）

        private Action<bool> m_callback;   // 结果回调：true=确定, false=取消

        /// <summary>
        /// 入口：弹确认框，回调带回结果
        /// </summary>
        public static void Show(string message, Action<bool> callback)
        {
            ConfirmDialog dialog = UIManager.Instance.Push<ConfirmDialog>();
            dialog.Setup(message, callback);
        }

        // 设置内容（Push 之后调用）
        private void Setup(string message, Action<bool> callback)
        {
            m_messageText.text = message;
            m_callback = callback;
        }

        // 确定按钮（Inspector 绑定）
        public void OnConfirmClicked()
        {
            Finish(true);
        }

        // 取消按钮（Inspector 绑定）
        public void OnCancelClicked()
        {
            Finish(false);
        }

        private void Finish(bool result)
        {
            UIManager.Instance.Pop();     // 关掉弹窗
            m_callback?.Invoke(result);   // 通知调用方结果
        }
    }
}