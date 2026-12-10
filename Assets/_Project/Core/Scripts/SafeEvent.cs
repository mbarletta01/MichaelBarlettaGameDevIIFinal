using System;
using UnityEngine;

namespace GarlicGame.Combat
{
    /// <summary>
    /// Raise an event so one broken listener can't break the raiser or other listeners.
    ///     SafeEvent.Raise(Launched, this);              not   Launched?.Invoke();
    ///     SafeEvent.Raise(Damaged, amount, hit, this);  not   Damaged?.Invoke(amount, hit);
    /// Each listener runs on its own; errors are logged with stack trace. Use for every gameplay event.
    /// </summary>
    public static class SafeEvent
    {
        public static void Raise(Action handler, UnityEngine.Object raiser = null)
        {
            if (handler == null) return;
            foreach (Delegate listener in handler.GetInvocationList())
            {
                try { ((Action)listener)(); }
                catch (Exception e) { Report(e, listener, raiser); }
            }
        }

        public static void Raise<T>(Action<T> handler, T arg, UnityEngine.Object raiser = null)
        {
            if (handler == null) return;
            foreach (Delegate listener in handler.GetInvocationList())
            {
                try { ((Action<T>)listener)(arg); }
                catch (Exception e) { Report(e, listener, raiser); }
            }
        }

        public static void Raise<T1, T2>(Action<T1, T2> handler, T1 arg1, T2 arg2, UnityEngine.Object raiser = null)
        {
            if (handler == null) return;
            foreach (Delegate listener in handler.GetInvocationList())
            {
                try { ((Action<T1, T2>)listener)(arg1, arg2); }
                catch (Exception e) { Report(e, listener, raiser); }
            }
        }

        public static void Raise<T1, T2, T3>(Action<T1, T2, T3> handler, T1 arg1, T2 arg2, T3 arg3,
                                             UnityEngine.Object raiser = null)
        {
            if (handler == null) return;
            foreach (Delegate listener in handler.GetInvocationList())
            {
                try { ((Action<T1, T2, T3>)listener)(arg1, arg2, arg3); }
                catch (Exception e) { Report(e, listener, raiser); }
            }
        }

        // Console click selects the broken listener's object if possible, else the raiser.
        private static void Report(Exception e, Delegate listener, UnityEngine.Object raiser)
        {
            UnityEngine.Object context = listener.Target as UnityEngine.Object;
            if (context == null) context = raiser;
            string who = listener.Target != null ? listener.Target.GetType().Name : listener.Method.DeclaringType?.Name;
            Debug.LogError($"A listener ({who}.{listener.Method.Name}) failed; the game carried on without it. " +
                           "The error follows.", context);
            Debug.LogException(e, context);
        }
    }
}
