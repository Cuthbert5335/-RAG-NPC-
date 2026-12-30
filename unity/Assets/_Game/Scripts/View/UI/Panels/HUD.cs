using FPSDemo.Logic;
using FPSDemo.View.UI.Core;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace FPSDemo.View
{
    public class HUD : UIPanel
    {
        public override UILayerType Layer => UILayerType.Panel;
        [SerializeField] private TMP_Text m_ammoText;  // 弹量显示文本
        private HUDController m_controller;
        public void SetVisible(bool visible) => gameObject.SetActive(visible);


        // 绑定 Controller：订阅它输出的事件
        public void BindController(HUDController controller)
        {
            m_controller = controller;
            m_controller.OnAmmoTextChanged += UpdateAmmoText;
            m_controller.Refresh();                              // 订阅后再刷新 → 显示立即生效
        }

        private void UpdateAmmoText(string text) => m_ammoText.text = text;

        private void OnDestroy()
        {
            m_controller?.Dispose();   // Controller 退订（防泄漏）
        }
    }
}