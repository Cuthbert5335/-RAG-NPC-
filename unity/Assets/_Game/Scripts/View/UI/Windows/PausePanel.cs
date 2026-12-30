using UnityEngine;
using FPSDemo.View.UI.Core;
using FPSDemo.View.UI.Panels;

namespace FPSDemo.View.UI.Windows
{
    public class PausePanel : UIPanel
    {
        public override UILayerType Layer => UILayerType.Window;

        public override void OnEnter()
        {
            base.OnEnter();
           
        }

        public override void OnExit()
        {
            base.OnExit();
            
        }
        public void OnQuitClicked()
        {
            ConfirmDialog.Show("确定退出主菜单？", OnQuitConfirmed);
        }

        private void OnQuitConfirmed(bool ok)
        {
            if (ok)
                GameManager.Instance.BackToMainMenu();
        }


        public void OnResumeClicked() => GameManager.Instance.ResumeGame();   // 不再直接 Pop
        public void OnSettingsClicked() => UIManager.Instance.Push<SettingsWindow>();
    }
}