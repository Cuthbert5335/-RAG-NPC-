using UnityEditor;
using UnityEngine;
using FPSDemo.Logic.Config;

public static class LuaReloadMenu
{
    [MenuItem("Tools/Lua/Reload Weapons %#L")]   // % = Ctrl, # = Shift, L
    public static void Reload()
    {
        LuaConfigLoader.Reload(Application.dataPath + "/_Game/Lua");
    }
}