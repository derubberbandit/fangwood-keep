using System.Collections.Generic;
using Fangwood.Combat;
using Fangwood.Items;
using Fangwood.Monsters;
using Fangwood.Party;
using Fangwood.World;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Fangwood.UI
{
    /// <summary>World X/Z laid out as a grid of square cells; converts world positions to map UVs.</summary>
    public struct MinimapGrid
    {
        public Vector2 origin; // world x, z of the grid's lower-left corner
        public float cellSize;
        public int width, height;

        public float WorldWidth => width * cellSize;
        public float WorldHeight => height * cellSize;

        /// <summary>Grid covering the X/Z extent of <paramref name="bounds"/>, plus a border of empty cells.</summary>
        public static MinimapGrid Around(Bounds bounds, float cellSize, int borderCells)
        {
            cellSize = Mathf.Max(0.05f, cellSize);
            var g = new MinimapGrid { cellSize = cellSize };
            g.origin = new Vector2(bounds.min.x - borderCells * cellSize, bounds.min.z - borderCells * cellSize);
            g.width = Mathf.CeilToInt(bounds.size.x / cellSize) + borderCells * 2;
            g.height = Mathf.CeilToInt(bounds.size.z / cellSize) + borderCells * 2;
            return g;
        }

        public Vector2 WorldToUv(Vector3 world) =>
            new Vector2((world.x - origin.x) / WorldWidth, (world.z - origin.y) / WorldHeight);

        public Vector3 CellCenter(int x, int y, float worldY) =>
            new Vector3(origin.x + (x + 0.5f) * cellSize, worldY, origin.y + (y + 0.5f) * cellSize);
    }

    /// <summary>
    /// North-up minimap in the top-right corner. At start it bakes the level into a small texture by probing
    /// the static geometry (walls = anything solid at chest height, floor = anything underfoot), so it works
    /// with whatever level is in the scene and ignores ceilings. The party arrow turns with the party;
    /// monsters are red dots (the current target brighter), loot is gold. + / - zoom.
    /// Bakes once at the party's starting height; multi-storey levels would need a bake per floor.
    /// </summary>
    public class Minimap
    {
        public float cellSize = 0.25f;
        public float viewRadius = 12f;
        public float minRadius = 6f, maxRadius = 30f;

        private const float ChestHeight = 1.0f;

        private MinimapGrid grid;
        private RawImage mapImage;
        private RectTransform view;
        private RectTransform arrow;
        private Text coords;
        private readonly List<Image> dots = new List<Image>();
        private Sprite dotSprite;
        private Quartermaster[] shops;
        private QuestGiver[] givers;
        private SlidingDoor[] doors;
        private bool baked;

        public RectTransform Build(RectTransform parent, Font font, Vector2 size)
        {
            var frame = UiBits.Image(parent, "Minimap", new Vector2(1, 1), new Vector2(-16, -16), size + new Vector2(12, 12), new Color(0.05f, 0.04f, 0.03f, 0.95f));
            frame.raycastTarget = true; // clicks on the map don't fall through to monster targeting
            var trim = UiBits.Outline(frame.rectTransform, new Color(0.72f, 0.58f, 0.3f), 2f);
            trim.raycastTarget = false;

            var maskGo = new GameObject("View", typeof(RectTransform), typeof(RectMask2D));
            view = maskGo.GetComponent<RectTransform>();
            view.SetParent(frame.rectTransform, false);
            view.anchorMin = Vector2.zero; view.anchorMax = Vector2.one;
            view.offsetMin = new Vector2(6, 6); view.offsetMax = new Vector2(-6, -6);

            mapImage = new GameObject("Map", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            mapImage.rectTransform.SetParent(view, false);
            Stretch(mapImage.rectTransform);
            mapImage.raycastTarget = false;
            mapImage.color = Color.white;

            dotSprite = PortraitArt.Oval(16, 16);

            arrow = UiBits.Image(view, "Party", new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(20, 20), new Color(1f, 1f, 1f)).rectTransform;
            arrow.GetComponent<Image>().sprite = PortraitArt.Arrow(32);

            var n = UiBits.Text(frame.rectTransform, font, "North", new Vector2(0.5f, 1), new Vector2(-10, 0), new Vector2(20, 16), 13, TextAnchor.UpperCenter);
            n.text = "N";
            n.color = new Color(0.9f, 0.78f, 0.45f);

            coords = UiBits.Text(frame.rectTransform, font, "Coords", new Vector2(0, 0), new Vector2(8, 22), new Vector2(120, 16), 11, TextAnchor.LowerLeft);
            coords.color = new Color(0.85f, 0.8f, 0.65f, 0.8f);

            ZoomButton(frame.rectTransform, font, "+", new Vector2(-40, -4), -1);
            ZoomButton(frame.rectTransform, font, "-", new Vector2(-18, -4), +1);
            return frame.rectTransform;
        }

        private void ZoomButton(RectTransform frame, Font font, string label, Vector2 pos, int direction)
        {
            var b = UiBits.Image(frame, "Zoom " + label, new Vector2(1, 1), pos, new Vector2(18, 16), new Color(0.35f, 0.08f, 0.06f, 0.95f));
            b.rectTransform.pivot = new Vector2(1, 1);
            b.raycastTarget = true;
            var t = UiBits.Text(b.rectTransform, font, "Label", new Vector2(0, 1), Vector2.zero, new Vector2(18, 16), 14, TextAnchor.MiddleCenter);
            t.text = label;
            t.color = new Color(1f, 0.85f, 0.6f);
            b.gameObject.AddComponent<UiPointer>().Clicked = e =>
            {
                if (e.button == PointerEventData.InputButton.Left)
                    viewRadius = Mathf.Clamp(viewRadius * (direction < 0 ? 0.75f : 1.333f), minRadius, maxRadius);
            };
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        public void Refresh(PartyManager party, TargetingSystem targeting)
        {
            if (party == null || view == null) return;
            if (!baked) Bake(party);

            Vector3 p = party.transform.position;
            float size = viewRadius * 2f;
            Vector2 uv = grid.WorldToUv(p);
            float uw = size / grid.WorldWidth, uh = size / grid.WorldHeight;
            mapImage.uvRect = new Rect(uv.x - uw / 2f, uv.y - uh / 2f, uw, uh);
            arrow.localEulerAngles = new Vector3(0, 0, -party.transform.eulerAngles.y);
            coords.text = $"{p.x:0}, {p.z:0}";

            Vector2 half = view.rect.size / 2f;
            float scale = half.x / viewRadius;
            int used = 0;
            var target = targeting != null ? targeting.CurrentTarget : null;
            foreach (var keeper in shops)
                if (keeper != null && keeper.isActiveAndEnabled)
                    PlaceDot(ref used, keeper.transform.position - p, scale, half, new Color(0.86f, 0.62f, 1f), 9f);
            foreach (var giver in givers)
                if (giver != null && giver.isActiveAndEnabled)
                    PlaceDot(ref used, giver.transform.position - p, scale, half, new Color(0.35f, 1f, 0.62f), 9f);
            foreach (var door in doors)
                if (door != null && !door.IsOpen)
                    PlaceDot(ref used, door.transform.position - p, scale, half, new Color(0.4f, 0.8f, 1f), 7f);
            foreach (var monster in MonsterHealth.Living)
            {
                if (monster == null || monster.IsDead) continue;
                bool isTarget = target == monster;
                PlaceDot(ref used, monster.transform.position - p, scale, half, isTarget ? new Color(1f, 0.45f, 0.35f) : new Color(0.85f, 0.12f, 0.1f), isTarget ? 9f : 7f);
            }
            foreach (var pickup in WorldPickup.All)
                if (pickup != null && pickup.isActiveAndEnabled)
                    PlaceDot(ref used, pickup.transform.position - p, scale, half, new Color(1f, 0.82f, 0.25f), 6f);
            for (int i = used; i < dots.Count; i++) dots[i].enabled = false;
            arrow.SetAsLastSibling();
        }

        private void PlaceDot(ref int used, Vector3 offset, float scale, Vector2 half, Color color, float size)
        {
            var pos = new Vector2(offset.x, offset.z) * scale;
            if (Mathf.Abs(pos.x) > half.x + size || Mathf.Abs(pos.y) > half.y + size) return;
            if (used == dots.Count)
            {
                var dot = UiBits.Image(view, "Dot", new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.one, Color.white);
                dot.sprite = dotSprite;
                dots.Add(dot);
            }
            var d = dots[used++];
            d.enabled = true;
            d.color = color;
            d.rectTransform.anchoredPosition = pos;
            d.rectTransform.sizeDelta = new Vector2(size, size);
        }

        // ---------- baking ----------

        private void Bake(PartyManager party)
        {
            baked = true;
            shops = Object.FindObjectsByType<Quartermaster>(FindObjectsInactive.Exclude);
            givers = Object.FindObjectsByType<QuestGiver>(FindObjectsInactive.Exclude);
            doors = Object.FindObjectsByType<SlidingDoor>(FindObjectsInactive.Exclude);
            var level = LevelColliders();
            Bounds bounds = new Bounds(party.transform.position, new Vector3(40, 1, 40));
            bool first = true;
            foreach (var c in level)
            {
                if (first) { bounds = c.bounds; first = false; }
                else bounds.Encapsulate(c.bounds);
            }
            grid = MinimapGrid.Around(bounds, cellSize, 2);
            if (grid.width * grid.height > 1024 * 1024) grid = MinimapGrid.Around(bounds, cellSize * 4f, 2); // huge level: coarser cells

            float feet = party.transform.position.y;
            var cc = party.GetComponent<CharacterController>();
            if (cc != null) feet = party.transform.TransformPoint(cc.center).y - cc.height / 2f;

            var texture = new Texture2D(grid.width, grid.height, TextureFormat.RGBA32, false)
            {
                name = "Minimap", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave,
            };
            texture.SetPixels32(BakePixels(grid, feet, level));
            texture.Apply(false, true);
            mapImage.texture = texture;
        }

        /// <summary>Colliders that are part of the level: solid, not a character, monster, pickup or the party.</summary>
        private static HashSet<Collider> LevelColliders()
        {
            var set = new HashSet<Collider>();
            foreach (var c in Object.FindObjectsByType<Collider>(FindObjectsInactive.Exclude))
            {
                if (c.isTrigger || c is CharacterController || c.attachedRigidbody != null) continue;
                if (c.GetComponentInParent<SlidingDoor>() != null) continue;
                if (c.GetComponentInParent<MonsterHealth>() != null || c.GetComponentInParent<WorldPickup>() != null || c.GetComponentInParent<PartyManager>() != null) continue;
                set.Add(c);
            }
            return set;
        }

        private static readonly Color32 VoidColor = new Color32(14, 11, 8, 255);
        private static readonly Color32 FloorColor = new Color32(86, 76, 52, 255);
        private static readonly Color32 WallColor = new Color32(58, 54, 48, 255);
        private static readonly Color32 WallEdgeColor = new Color32(222, 204, 158, 255);

        private static Color32[] BakePixels(MinimapGrid g, float feet, HashSet<Collider> level)
        {
            var kinds = new byte[g.width * g.height]; // 0 void, 1 floor, 2 wall
            var overlaps = new Collider[16];
            var hits = new RaycastHit[16];
            var half = new Vector3(g.cellSize * 0.45f, 0.4f, g.cellSize * 0.45f);
            for (int y = 0; y < g.height; y++)
            for (int x = 0; x < g.width; x++)
            {
                var chest = g.CellCenter(x, y, feet + ChestHeight);
                int n = Physics.OverlapBoxNonAlloc(chest, half, overlaps, Quaternion.identity, ~0, QueryTriggerInteraction.Ignore);
                bool wall = false;
                for (int i = 0; i < n && !wall; i++) wall = level.Contains(overlaps[i]);
                if (wall) { kinds[y * g.width + x] = 2; continue; }

                int h = Physics.RaycastNonAlloc(chest, Vector3.down, hits, ChestHeight + 1.5f, ~0, QueryTriggerInteraction.Ignore);
                for (int i = 0; i < h; i++)
                    if (level.Contains(hits[i].collider)) { kinds[y * g.width + x] = 1; break; }
            }

            var px = new Color32[kinds.Length];
            for (int y = 0; y < g.height; y++)
            for (int x = 0; x < g.width; x++)
            {
                int i = y * g.width + x;
                switch (kinds[i])
                {
                    case 1:
                        // Faint flagstone pattern so movement reads on open floor.
                        bool alt = ((int)(x * g.cellSize) + (int)(y * g.cellSize)) % 2 == 0;
                        px[i] = alt ? FloorColor : new Color32(78, 69, 47, 255);
                        break;
                    case 2:
                        px[i] = TouchesFloor(kinds, g, x, y) ? WallEdgeColor : WallColor;
                        break;
                    default:
                        px[i] = VoidColor;
                        break;
                }
            }
            // Keep the border void so clamped sampling beyond the level stays dark.
            for (int x = 0; x < g.width; x++) { px[x] = VoidColor; px[(g.height - 1) * g.width + x] = VoidColor; }
            for (int y = 0; y < g.height; y++) { px[y * g.width] = VoidColor; px[y * g.width + g.width - 1] = VoidColor; }
            return px;
        }

        private static bool TouchesFloor(byte[] kinds, MinimapGrid g, int x, int y)
        {
            for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int nx = x + dx, ny = y + dy;
                if (nx < 0 || ny < 0 || nx >= g.width || ny >= g.height) continue;
                if (kinds[ny * g.width + nx] == 1) return true;
            }
            return false;
        }
    }

    /// <summary>Small uGUI construction helpers shared by the HUD pieces.</summary>
    internal static class UiBits
    {
        /// <summary>Image anchored at one point (pivot = anchor), positioned relative to it.</summary>
        public static Image Image(RectTransform parent, string name, Vector2 anchor, Vector2 position, Vector2 size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = rt.pivot = anchor;
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        /// <summary>A hollow rectangle border inside <paramref name="parent"/>, as four thin images.</summary>
        public static Image Outline(RectTransform parent, Color color, float thickness)
        {
            Image first = null;
            for (int side = 0; side < 4; side++)
            {
                var go = new GameObject("Trim", typeof(RectTransform), typeof(Image));
                var rt = go.GetComponent<RectTransform>();
                rt.SetParent(parent, false);
                bool horizontal = side < 2;
                rt.anchorMin = side == 0 ? new Vector2(0, 1) : side == 1 ? Vector2.zero : side == 2 ? Vector2.zero : new Vector2(1, 0);
                rt.anchorMax = side == 0 ? Vector2.one : side == 1 ? new Vector2(1, 0) : side == 2 ? new Vector2(0, 1) : Vector2.one;
                rt.pivot = side == 0 ? new Vector2(0.5f, 1) : side == 1 ? new Vector2(0.5f, 0) : side == 2 ? new Vector2(0, 0.5f) : new Vector2(1, 0.5f);
                rt.anchoredPosition = Vector2.zero;
                rt.sizeDelta = horizontal ? new Vector2(0, thickness) : new Vector2(thickness, 0);
                var image = go.GetComponent<Image>();
                image.color = color;
                image.raycastTarget = false;
                if (first == null) first = image;
            }
            return first;
        }

        public static Text Text(RectTransform parent, Font font, string name, Vector2 anchor, Vector2 position, Vector2 size, int fontSize, TextAnchor alignment)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Text));
            var rt = go.GetComponent<RectTransform>();
            rt.SetParent(parent, false);
            rt.anchorMin = rt.anchorMax = anchor;
            rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = position;
            rt.sizeDelta = size;
            var text = go.GetComponent<Text>();
            text.font = font;
            text.fontSize = fontSize;
            text.alignment = alignment;
            text.color = Color.white;
            text.supportRichText = true;
            text.raycastTarget = false;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            return text;
        }
    }
}
