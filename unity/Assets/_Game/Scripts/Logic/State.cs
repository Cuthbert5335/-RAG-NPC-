using FPSDemo.Input;
namespace FPSDemo.Logic
{
    public abstract class State
    {
        protected Entity entity;

        public State(Entity entity)
        {
            this.entity = entity;
        }

            public abstract void Enter();   // 没有 { }，只有方法签名
            public abstract void Step(InputCmd input, float deltaTime);
            public abstract void Exit();

    }
} 