using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.ResourceManagement.AsyncOperations;

namespace CatCard.UI
{
    // Registrations are permanent for the session. Instances live from Create to Close.
    public sealed class UIManager : MonoBehaviour
    {
        [SerializeField] private RectTransform bottom, common, pop, top;
        [SerializeField] private Transform inactiveParent;

        private sealed class Window
        {
            public AsyncOperationHandle<GameObject> Handle;
            public Task<UIBase> Creation;
            public UIBase View;
            public bool Closed;
            public int Intent;
        }

        private readonly Dictionary<Type, string> addresses = new Dictionary<Type, string>();
        private readonly Dictionary<Type, Window> windows = new Dictionary<Type, Window>();
        private bool disposed;

        public RectTransform GetLayer(UILayer layer)
        {
            switch (layer)
            {
                case UILayer.Bottom: return bottom;
                case UILayer.Common: return common;
                case UILayer.Pop: return pop;
                case UILayer.Top: return top;
                default: throw new ArgumentOutOfRangeException(nameof(layer));
            }
        }

        public void Register<T>(string address) where T : UIBase
        {
            if (string.IsNullOrWhiteSpace(address)) throw new ArgumentException(nameof(address));
            if (addresses.TryGetValue(typeof(T), out var existing) && existing != address)
                throw new InvalidOperationException($"UI {typeof(T).Name} is already registered at {existing}");
            addresses[typeof(T)] = address;
        }

        private Window GetWindow(Type type)
        {
            if (disposed) throw new ObjectDisposedException(nameof(UIManager));
            if (windows.TryGetValue(type, out var existing)) return existing;
            if (!addresses.TryGetValue(type, out var key))
                throw new InvalidOperationException($"Unregistered UI: {type.Name}");
            var slot = new Window();
            windows.Add(type, slot);
            slot.Creation = InstantiateView(type, key, slot);
            return slot;
        }

        private async Task<UIBase> InstantiateView(Type type, string key, Window slot)
        {
            try
            {
                // An inactive staging parent prevents OnEnable before placement and binding.
                slot.Handle = Addressables.InstantiateAsync(key, inactiveParent, false, false);
                while (!slot.Handle.IsDone) await Task.Yield();
                if (slot.Handle.Status != AsyncOperationStatus.Succeeded)
                    throw new InvalidOperationException($"Unable to load {key}", slot.Handle.OperationException);
                if (slot.Closed) return null;
                var view = slot.Handle.Result.GetComponent<UIBase>();
                if (view == null || view.GetType() != type)
                    throw new InvalidOperationException($"Expected {type.Name} on the root of {key}");
                slot.View = view;
                view.Initialize(this);
                return view;
            }
            catch
            {
                if (!slot.Closed) windows.Remove(type);
                slot.Closed = true;
                throw;
            }
            finally
            {
                if (slot.Closed) Release(slot);
            }
        }

        public async Task<T> CreateAsync<T>() where T : UIBase
        {
            var slot = GetWindow(typeof(T));
            var view = await slot.Creation;
            return slot.Closed ? null : (T)view;
        }

        public async Task<T> OpenAsync<T>(object data = null) where T : UIBase
        {
            var slot = GetWindow(typeof(T));
            int intent = ++slot.Intent;
            var view = await slot.Creation;
            if (slot.Closed || !view) return null;
            // A subsequent open or hide takes priority while the AA operation is pending.
            if (intent == slot.Intent) view.Show(data);
            return (T)view;
        }

        public T Find<T>() where T : UIBase =>
            windows.TryGetValue(typeof(T), out var slot) ? slot.View as T : null;

        public bool IsOpen<T>() where T : UIBase => Find<T>() is T view && view.IsOpen;
        public bool Hide<T>() where T : UIBase => Hide(typeof(T));
        public bool Close<T>() where T : UIBase => Close(typeof(T));

        internal bool Hide(Type type)
        {
            if (!windows.TryGetValue(type, out var slot)) return false;
            slot.Intent++;
            if (slot.View) slot.View.Conceal();
            return true;
        }

        internal bool Close(Type type)
        {
            if (!windows.TryGetValue(type, out var slot)) return false;
            windows.Remove(type);
            slot.Closed = true;
            // If still loading, InstantiateView releases its own handle on completion.
            if (slot.Creation == null || !slot.Creation.IsCompleted) return true;
            try { if (slot.View) slot.View.DisposeView(); }
            finally { Release(slot); }
            return true;
        }

        public void CloseAll(Type keep = null)
        {
            foreach (var type in new List<Type>(windows.Keys))
                if (type != keep) Close(type);
        }

        private static void Release(Window slot)
        {
            if (!slot.Handle.IsValid()) return;
            if (slot.Handle.Status == AsyncOperationStatus.Succeeded)
                Addressables.ReleaseInstance(slot.Handle);
            else
                Addressables.Release(slot.Handle);
            slot.Handle = default;
        }

        private void OnDestroy()
        {
            disposed = true;
            CloseAll();
        }
    }
}
