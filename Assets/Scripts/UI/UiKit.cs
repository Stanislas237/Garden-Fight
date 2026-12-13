using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using GardenFight.Utilities;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.UI;
#endif

namespace GardenFight.UI
{
    /// <summary>Petits constructeurs d'interface uGUI + TextMeshPro. Dimensions en pixels de référence 1920x1080 (mise à l'échelle responsive).</summary>
    public static class UiKit
    {
        public static readonly Color Cream = new Color(0.96f, 0.92f, 0.80f), Deep = new Color(0.16f, 0.30f, 0.22f), Sage = new Color(0.55f, 0.68f, 0.50f), Terra = new Color(0.76f, 0.45f, 0.32f), Seed = new Color(0.95f, 0.80f, 0.25f);

        public static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        public static void EnsureEventSystem()
        {
            if (UnityEngine.Object.FindFirstObjectByType<EventSystem>() != null) return;
            var go = new GameObject("EventSystem"); go.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            var m = go.AddComponent<InputSystemUIInputModule>(); m.AssignDefaultActions();
#else
            go.AddComponent<StandaloneInputModule>();
#endif
        }

        public static RectTransform Panel(Transform parent, string name, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            var img = go.GetComponent<Image>(); img.sprite = SpriteFactory.Square; img.color = color;
            return rt;
        }

        public static TextMeshProUGUI Label(Transform parent, string text, float size, TextAlignmentOptions align, Color color, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject("Label", typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            var t = go.AddComponent<TextMeshProUGUI>(); t.text = text; t.fontSize = size; t.alignment = align; t.color = color; t.raycastTarget = false;
            return t;
        }

        public static Button MakeButton(Transform parent, string text, Color bg, Action onClick, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax, float fontSize = 36)
        {
            var rt = Panel(parent, "Button", bg, aMin, aMax, oMin, oMax);
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = rt.GetComponent<Image>();
            if (onClick != null) b.onClick.AddListener(() => onClick());
            Label(rt, text, fontSize, TextAlignmentOptions.Center, Deep, Vector2.zero, Vector2.one, new Vector2(8, 4), new Vector2(-8, -4));
            return b;
        }

        public static void SetText(Button b, string text) { b.GetComponentInChildren<TextMeshProUGUI>().text = text; }

        public static readonly Vector2 Zero = Vector2.zero, One = Vector2.one;
    }
}
