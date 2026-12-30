namespace FPSDemo.View.UI.Core
{
    public enum UILayerType
    {
        Background,   // 背景层：最底层，背景图
        Panel,        // 面板层：常驻/全屏界面（主菜单、HUD、暂停）
        Window,       // 窗口层：模态弹窗（设置、确认框）
        Top           // 最顶层：Toast、加载圈、系统提示
    }
}