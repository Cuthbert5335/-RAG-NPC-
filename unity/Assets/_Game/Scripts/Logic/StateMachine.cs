using System.Collections.Generic;
using FPSDemo.Input;

namespace FPSDemo.Logic
{
    public class StateMachine
    {
        private Dictionary<System.Type,State> m_states = new Dictionary<System.Type,State>();
        private State m_state;
        public void AddState(State state)
        {
            m_states[state.GetType()] = state;
        }

        public void Change<T>() where T : State
        {
            if ( m_state is T) return;

            // 2. 旧状态 Exit（如果有旧状态的话）
            m_state?.Exit();

            // 3. 从字典里找新状态
            m_state = m_states[typeof(T)];

            // 4. 新状态 Enter
            m_state.Enter();
        }
        public void Step(InputCmd input, float deltaTime)
        {
            // 如果有当前状态，就调它的 Step
            m_state?.Step(input, deltaTime);
        }
    }
}