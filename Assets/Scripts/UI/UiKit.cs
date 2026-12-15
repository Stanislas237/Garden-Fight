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
    public enum Corner { TL, TR, BL, BR, TC, BC }

    /// <summary>Constructeurs uGUI + TextMeshPro. Unités = pixels de la maquette (Canvas de référence 1560 x 720).</summary>
    public static class UiKit
    {
        public const float RefW = 1560f, RefH = 720f;
        public static readonly Color Cream = Pal.Cream, Deep = Pal.Deep, Sage = Pal.Sage, Terra = Pal.Terra, Seed = Pal.Seed;
        public static readonly Vector2 Zero = Vector2.zero, One = Vector2.one;

        public static Canvas CreateCanvas(string name, int order)
        {
            var go = new GameObject(name);
            var canvas = go.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = order;
            var scaler = go.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(RefW, RefH); scaler.matchWidthOrHeight = 0.5f;
            go.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        /// <summary>Facteur Canvas → pixels écran (même formule que CanvasScaler, match = 0,5).</summary>
        public static float ScreenScale() => Mathf.Sqrt(Screen.width / RefW * (Screen.height / RefH));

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

        public static RectTransform Rect(Transform parent, string name, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            rt.anchorMin = aMin; rt.anchorMax = aMax; rt.offsetMin = oMin; rt.offsetMax = oMax;
            return rt;
        }

        /// <summary>Rectangle de taille fixe ancré à un coin ; x, y = marges vers l'intérieur (comme left/top/right/bottom en CSS ; valeurs négatives = vers l'extérieur).</summary>
        public static RectTransform At(Transform parent, string name, Corner c, float x, float y, float w, float h)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rt = (RectTransform)go.transform; rt.SetParent(parent, false);
            bool right = c == Corner.TR || c == Corner.BR, bottom = c == Corner.BL || c == Corner.BR || c == Corner.BC, centered = c == Corner.TC || c == Corner.BC;
            var a = new Vector2(centered ? 0.5f : (right ? 1f : 0f), bottom ? 0f : 1f);
            rt.anchorMin = a; rt.anchorMax = a; rt.pivot = a;
            rt.sizeDelta = new Vector2(w, h);
            rt.anchoredPosition = new Vector2(centered ? x : (right ? -x : x), bottom ? y : -y);
            return rt;
        }

        /// <summary>Ajoute (derrière le contenu) le fond rendu par <see cref="UiStyle"/> à une boîte de <paramref name="w"/> x <paramref name="h"/>.</summary>
        public static Image Skin(RectTransform host, BoxLook look, float w, float h)
        {
            var spr = UiStyle.Get(look, w, h);
            var go = new GameObject("Skin", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform; rt.SetParent(host, false); rt.SetAsFirstSibling();
            rt.anchorMin = Zero; rt.anchorMax = One; rt.offsetMin = new Vector2(-spr.Pad, -spr.Pad); rt.offsetMax = new Vector2(spr.Pad, spr.Pad);
            var img = go.GetComponent<Image>(); img.sprite = spr.Sprite; img.type = spr.Sliced ? Image.Type.Sliced : Image.Type.Simple; img.raycastTarget = false;
            return img;
        }

        public static Image Icon(Transform parent, string name, Sprite sprite, float size, Corner c, float x, float y)
        {
            var rt = At(parent, name, c, x, y, size, size);
            var img = rt.gameObject.AddComponent<Image>(); img.sprite = sprite; img.preserveAspect = true; img.raycastTarget = false;
            if (sprite == null) img.color = new Color(1, 1, 1, 0.25f);
            return img;
        }

        public static Sprite Spr(string folder, string id) => SpriteFactory.Final(folder, id);

        public static TextMeshProUGUI Text(Transform parent, string text, float size, int weight, Color color, TextAlignmentOptions align, Vector2 aMin, Vector2 aMax, Vector2 oMin, Vector2 oMax)
        {
            var rt = Rect(parent, "Text", aMin, aMax, oMin, oMax);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); Style(t, text, size, weight, color, align); return t;
        }

        public static TextMeshProUGUI TextAt(Transform parent, string text, float size, int weight, Color color, TextAlignmentOptions align, Corner c, float x, float y, float w, float h)
        {
            var rt = At(parent, "Text", c, x, y, w, h);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>(); Style(t, text, size, weight, color, align); return t;
        }

        /// <summary>text-shadow 0 3px 0 : ombre portée nette sous le texte (Underlay TextMeshPro, ≈ 0,1 em au maximum).</summary>
        public static void Shadow(TextMeshProUGUI t, Color color)
        {
            ShaderUtilities.GetShaderPropertyIDs();
            var m = t.fontMaterial;
            m.EnableKeyword(ShaderUtilities.Keyword_Underlay);
            m.SetColor(ShaderUtilities.ID_UnderlayColor, color);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetX, 0f);
            m.SetFloat(ShaderUtilities.ID_UnderlayOffsetY, -1f);
            m.SetFloat(ShaderUtilities.ID_UnderlayDilate, 0.15f);
            m.SetFloat(ShaderUtilities.ID_UnderlaySoftness, 0f);
        }

        /// <summary>Contour de texte (-webkit-text-stroke) pour les chiffres flottants.</summary>
        public static void Outline(TextMeshProUGUI t, Color color, float width)
        {
            t.outlineWidth = width; t.outlineColor = (Color32)color;
        }

        public static void Style(TextMeshProUGUI t, string text, float size, int weight, Color color, TextAlignmentOptions align)
        {
            var f = UiFont.Get(weight); if (f != null) t.font = f;
            t.text = text; t.fontSize = size; t.alignment = align; t.color = color; t.raycastTarget = false; t.richText = true;
            t.overflowMode = TextOverflowModes.Overflow;
        }

        /// <summary>Bouton à fond stylé. Le contenu (icône, texte) est ajouté par l'appelant.</summary>
        public static Button StyledButton(Transform parent, string name, BoxLook look, Corner c, float x, float y, float w, float h, Action onClick)
        {
            var rt = At(parent, name, c, x, y, w, h);
            var skin = Skin(rt, look, w, h);
            var hit = rt.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);   // zone tactile
            var b = rt.gameObject.AddComponent<Button>(); b.targetGraphic = skin; b.transition = Selectable.Transition.ColorTint;
            var cb = b.colors; cb.normalColor = Color.white; cb.highlightedColor = new Color(1.05f, 1.05f, 1.05f); cb.pressedColor = new Color(0.82f, 0.82f, 0.82f); cb.disabledColor = new Color(1, 1, 1, 0.55f); b.colors = cb;
            if (onClick != null) b.onClick.AddListener(() => onClick());
            return b;
        }
    }
}
