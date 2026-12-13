using System;
using System.Collections.Generic;

namespace GardenFight.Core
{
    /// <summary>
    /// Bus d'événements typés (structs). Une instance par partie : pas de singleton global.
    /// Ne pas s'abonner/désabonner pendant une publication du même type.
    /// </summary>
    public sealed class EventHub
    {
        private readonly Dictionary<Type, object> _handlers = new Dictionary<Type, object>();

        public void Subscribe<T>(Action<T> handler)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list))
            {
                list = new List<Action<T>>();
                _handlers[typeof(T)] = list;
            }
            ((List<Action<T>>)list).Add(handler);
        }

        public void Unsubscribe<T>(Action<T> handler)
        {
            if (_handlers.TryGetValue(typeof(T), out var list)) ((List<Action<T>>)list).Remove(handler);
        }

        public void Publish<T>(T evt)
        {
            if (!_handlers.TryGetValue(typeof(T), out var list)) return;
            var handlers = (List<Action<T>>)list;
            for (int i = 0; i < handlers.Count; i++) handlers[i](evt);
        }
    }
}
