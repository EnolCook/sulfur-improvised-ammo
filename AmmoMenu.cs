using System.Collections.Generic;
using PerfectRandom.Sulfur.Core;
using PerfectRandom.Sulfur.Core.Stats;
using PerfectRandom.Sulfur.Core.UI;
using PerfectRandom.Sulfur.Core.Weapons;
using PerfectRandom.Sulfur.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace ImprovisedAmmo
{
    /// Hold-the-cycle-key ammo menu: a row of HUD slots under the crosshair (regular ammo, then each improvised
    /// ammo the held weapon can load), the mouse wheel moves the selection, releasing the key loads it.
    ///
    /// Built inside the game's PlayerHUD with the HUD's own pieces, so it looks and scales like the HUD:
    /// gadget slot sprites (UIGadgetHUDSlot / UIGadgetHUDSlotSelected, 56x55, icon inset 17, number above),
    /// the consumable prompt's ItemDescriptionPanel card and text size, the HUD font and the player's HUD colour.
    internal class AmmoMenu : MonoBehaviour
    {
        public static AmmoMenu Instance;

        private const int VisibleSlots = 9;
        private const float SlotW = 56f, SlotH = 55f, Spacing = 8f, IconInset = 17f;
        private const float CardSize = 112f, CardArt = 96f;
        private const float StripTop = -CardSize - 88f; // card, name, info, then the slots (numbers sit above them)

        private PlayerHUD hud;
        private RectTransform root, strip;
        private Image card, cardArt;
        private TextMeshProUGUI nameText, infoText, posText;
        private readonly List<Slot> slots = new List<Slot>();

        public Weapon Weapon { get; private set; }
        private WorldResources pool;
        private readonly List<AmmoDef> entries = new List<AmmoDef>(); // index 0 = null = regular ammo
        private int index;

        public bool IsOpen => root != null && root.gameObject.activeSelf;
        public AmmoDef Highlighted => entries.Count > 0 ? entries[index] : null;

        private class Slot
        {
            public RectTransform Rt;
            public Image Frame, Icon, Selected;
            public TextMeshProUGUI Count;
        }

        // ---------------------------------------------------------------- open / move / close

        /// The menu lives in the current PlayerHUD; null when there is no HUD (menus, loading).
        public static AmmoMenu Get()
        {
            if (Instance != null) return Instance;
            var hud = FindAnyObjectByType<PlayerHUD>(FindObjectsInactive.Exclude);
            if (hud == null) return null;
            var go = new GameObject("ImprovisedAmmoMenu", typeof(RectTransform));
            go.transform.SetParent(hud.transform, false);
            Instance = go.AddComponent<AmmoMenu>();
            Instance.hud = hud;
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
            index = Mathf.Max(0, entries.IndexOf(Improvised.Selected(w)));
            transform.SetAsLastSibling();
            root.gameObject.SetActive(true);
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
            if (root != null) root.gameObject.SetActive(false);
        }

        // ---------------------------------------------------------------- drawing

        private Color HudColor => hud != null ? hud._lastHUDColor : SulfurConstants.COLOR_SulfurYellow;

        private void Redraw()
        {
            var color = HudColor;
            int shown = Mathf.Min(entries.Count, VisibleSlots);
            int first = Mathf.Clamp(index - VisibleSlots / 2, 0, Mathf.Max(0, entries.Count - VisibleSlots));
            float total = shown * SlotW + (shown - 1) * Spacing;

            for (int s = 0; s < slots.Count; s++)
            {
                var slot = slots[s];
                int e = first + s;
                bool used = s < shown;
                slot.Rt.gameObject.SetActive(used);
                if (!used) continue;
                slot.Rt.anchoredPosition = new Vector2(-total / 2f + s * (SlotW + Spacing), 0f);
                var a = entries[e];
                bool on = e == index;
                slot.Icon.sprite = Icon(a);
                slot.Icon.enabled = slot.Icon.sprite != null;
                slot.Icon.color = new Color(1f, 1f, 1f, on ? 1f : 0.75f);
                slot.Frame.color = color;
                slot.Selected.color = color;
                slot.Selected.enabled = on;
                slot.Count.text = Rounds(a).ToString();
                slot.Count.color = color;
            }

            var cur = Highlighted;
            cardArt.sprite = Icon(cur);
            cardArt.enabled = cardArt.sprite != null;
            nameText.text = Name(cur);
            nameText.color = color;
            infoText.text = cur == null ? L.Get("menu.regular.hint") : Plugin.Traits(pool, cur);
            posText.gameObject.SetActive(entries.Count > VisibleSlots);
            posText.text = L.Format("menu.position", index + 1, entries.Count);
            posText.color = color;
        }

        private Sprite Icon(AmmoDef a)
        {
            if (a == null) return RegularIcon(pool);
            var def = a.Id.GetAsset();
            return def != null ? def.artwork : null;
        }

        /// The caliber's ammo box artwork (item "Ammo_9mm" etc.), the tiny HUD resource icon only as a fallback.
        private static readonly Dictionary<WorldResources, Sprite> regularIcons = new Dictionary<WorldResources, Sprite>();

        private static Sprite RegularIcon(WorldResources pool)
        {
            if (regularIcons.TryGetValue(pool, out var cached) && cached != null) return cached;
            Sprite sprite = null;
            var field = typeof(PerfectRandom.Sulfur.Core.ItemIds).GetField(pool.ToString().Replace("Resource_", ""),
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
            if (field != null && field.GetValue(null) is PerfectRandom.Sulfur.Core.ItemId id && id.IsValid)
            {
                var def = id.GetAsset();
                if (def != null) sprite = def.artwork;
            }
            if (sprite == null)
            {
                var res = pool.GetAsset();
                sprite = res != null ? res.icon : null;
            }
            regularIcons[pool] = sprite;
            return sprite;
        }

        private string Name(AmmoDef a)
        {
            if (a == null) return L.Get("alert.regular");
            var def = a.Id.GetAsset();
            return def != null ? def.LocalizedDisplayName : a.Item;
        }

        private int Rounds(AmmoDef a)
        {
            if (a != null) return Improvised.Available(pool, a);
            return Weapon != null && Weapon.owner != null ? Weapon.owner.Stats.GetWorldResource(pool) : 0;
        }

        // ---------------------------------------------------------------- construction (from the HUD's pieces)

        private void Build()
        {
            var rt = (RectTransform)transform;
            Stretch(rt);

            // The HUD's own parts to copy from.
            var gadgetRoot = hud.gadget0Icon != null ? hud.gadget0Icon.transform.parent : null;
            var slotSprite = gadgetRoot != null ? gadgetRoot.GetComponent<Image>()?.sprite : null;
            var selectedImg = gadgetRoot != null ? gadgetRoot.Find("SelectedFrame")?.GetComponent<Image>() : null;
            var selectedSprite = selectedImg != null ? selectedImg.sprite : null;
            var cardSprite = hud.consumableTooltipBg != null ? hud.consumableTooltipBg.sprite : null;
            var promptText = hud.consumableTooltipText;
            var smallText = hud.colorTextElements != null && hud.colorTextElements.Length > 0 ? hud.colorTextElements[0] : promptText;

            var r = new GameObject("Root", typeof(RectTransform));
            root = (RectTransform)r.transform;
            root.SetParent(rt, false);
            root.anchorMin = root.anchorMax = new Vector2(0.5f, 0.5f);
            root.pivot = new Vector2(0.5f, 0.5f);
            root.anchoredPosition = new Vector2(0f, -70f); // under the crosshair, where the consumable prompt sits
            root.sizeDelta = Vector2.zero;

            // Card with the highlighted item, exactly the consumable prompt's panel.
            var c = new GameObject("Card", typeof(RectTransform));
            var cRt = (RectTransform)c.transform;
            cRt.SetParent(root, false);
            Center(cRt, new Vector2(0f, 0f), new Vector2(CardSize, CardSize), new Vector2(0.5f, 1f));
            card = c.AddComponent<Image>();
            card.sprite = cardSprite;
            card.type = Image.Type.Sliced;
            if (hud.consumableTooltipBg != null) card.pixelsPerUnitMultiplier = hud.consumableTooltipBg.pixelsPerUnitMultiplier;
            card.raycastTarget = false;
            var art = new GameObject("ItemArtwork", typeof(RectTransform));
            var artRt = (RectTransform)art.transform;
            artRt.SetParent(cRt, false);
            Center(artRt, Vector2.zero, new Vector2(CardArt, CardArt), new Vector2(0.5f, 0.5f));
            cardArt = art.AddComponent<Image>();
            cardArt.preserveAspect = true;
            cardArt.raycastTarget = false;

            nameText = Text(root, promptText, 28f, TextAlignmentOptions.Top);
            Center(nameText.rectTransform, new Vector2(0f, -CardSize - 6f), new Vector2(600f, 36f), new Vector2(0.5f, 1f));
            infoText = Text(root, smallText, 16f, TextAlignmentOptions.Top);
            infoText.color = Color.white;
            Center(infoText.rectTransform, new Vector2(0f, -CardSize - 42f), new Vector2(600f, 24f), new Vector2(0.5f, 1f));

            // Row of gadget-style slots.
            var s = new GameObject("Slots", typeof(RectTransform));
            strip = (RectTransform)s.transform;
            strip.SetParent(root, false);
            Center(strip, new Vector2(0f, StripTop), Vector2.zero, new Vector2(0.5f, 1f));
            for (int i = 0; i < VisibleSlots; i++)
            {
                var slot = new Slot();
                var go = new GameObject("Slot" + i, typeof(RectTransform));
                slot.Rt = (RectTransform)go.transform;
                slot.Rt.SetParent(strip, false);
                slot.Rt.anchorMin = slot.Rt.anchorMax = new Vector2(0.5f, 1f);
                slot.Rt.pivot = new Vector2(0f, 1f);
                slot.Rt.sizeDelta = new Vector2(SlotW, SlotH);

                slot.Frame = Img(slot.Rt, "Root", slotSprite, Vector2.zero);
                slot.Icon = Img(slot.Rt, "Icon", null, new Vector2(-IconInset, -IconInset));
                slot.Icon.preserveAspect = true;
                slot.Selected = Img(slot.Rt, "SelectedFrame", selectedSprite, Vector2.zero);

                slot.Count = Text(slot.Rt, smallText, 14.5f, TextAlignmentOptions.BottomLeft);
                var cr = slot.Count.rectTransform;
                cr.anchorMin = cr.anchorMax = new Vector2(0f, 1f);
                cr.pivot = new Vector2(0f, 0f);
                cr.anchoredPosition = new Vector2(10.5f, 0f);
                cr.sizeDelta = new Vector2(SlotW, 18f);
                slots.Add(slot);
            }

            posText = Text(root, smallText, 14.5f, TextAlignmentOptions.Top);
            Center(posText.rectTransform, new Vector2(0f, StripTop - SlotH - 6f), new Vector2(200f, 20f), new Vector2(0.5f, 1f));

            root.gameObject.SetActive(false);
        }

        private static Image Img(RectTransform parent, string name, Sprite sprite, Vector2 sizeDelta)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var r = (RectTransform)go.transform;
            r.SetParent(parent, false);
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.sizeDelta = sizeDelta;
            r.anchoredPosition = Vector2.zero;
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            return img;
        }

        /// A text with the look (font, material, style) of one of the HUD's texts.
        private static TextMeshProUGUI Text(Transform parent, TextMeshProUGUI like, float size, TextAlignmentOptions align)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<TextMeshProUGUI>();
            if (like != null)
            {
                t.font = like.font;
                t.fontSharedMaterial = like.fontSharedMaterial;
                t.fontStyle = like.fontStyle;
                t.color = like.color;
            }
            t.fontSize = size;
            t.alignment = align;
            t.raycastTarget = false;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        private static void Center(RectTransform r, Vector2 pos, Vector2 size, Vector2 pivot)
        {
            r.anchorMin = r.anchorMax = new Vector2(0.5f, 0.5f);
            r.pivot = pivot;
            r.sizeDelta = size;
            r.anchoredPosition = pos;
        }

        private static void Stretch(RectTransform r)
        {
            r.anchorMin = Vector2.zero;
            r.anchorMax = Vector2.one;
            r.offsetMin = r.offsetMax = Vector2.zero;
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }
    }
}
