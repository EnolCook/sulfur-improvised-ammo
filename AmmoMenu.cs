using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImprovisedAmmo
{
    /// Hold-the-cycle-key ammo list: shows regular ammo + every improvised ammo the held weapon can load,
    /// the mouse wheel moves the highlight, releasing the key loads it. Built from the game's own sprites
    /// (item artwork, ammo resource icon) and HUD font, in the station yellow used by the game's menus.
    internal class AmmoMenu : MonoBehaviour
    {
        public static AmmoMenu Instance;

        private static readonly Color Yellow = SulfurConstants.COLOR_SulfurYellow;
        private static readonly Color Cream = new Color32(236, 222, 192, 255);
        private static readonly Color Veil = new Color(0.05f, 0.07f, 0.08f, 0.78f);

        private const int VisibleRows = 7;
        private const float RowHeight = 46f;
        private const float Width = 360f;

        private RectTransform panel;
        private TextMeshProUGUI title, details, more;
        private readonly List<Row> rows = new List<Row>();
        private TMP_FontAsset font;

        public Weapon Weapon { get; private set; }
        private WorldResources pool;
        private readonly List<AmmoDef> entries = new List<AmmoDef>(); // index 0 = null = regular ammo
        private int index;

        public bool IsOpen => panel != null && panel.gameObject.activeSelf;
        public AmmoDef Highlighted => entries.Count > 0 ? entries[index] : null;

        // ---------------------------------------------------------------- open / move / close

        public static AmmoMenu Get()
        {
            if (Instance != null) return Instance;
            var go = new GameObject("ImprovisedAmmoMenu");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<AmmoMenu>();
            Instance.Build();
            return Instance;
        }

        public void Open(Weapon w, WorldResources ammoPool)
        {
            Weapon = w;
            pool = ammoPool;
            entries.Clear();
            entries.Add(null);
            entries.AddRange(Improvised.Choices(w));
            var cur = Improvised.Selected(pool);
            index = Mathf.Max(0, entries.IndexOf(cur));
            RefreshFont();
            panel.gameObject.SetActive(true);
            Redraw();
            Plugin.Sound(UISounds.UI_OptionsSelect);
        }

        public void Move(int delta)
        {
            if (!IsOpen || entries.Count == 0) return;
            int next = Mathf.Clamp(index + delta, 0, entries.Count - 1);
            if (next == index) return;
            index = next;
            Redraw();
            Plugin.Sound(UISounds.UI_Generic_Hover_Over);
        }

        public void Close()
        {
            Weapon = null;
            if (panel != null) panel.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- drawing

        private void Redraw()
        {
            int first = Mathf.Clamp(index - VisibleRows / 2, 0, Mathf.Max(0, entries.Count - VisibleRows));
            for (int r = 0; r < rows.Count; r++)
            {
                int e = first + r;
                var row = rows[r];
                row.Root.SetActive(e < entries.Count);
                if (e >= entries.Count) continue;
                Fill(row, entries[e], e == index);
            }
            int hidden = entries.Count - VisibleRows;
            more.gameObject.SetActive(hidden > 0);
            if (hidden > 0)
                more.text = L.Format("menu.position", index + 1, entries.Count);

            var a = Highlighted;
            details.text = a == null ? L.Get("menu.regular.hint") : Plugin.Traits(pool, a);
            float listHeight = Mathf.Min(entries.Count, VisibleRows) * RowHeight;
            panel.sizeDelta = new Vector2(Width, 44f + listHeight + (hidden > 0 ? 22f : 0f) + 50f);
        }

        private void Fill(Row row, AmmoDef a, bool on)
        {
            Sprite icon;
            string name;
            int rounds;
            if (a == null)
            {
                var res = pool.GetAsset();
                icon = res != null ? res.icon : null;
                name = L.Get("alert.regular");
                rounds = Weapon != null && Weapon.owner != null ? Weapon.owner.Stats.GetWorldResource(pool) : 0;
                row.Damage.text = "100%";
            }
            else
            {
                var def = a.Id.GetAsset();
                icon = def != null ? def.artwork : null;
                name = def != null ? def.LocalizedDisplayName : a.Item;
                rounds = Improvised.Available(pool, a);
                row.Damage.text = Mathf.RoundToInt(a.Damage * 100f) + "%";
            }
            row.Icon.sprite = icon;
            row.Icon.enabled = icon != null;
            row.Name.text = name;
            row.Rounds.text = "×" + rounds;

            var tint = a?.TintColor;
            row.Bg.color = on ? new Color(Yellow.r, Yellow.g, Yellow.b, 0.22f) : new Color(0f, 0f, 0f, 0f);
            foreach (var f in row.Frame) f.color = new Color(Yellow.r, Yellow.g, Yellow.b, on ? 1f : 0f);
            row.Name.color = on ? Yellow : Cream;
            row.Rounds.color = on ? Color.white : new Color(Cream.r, Cream.g, Cream.b, 0.75f);
            row.Damage.color = tint.HasValue ? Color.Lerp(tint.Value, Color.white, 0.35f) : new Color(Cream.r, Cream.g, Cream.b, 0.75f);
            row.Icon.color = new Color(1f, 1f, 1f, on ? 1f : 0.7f);
        }

        // ---------------------------------------------------------------- construction

        private class Row
        {
            public GameObject Root;
            public Image Bg, Icon;
            public Image[] Frame;
            public TextMeshProUGUI Name, Rounds, Damage;
        }

        private void Build()
        {
            var canvas = gameObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var p = new GameObject("Panel", typeof(RectTransform));
            panel = (RectTransform)p.transform;
            panel.SetParent(transform, false);
            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0f, 0.5f);
            panel.anchoredPosition = new Vector2(120f, 0f); // right of the crosshair
            var bg = p.AddComponent<Image>();
            bg.color = Veil;
            bg.raycastTarget = false;
            Frame(panel, new Color(Yellow.r, Yellow.g, Yellow.b, 0.8f));

            title = Text(panel, L.Get("menu.title"), 20, Yellow, TextAlignmentOptions.Left);
            Place(title.rectTransform, 14f, -8f, -14f, 26f);
            var line = new GameObject("Line", typeof(RectTransform));
            var lineRt = (RectTransform)line.transform;
            lineRt.SetParent(panel, false);
            Place(lineRt, 14f, -38f, -14f, 1f);
            line.AddComponent<Image>().color = Yellow;

            for (int i = 0; i < VisibleRows; i++)
            {
                var row = new Row();
                row.Root = new GameObject("Row" + i, typeof(RectTransform));
                var rt = (RectTransform)row.Root.transform;
                rt.SetParent(panel, false);
                Place(rt, 8f, -44f - i * RowHeight, -8f, RowHeight - 4f);
                row.Bg = row.Root.AddComponent<Image>();
                row.Bg.raycastTarget = false;
                row.Frame = Frame(rt, Yellow);

                var iconGo = new GameObject("Icon", typeof(RectTransform));
                var iconRt = (RectTransform)iconGo.transform;
                iconRt.SetParent(rt, false);
                iconRt.anchorMin = iconRt.anchorMax = new Vector2(0f, 0.5f);
                iconRt.pivot = new Vector2(0f, 0.5f);
                iconRt.sizeDelta = new Vector2(36f, 36f);
                iconRt.anchoredPosition = new Vector2(6f, 0f);
                row.Icon = iconGo.AddComponent<Image>();
                row.Icon.preserveAspect = true;
                row.Icon.raycastTarget = false;

                row.Name = Text(rt, "", 18, Cream, TextAlignmentOptions.Left);
                Stretch(row.Name.rectTransform, 50f, 0f, -130f, 0f);
                row.Name.overflowMode = TextOverflowModes.Ellipsis;
                row.Rounds = Text(rt, "", 18, Cream, TextAlignmentOptions.Right);
                Stretch(row.Rounds.rectTransform, Width - 16f - 128f, 0f, -60f, 0f);
                row.Damage = Text(rt, "", 15, Cream, TextAlignmentOptions.Right);
                Stretch(row.Damage.rectTransform, Width - 16f - 58f, 0f, -8f, 0f);
                rows.Add(row);
            }

            more = Text(panel, "", 14, new Color(Cream.r, Cream.g, Cream.b, 0.6f), TextAlignmentOptions.Center);
            details = Text(panel, "", 15, Cream, TextAlignmentOptions.TopLeft);
            details.textWrappingMode = TextWrappingModes.Normal;
            // Footer: anchored to the bottom so it follows the panel height.
            more.rectTransform.anchorMin = new Vector2(0f, 0f);
            more.rectTransform.anchorMax = new Vector2(1f, 0f);
            more.rectTransform.pivot = new Vector2(0.5f, 0f);
            more.rectTransform.sizeDelta = new Vector2(-28f, 20f);
            more.rectTransform.anchoredPosition = new Vector2(0f, 52f);
            details.rectTransform.anchorMin = new Vector2(0f, 0f);
            details.rectTransform.anchorMax = new Vector2(1f, 0f);
            details.rectTransform.pivot = new Vector2(0.5f, 0f);
            details.rectTransform.sizeDelta = new Vector2(-28f, 44f);
            details.rectTransform.anchoredPosition = new Vector2(0f, 6f);

            panel.gameObject.SetActive(false);
        }

        /// The HUD's font, once the HUD exists.
        private void RefreshFont()
        {
            if (font != null) return;
            var counter = FindAnyObjectByType<AmmoCounter>(FindObjectsInactive.Include);
            if (counter == null || counter.storageText == null) return;
            font = counter.storageText.font;
            foreach (var t in GetComponentsInChildren<TextMeshProUGUI>(true)) t.font = font;
        }

        private TextMeshProUGUI Text(Transform parent, string s, float size, Color color, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = size;
            t.color = color;
            t.alignment = align;
            t.text = s;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            return t;
        }

        /// Top-anchored strip: left inset, y from the top, right inset (negative), height.
        private static void Place(RectTransform r, float left, float top, float right, float height)
        {
            r.anchorMin = new Vector2(0f, 1f);
            r.anchorMax = new Vector2(1f, 1f);
            r.pivot = new Vector2(0.5f, 1f);
            r.offsetMin = new Vector2(left, top - height);
            r.offsetMax = new Vector2(right, top);
        }

        private static void Stretch(RectTransform r, float left, float bottom, float right, float top)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = new Vector2(left, bottom);
            r.offsetMax = new Vector2(right, top);
        }

        private static Image[] Frame(RectTransform parent, Color color)
        {
            var lines = new Image[4];
            for (int i = 0; i < 4; i++)
            {
                var go = new GameObject("Frame", typeof(RectTransform));
                var r = (RectTransform)go.transform;
                r.SetParent(parent, false);
                bool horizontal = i < 2;
                r.anchorMin = horizontal ? new Vector2(0f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 0f);
                r.anchorMax = horizontal ? new Vector2(1f, i == 0 ? 1f : 0f) : new Vector2(i == 2 ? 0f : 1f, 1f);
                r.sizeDelta = horizontal ? new Vector2(0f, 1f) : new Vector2(1f, 0f);
                r.anchoredPosition = Vector2.zero;
                var img = go.AddComponent<Image>();
                img.color = color;
                img.raycastTarget = false;
                lines[i] = img;
            }
            return lines;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
