using System;
using System.Collections.Generic;

namespace FPSDemo.Logic
{
    // 泛型对象池：T 是池里存的对象类型
    // where T : class 约束 T 必须是引用类型（类）
    public class ObjectPool<T> where T : class
    {
        private Stack<T> m_stack = new Stack<T>();  // 存空闲对象
        private Func<T> m_createFunc;               // 创建对象的委托

        public ObjectPool(Func<T> createFunc)
        {
            m_createFunc = createFunc;
        }

        // 取出：池里有就 Pop，没有就新建
        public T Get()
        {
            return m_stack.Count > 0 ? m_stack.Pop() : m_createFunc();
        }

        // 放回：Push 进池
        public void Release(T obj)
        {
            m_stack.Push(obj);
        }
    }
}