using System;
namespace FPSDemo.Logic
{
    public class Health
    {
        public int maxHealth;
        public int currentHealth;
        // 事件：血量变化时触发（参数：当前血量）
        public event Action<int> OnHealthChanged;
        // 事件：死亡时触发
        public event Action OnDie;
        public bool isDead => currentHealth <= 0;

        public Health(int maxHealth)
        {
            this.maxHealth = maxHealth;
            currentHealth = maxHealth;
        }

        // 受到伤害（纯逻辑，不碰 Unity API）
        public virtual void TakeDamage(int damage)
        {
            if (isDead) return;

            currentHealth -= damage;
            if (currentHealth < 0) currentHealth = 0;

            // 通知外部血量变了
            OnHealthChanged?.Invoke(currentHealth);
            if (currentHealth <= 0)
            {
                Die();
            }
        }
        protected virtual void Die()
        {
            OnDie?.Invoke();
        }

        // 复活/回满血
        public virtual void Reset()
        {
            currentHealth = maxHealth;
            OnHealthChanged?.Invoke(currentHealth);
        }
        
    }
}