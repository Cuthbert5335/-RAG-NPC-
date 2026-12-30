using System;
using FPSDemo.Logic;
using FPSDemo.View.UI.Core;
using FPSDemo.View.UI.Panels;
using FPSDemo.View.UI.Windows;
using UnityEngine;

namespace FPSDemo.View
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [SerializeField] private PlayerView m_player;   // 场景里拖入
        [SerializeField] private HUD m_hud;             // 场景里拖入（保留）

        private enum EGameState { MainMenu, Playing, Paused }
        private EGameState m_state;

        public static SettingsController Settings { get; private set; }

        public bool IsPlaying => m_state == EGameState.Playing;   // 供 PlayerView 判断

        private void Awake()
        {
            Instance = this;
            Settings = new SettingsController();
            m_hud.SetVisible(false);
        }

        private void Start()
        {
            m_player.OnPauseRequested += OnPauseRequested;   // 订阅暂停请求
            SetState(EGameState.MainMenu);
        }

        private void OnDestroy()
        {
            if (m_player != null)
                m_player.OnPauseRequested -= OnPauseRequested;   // 必退订
        }

        public void EnterGame()
        {
            SetState(EGameState.Playing);
        }

        public void BackToMainMenu()
        {
            SetState(EGameState.MainMenu);
        }

        // Esc 请求：暂停中 → 继续；游戏中 → 暂停；主菜单 → 忽略
        private void OnPauseRequested()
        {
            if (UIManager.Instance.IsTop<PausePanel>())
                SetState(EGameState.Playing);
            else if (m_state == EGameState.Playing)
                SetState(EGameState.Paused);
        }

        // 流程切换的唯一入口：面板 + timeScale + 光标 + PlayerView 状态一次改齐
        private void SetState(EGameState next)
        {
            if (m_state == next) return;
            m_state = next;
            m_player.IsPaused = next == EGameState.Paused;

            switch (next)
            {
                case EGameState.Playing:
                    UIManager.Instance.PopAll();
                    ApplyGlobals(timeScale: 1f, cursorLocked: true, hudVisible: true);
                    break;
                case EGameState.Paused:
                    UIManager.Instance.Push<PausePanel>();
                    ApplyGlobals(timeScale: 0f, cursorLocked: false, hudVisible: true);
                    break;
                case EGameState.MainMenu:
                    UIManager.Instance.PopAll();
                    UIManager.Instance.Push<MainMenuPanel>();
                    ApplyGlobals(timeScale: 1f, cursorLocked: false, hudVisible: false);
                    break;
            }
        }

        /// <summary>
        /// 底层方法：一次性改齐三个全局状态（时间缩放 / 光标 / HUD 显隐）
        /// </summary>
        private void ApplyGlobals(float timeScale, bool cursorLocked, bool hudVisible)
        {
            Time.timeScale = timeScale;
            SetCursorLocked(cursorLocked);
            m_hud.SetVisible(hudVisible);
        }

        private void SetCursorLocked(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
        public void ResumeGame()
        {
            SetState(EGameState.Playing);   // 走唯一入口，状态/timeScale/光标/面板一次改齐
        }

    }
}
