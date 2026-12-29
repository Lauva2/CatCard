using UnityEngine;

namespace CatCard.UI
{
    public enum UILayer { Bottom, Common, Pop, Top }

    [RequireComponent(typeof(RectTransform))]
    public abstract class UIBase : MonoBehaviour
    {
        [SerializeField, Tooltip("创建时由 UIManager 放到对应的画布层")]
        private UILayer layer = UILayer.Common;
        public UILayer Layer => layer;
        public bool IsOpen { get; private set; }
        protected UIManager UI { get; private set; }
        protected GameManager Game => GameManager.Instance;

        internal void Initialize(UIManager owner)
        {
            UI = owner;
            gameObject.SetActive(false);
            transform.SetParent(owner.GetLayer(layer), false);
            OnCreate();
        }

        internal void Show(object data)
        {
            transform.SetAsLastSibling();
            IsOpen = true;
            gameObject.SetActive(true);
            OnOpen(data);
        }

        internal void Conceal()
        {
            if (!IsOpen) return;
            IsOpen = false;
            try { OnHide(); }
            finally { gameObject.SetActive(false); }
        }

        internal void DisposeView()
        {
            try { Conceal(); }
            finally { OnClose(); }
        }

        public void Hide() => UI.Hide(GetType());
        public void Close() => UI.Close(GetType());
        protected virtual void OnCreate() { }
        protected virtual void OnOpen(object data) { }
        protected virtual void OnHide() { }
        protected virtual void OnClose() { }
    }
}
