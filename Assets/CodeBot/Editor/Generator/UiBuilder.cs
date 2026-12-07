using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

namespace CodeBot.EditorTools
{
    /// <summary>
    /// Funcții mici pentru construirea interfeței uGUI din cod (dreptunghiuri ancorate, panouri,
    /// texte TextMeshPro, butoane, slidere). Referința de rezoluție este 1920×1080.
    /// </summary>
    public static class UiBuilder
    {
        public static TMP_FontAsset Font;
        public static Sprite Rounded, Outline, Circle;

        public static readonly Color PanelColor = new Color(0.07f, 0.1f, 0.15f, 0.93f);
        public static readonly Color CardColor = new Color(0.1f, 0.13f, 0.19f, 0.98f);
        public static readonly Color Accent = new Color(1f, 0.58f, 0.15f);
        public static readonly Color Cyan = new Color(0.2f, 0.75f, 1f);
        public static readonly Color ButtonColor = new Color(0.18f, 0.24f, 0.33f);
        public static readonly Color TextColor = new Color(0.92f, 0.95f, 1f);
        public static readonly Color MutedText = new Color(0.68f, 0.75f, 0.85f);
        public static readonly Color Green = new Color(0.2f, 0.72f, 0.42f);
        public static readonly Color Red = new Color(0.82f, 0.28f, 0.25f);

        public static void Init(TMP_FontAsset font)
        {
            Font = font;
            Rounded = TextureGen.LoadSprite("ui_rounded");
            Outline = TextureGen.LoadSprite("ui_outline");
            Circle = TextureGen.LoadSprite("ui_circle");
        }

        // ------------------------------------------------------------------ dreptunghiuri

        public static RectTransform Rect(string name, Transform parent)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.layer = 5; // UI
            var rt = (RectTransform)go.transform;
            rt.SetParent(parent, false);
            return rt;
        }

        /// <summary>Ancorare generală: anchorMin/anchorMax + offseturi (pixeli de referință).</summary>
        public static RectTransform Place(this RectTransform rt, Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
        {
            rt.anchorMin = aMin; rt.anchorMax = aMax;
            rt.offsetMin = offMin; rt.offsetMax = offMax;
            return rt;
        }

        public static RectTransform Stretch(this RectTransform rt, float left = 0, float right = 0, float bottom = 0, float top = 0)
            => rt.Place(Vector2.zero, Vector2.one, new Vector2(left, bottom), new Vector2(-right, -top));

        /// <summary>Dimensiune fixă, ancorată într-un punct (pivotul = ancora).</summary>
        public static RectTransform Fixed(this RectTransform rt, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = anchor;
            rt.sizeDelta = size;
            rt.anchoredPosition = pos;
            return rt;
        }

        public static LayoutElement Layout(this Component c, float prefH = -1, float prefW = -1, float flexW = 0, float flexH = 0, float minH = -1, float minW = -1)
        {
            var le = c.gameObject.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            le.preferredHeight = prefH; le.preferredWidth = prefW;
            le.flexibleWidth = flexW; le.flexibleHeight = flexH;
            le.minHeight = minH;
            le.minWidth = minW;
            return le;
        }

        public static VerticalLayoutGroup VLayout(this Component c, float spacing, RectOffset pad = null, bool expandH = false, TextAnchor align = TextAnchor.UpperCenter)
        {
            var v = c.gameObject.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.padding = pad ?? new RectOffset(0, 0, 0, 0);
            v.childAlignment = align;
            v.childControlWidth = true; v.childControlHeight = true;
            v.childForceExpandWidth = true; v.childForceExpandHeight = expandH;
            return v;
        }

        public static HorizontalLayoutGroup HLayout(this Component c, float spacing, RectOffset pad = null, TextAnchor align = TextAnchor.MiddleCenter, bool expandW = true)
        {
            var h = c.gameObject.AddComponent<HorizontalLayoutGroup>();
            h.spacing = spacing;
            h.padding = pad ?? new RectOffset(0, 0, 0, 0);
            h.childAlignment = align;
            h.childControlWidth = true; h.childControlHeight = true;
            h.childForceExpandWidth = expandW; h.childForceExpandHeight = true;
            return h;
        }

        public static RectOffset Pad(int all) => new RectOffset(all, all, all, all);
        public static RectOffset Pad(int h, int v) => new RectOffset(h, h, v, v);

        // ------------------------------------------------------------------ elemente

        public static Image Img(RectTransform rt, Color c, Sprite sprite = null, bool raycast = false)
        {
            var img = rt.gameObject.AddComponent<Image>();
            img.sprite = sprite;
            img.color = c;
            img.raycastTarget = raycast;
            if (sprite != null && sprite.border != Vector4.zero) img.type = Image.Type.Sliced;
            return img;
        }

        public static Image Panel(string name, Transform parent, Color c, bool raycast = true)
        {
            var rt = Rect(name, parent);
            return Img(rt, c, Rounded, raycast);
        }

        public static TextMeshProUGUI Txt(string name, Transform parent, string text, float size, Color? color = null,
                                           TextAlignmentOptions align = TextAlignmentOptions.Left, FontStyles style = FontStyles.Normal)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<TextMeshProUGUI>();
            t.font = Font;
            t.text = text;
            t.fontSize = size;
            t.color = color ?? TextColor;
            t.alignment = align;
            t.fontStyle = style;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.overflowMode = TextOverflowModes.Truncate;
            t.raycastTarget = false;
            t.richText = true;
            return t;
        }

        /// <summary>Buton cu fundal rotunjit și etichetă. Culorile de stare sunt derivate din culoarea de bază.</summary>
        public static Button Btn(string name, Transform parent, string label, Color color, float fontSize, out TextMeshProUGUI text)
        {
            var rt = Rect(name, parent);
            var img = Img(rt, Color.white, Rounded, true);
            var b = rt.gameObject.AddComponent<Button>();
            b.targetGraphic = img;
            var cb = b.colors;
            cb.normalColor = color;
            cb.highlightedColor = Color.Lerp(color, Color.white, 0.18f);
            cb.pressedColor = Color.Lerp(color, Color.black, 0.2f);
            cb.selectedColor = color;
            cb.disabledColor = new Color(color.r * 0.45f, color.g * 0.45f, color.b * 0.45f, 0.6f);
            cb.fadeDuration = 0.08f;
            b.colors = cb;
            var nav = b.navigation; nav.mode = Navigation.Mode.None; b.navigation = nav;
            text = Txt("Label", rt, label, fontSize, Color.white, TextAlignmentOptions.Center, FontStyles.Bold);
            text.rectTransform.Stretch(10, 10, 4, 4);
            text.textWrappingMode = TextWrappingModes.NoWrap;
            text.enableAutoSizing = true;
            text.fontSizeMax = fontSize;
            text.fontSizeMin = fontSize * 0.6f;
            return b;
        }

        public static Button Btn(string name, Transform parent, string label, Color color, float fontSize = 26)
            => Btn(name, parent, label, color, fontSize, out _);

        /// <summary>Buton cu iconiță în stânga și text.</summary>
        public static Button IconButton(string name, Transform parent, string label, Sprite icon, Color color, float fontSize, out TextMeshProUGUI text)
        {
            var b = Btn(name, parent, label, color, fontSize, out text);
            var ic = Rect("Icon", b.transform).Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            ic.pivot = new Vector2(0, 0.5f);
            ic.sizeDelta = new Vector2(30, 30);
            ic.anchoredPosition = new Vector2(12, 0);
            Img(ic, Color.white, icon);
            text.rectTransform.Stretch(48, 10, 4, 4);
            text.alignment = TextAlignmentOptions.Left;
            return b;
        }

        public static Slider MakeSlider(string name, Transform parent)
        {
            var rt = Rect(name, parent);
            var s = rt.gameObject.AddComponent<Slider>();
            var bg = Rect("Background", rt).Stretch(0, 0, 14, 14);
            Img(bg, new Color(0.2f, 0.25f, 0.33f), Rounded);
            var fillArea = Rect("Fill Area", rt).Stretch(6, 6, 14, 14);
            var fill = Rect("Fill", fillArea).Stretch();
            Img(fill, Cyan, Rounded);
            var handleArea = Rect("Handle Slide Area", rt).Stretch(14, 14, 0, 0);
            var handle = Rect("Handle", handleArea);
            handle.sizeDelta = new Vector2(30, 0);
            var hImg = Img(handle, Color.white, Circle, true);
            s.fillRect = fill;
            s.handleRect = handle;
            s.targetGraphic = hImg;
            s.minValue = 0; s.maxValue = 1; s.value = 0.8f;
            var nav = s.navigation; nav.mode = Navigation.Mode.None; s.navigation = nav;
            return s;
        }

        public static Toggle MakeToggle(string name, Transform parent, string label)
        {
            var rt = Rect(name, parent);
            var t = rt.gameObject.AddComponent<Toggle>();
            var box = Rect("Background", rt).Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), Vector2.zero, Vector2.zero);
            box.pivot = new Vector2(0, 0.5f); box.sizeDelta = new Vector2(38, 38);
            var boxImg = Img(box, new Color(0.2f, 0.25f, 0.33f), Rounded, true);
            var check = Rect("Checkmark", box).Stretch(6, 6, 6, 6);
            var checkImg = Img(check, Color.white, TextureGen.LoadSprite("icon_check"));
            var txt = Txt("Label", rt, label, 26);
            txt.rectTransform.Stretch(54, 0, 0, 0);
            txt.alignment = TextAlignmentOptions.Left;
            t.targetGraphic = boxImg;
            t.graphic = checkImg;
            t.isOn = true;
            var nav = t.navigation; nav.mode = Navigation.Mode.None; t.navigation = nav;
            return t;
        }

        /// <summary>
        /// Listă derulantă verticală: ScrollRect + Viewport (RectMask2D) + Content (VerticalLayoutGroup,
        /// înălțime calculată automat).
        /// </summary>
        public static ScrollRect Scroll(string name, Transform parent, out RectTransform content, float spacing = 6)
        {
            var rt = Rect(name, parent);
            Img(rt, new Color(0.03f, 0.05f, 0.08f, 0.55f), Rounded, true);
            var sr = rt.gameObject.AddComponent<ScrollRect>();
            var viewport = Rect("Viewport", rt).Stretch(6, 6, 6, 6);
            viewport.gameObject.AddComponent<RectMask2D>();
            Img(viewport, new Color(0, 0, 0, 0.001f), null, true);
            content = Rect("Content", viewport);
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1);
            content.pivot = new Vector2(0.5f, 1);
            content.offsetMin = Vector2.zero; content.offsetMax = Vector2.zero;
            content.VLayout(spacing, new RectOffset(2, 2, 2, 2));
            var fitter = content.gameObject.AddComponent<ContentSizeFitter>();
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            sr.viewport = viewport;
            sr.content = content;
            sr.horizontal = false;
            sr.vertical = true;
            sr.movementType = ScrollRect.MovementType.Clamped;
            sr.scrollSensitivity = 30f;
            return sr;
        }

        // ------------------------------------------------------------------ referințe serializate

        public static void Set(Object target, string field, Object value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"Câmpul „{field}” nu există pe {target.GetType().Name}");
            p.objectReferenceValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetArray(Object target, string field, Object[] values)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"Câmpul „{field}” nu există pe {target.GetType().Name}");
            p.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) p.GetArrayElementAtIndex(i).objectReferenceValue = values[i];
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetEnum(Object target, string field, int value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"Câmpul „{field}” nu există pe {target.GetType().Name}");
            p.intValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        public static void SetBool(Object target, string field, bool value)
        {
            var so = new SerializedObject(target);
            var p = so.FindProperty(field);
            if (p == null) throw new System.ArgumentException($"Câmpul „{field}” nu există pe {target.GetType().Name}");
            p.boolValue = value;
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
