using FPSDemo.Logic;
using UnityEngine;

namespace FPSDemo.View
{
    public class Target : MonoBehaviour
    {
        [SerializeField] private int m_maxHealth = 100;  // 最大血量
        [SerializeField] private float m_respawnTime = 3f; // 复活时间（秒）

        private Health m_health;
        private Renderer m_renderer;
        private Color m_originalColor;  // 原始颜色，受击后恢复用

        private void Awake()
        {
            m_health = new Health(m_maxHealth);
            m_renderer = GetComponent<Renderer>();
            m_originalColor = m_renderer.material.color;

            // 订阅事件：血量变化 → 闪红
            m_health.OnHealthChanged += OnHealthChanged;
            // 订阅事件：死亡 → 消失+延迟复活
            m_health.OnDie += OnDie;
        }

        // 对外暴露：受到伤害（PlayerView 命中时调用）
        public void TakeDamage(int damage)
        {
            m_health.TakeDamage(damage);
        }

        // 受击表现：闪红
        private void OnHealthChanged(int currentHealth)
        {
            // 颜色从红渐变回原色，模拟受击闪白/闪红
            m_renderer.material.color = Color.Lerp(m_originalColor, Color.red, 0.5f);
            Invoke(nameof(ResetColor), 0.1f);  // 0.1 秒后恢复
        }

        private void ResetColor()
        {
            m_renderer.material.color = m_originalColor;
        }

        // 死亡表现：消失 + 延迟复活
        private void OnDie()
        {
            gameObject.SetActive(false);
            Invoke(nameof(Respawn), m_respawnTime);
        }

        // 复活：回满血 + 重新显示
        private void Respawn()
        {
            m_health.Reset();
            gameObject.SetActive(true);
        }
    }
}