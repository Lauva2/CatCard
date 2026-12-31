using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace CatCard.UI
{
    // The hit area and printed type belong to the UI prefab. The carved part
    // sits on the actual table, lit by the room, under the same screen point.
    [RequireComponent(typeof(RectTransform))]
    public sealed class TableItem : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler,
        IPointerDownHandler, IPointerUpHandler
    {
        public MeshRenderer model;
        public bool kitten;
        internal System.Action DisabledPress;
        [SerializeField, Tooltip("让共用的按键模型贴合当前点击区域")]
        private bool fitToRect;

        private static readonly int Touch = Shader.PropertyToID("_Touch");
        private static readonly Quaternion FaceUp = Quaternion.LookRotation(Vector3.up, Vector3.forward);
        private RectTransform rect;
        private Button button;
        private Camera table;
        private MaterialPropertyBlock material;
        private Bounds bounds;
        private Vector2 home;
        private float hover, pressed, rebound, sign;
        private bool inside, held;
        private float goal;

        private void Awake()
        {
            rect = (RectTransform)transform;
            home = rect.anchoredPosition;
            button = GetComponent<Button>();
            if (!model) return;
            bounds = model.GetComponent<MeshFilter>().sharedMesh.bounds;
            material = new MaterialPropertyBlock();
        }

        // The wooden counter rocks once when the rolling total reaches the goal.
        internal void ReachGoal() => goal = 1;

        public void OnPointerEnter(PointerEventData data) => inside = true;
        public void OnPointerExit(PointerEventData data) => inside = false;
        public void OnPointerUp(PointerEventData data)
        {
            if (data.button == PointerEventData.InputButton.Left) held = false;
        }

        public void OnPointerDown(PointerEventData data)
        {
            if (data.button != PointerEventData.InputButton.Left) return;
            held = true;
            rebound = 1;
            sign = data.position.x < rect.position.x ? -1 : 1;
            var game = GameManager.Instance;
            if (!game) return;
            if (button && !button.IsInteractable() && DisabledPress != null)
            {
                DisabledPress();
                return;
            }
            if (kitten) game.Sound.Touch(TableAccent.Kind.Kitten);
            else game.Sound.TapKey();
        }

        private void OnDestroy()
        {
            if (model && model.transform.parent != transform) Destroy(model.gameObject);
        }

        private void OnDisable()
        {
            if (model) model.gameObject.SetActive(false);
            held = inside = false;
            pressed = hover = rebound = goal = 0;
            if (!rect) return;
            rect.anchoredPosition = home;
            rect.localRotation = Quaternion.identity;
        }

        private void LateUpdate()
        {
            bool disabled = button && !button.IsInteractable();
            float dt = Time.unscaledDeltaTime;
            hover = Mathf.MoveTowards(hover, inside && !disabled ? 1 : 0, dt * 9);
            pressed = Mathf.MoveTowards(pressed, held ? 1 : 0, dt * 19);
            rebound = Mathf.Max(0, rebound - dt * 3.45f);
            goal = Mathf.Max(0, goal - dt / .19f);
            float knock = goal > 0 ? Mathf.Sin((1 - goal) * 9.42f) * goal : 0;
            float spring = Mathf.Sin((1 - rebound) * 7.8f) * rebound;
            float push = Mathf.Max(pressed, spring);
            float angle = sign * spring * (kitten ? 11 : model && bounds.size.x > 300 ? .75f : 3.1f) - .56f * knock;
            rect.anchoredPosition = home + Vector2.up * (1.6f * hover - push * 4 + (kitten ? 11 : 1) * spring + 4.2f * knock);
            rect.localRotation = Quaternion.Euler(0, 0, angle);
            if (!model) return;
            if (!table)
            {
                if (!GameManager.Instance || !GameManager.Instance.Table) return;
                table = Camera.main;
                if (!table) return;
                // A canvas can switch render modes for screenshots or resize.
                // Keep the mesh with the scene so it never inherits that projection.
                model.transform.SetParent(GameManager.Instance.Table.transform, false);
            }
            if (!model.gameObject.activeSelf) model.gameObject.SetActive(true);

            Vector3 screen = rect.position;
            Ray ray = table.ScreenPointToRay(screen);
            if (ray.direction.y >= -.001f) return;

            // Counter and keys lean towards the player. Fit the label plane
            // in screen space even at 4:3 or on a very wide table.
            float pitch = 7 + hover * 1.5f - push * 3.5f;
            var rotation = Quaternion.Euler(-pitch, -angle, 0);
            var away = rotation * Vector3.forward;
            Vector2 fit = fitToRect ? rect.rect.size / (Vector2)bounds.size : Vector2.one;
            float height = .012f * (-bounds.min.z + bounds.extents.y * fit.y * away.y + 1 + hover * 3 - push * 2);
            Vector3 p = ray.GetPoint((height - ray.origin.y) / ray.direction.y);
            float depth = Vector3.Dot(table.transform.forward, p - table.transform.position);
            float unit = 2 * depth / (table.projectionMatrix.m11 * Screen.height);
            float slope = (screen.y - .5f * Screen.height) * unit / depth;
            float vertical = Vector3.Dot(table.transform.up - table.transform.forward * slope, away);
            model.transform.SetPositionAndRotation(p, rotation * FaceUp);
            model.transform.localScale = unit * rect.lossyScale.x * new Vector3(fit.x, fit.y / vertical, 1);
            material.SetVector(Touch, new Vector4(hover, push, disabled ? 1 : 0, 0));
            model.SetPropertyBlock(material);
        }
    }
}
