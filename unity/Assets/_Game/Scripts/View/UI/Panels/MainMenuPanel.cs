using UnityEngine;
using FPSDemo.View.UI.Core;
using FPSDemo.View.UI.Windows;   


namespace FPSDemo.View.UI.Panels
{
    public class MainMenuPanel : UIPanel
    {
        public override UILayerType Layer => UILayerType.Panel;

        protected  void Awake() // 或 Awake，随便选一个生命周期验证
        {
            Debug.Log("[MainMenu] OnEnter 被调用");
        }
        

        // 临时测试按钮回调用
        public void OnStartClicked()
        {
            // 原来是 UIManager.Instance.Pop()
            GameManager.Instance.EnterGame();
            
        }
        public void OnSettingsClicked()
        {
            UIManager.Instance.Push<SettingsWindow>();
        }


    }
}