using UnityEngine;
using FPSDemo.View.UI.Core;
using FPSDemo.View.UI.Panels;
using FPSDemo.Logic.RedDot;

namespace FPSDemo
{
    public class GameBootstrap : MonoBehaviour
    {
        private void Start()
        {
            // 游戏启动 → 打开主菜单
            UIManager.Instance.Push<MainMenuPanel>();
            RedDotManager.Instance.SetCount("MainMenu/Settings", 5);
        }
        
    }
}