using System.Collections.Generic;
using UnityEngine;

namespace Polymorph
{
    /// <summary>
    /// Immediate-mode HUD using the PixelLab pool-party UI pieces (Resources/UI/pp_*), drawn 9-sliced.
    /// Layout uses a ~540-800 px tall virtual screen (H), scaled to the real screen by an integer when possible.
    /// Every piece falls back to a plain box if its PNG is missing.
    /// </summary>
    public class HUD : MonoBehaviour
    {
        GameManager g;
        GUIStyle txt, small, big, title, btnTxt;
        Texture2D white;
        Texture2D panel, popupT, scoreT, cardT, nodeT, slotT, inputT, infoT, bar, barThin, ring, avatarBg;
        Texture2D btnNormal, btnHover, btnPressed, btnDisabled, btnRed, btnRedHover;
        float scale;
        float H = 600f;           // virtual screen height (see OnGUI)

        // juice / feedback state (advanced in Update, unscaled time)
        float ghostHp = 1f, ghostHold, hpFlash, lastHpFrac = 1f;
        float comboPunch, comboBreak, credPunch;
        int lastCombo = 1, lastCredits;
        bool settingsOpen, controlsPage;

        // keyboard / gamepad focus navigation for menu buttons
        public static bool MenuFocusActive;        // GameManager skips its own Enter shortcut while a button is focused
        int focusIndex = -1, btnCounter, lastBtnCount;
        bool confirmPending, navAllowed;
        string focusContext = "";
        float displayScore;
        int rebinding = -1;                    // action index waiting for a key, -1 = none

        // credits flying from the kill to the counter
        struct Flyer { public Vector2 from; public int amount; public float t; }
        readonly System.Collections.Generic.List<Flyer> flyers = new System.Collections.Generic.List<Flyer>();
        int inFlight;
        Vector2 creditTarget = new Vector2(-1, -1);

        void Update()
        {
            Settings.Load();
            UpdateMenuVideo();
            var kb = UnityEngine.InputSystem.Keyboard.current;
            if (kb != null)
            {
                if (rebinding < 0 && kb.mKey.wasPressedThisFrame) Settings.ToggleMusic();
                if (rebinding < 0 && kb.nKey.wasPressedThisFrame) Settings.ToggleSfx();
                if (rebinding >= 0)
                {
                    if (kb.escapeKey.wasPressedThisFrame) rebinding = -1;
                    else
                        foreach (var key in kb.allKeys)
                            if (key != null && key.wasPressedThisFrame && key.keyCode != UnityEngine.InputSystem.Key.Escape)
                            {
                                Settings.Keys[rebinding] = key.keyCode;
                                rebinding = -1;
                                Settings.Save();
                                break;
                            }
                }
                else if (settingsOpen && kb.escapeKey.wasPressedThisFrame)
                {
                    if (controlsPage) controlsPage = false; else settingsOpen = false;
                    Settings.Save();
                }
            }
            var pad = UnityEngine.InputSystem.Gamepad.current;
            if (pad != null && navAllowed && rebinding < 0 && lastBtnCount > 0)
            {
                if (pad.dpad.up.wasPressedThisFrame) focusIndex = focusIndex <= 0 ? lastBtnCount - 1 : focusIndex - 1;
                if (pad.dpad.down.wasPressedThisFrame) focusIndex = (focusIndex + 1) % lastBtnCount;
                if (pad.buttonSouth.wasPressedThisFrame && focusIndex >= 0) confirmPending = true;
            }
            float dt = Time.unscaledDeltaTime;
            comboPunch = Mathf.Max(0f, comboPunch - dt);
            comboBreak = Mathf.Max(0f, comboBreak - dt);
            credPunch = Mathf.Max(0f, credPunch - dt);
            hpFlash = Mathf.Max(0f, hpFlash - dt);
            if (g == null) return;
            if (g.Combo > lastCombo) comboPunch = 0.15f;
            else if (g.Combo < lastCombo && lastCombo > 1) comboBreak = 0.35f;
            lastCombo = g.Combo;
            // collect new credit drops and move the flyers
            foreach (var d in g.CreditDrops)
            {
                if (flyers.Count < 40) { flyers.Add(new Flyer { from = d.Key, amount = d.Value, t = 0f }); inFlight += d.Value; }
                // too many in the air: those credits just count straight away
            }
            g.CreditDrops.Clear();
            for (int i = flyers.Count - 1; i >= 0; i--)
            {
                var f0 = flyers[i];
                f0.t += dt / 0.55f;
                if (f0.t >= 1f) { inFlight -= f0.amount; credPunch = 0.15f; flyers.RemoveAt(i); }
                else flyers[i] = f0;
            }
            if (g.State == GameState.Menu || g.Player == null) { flyers.Clear(); inFlight = 0; }
            lastCredits = g.Credits;

            // HP ghost bar: snap the real fill, hold the ghost, then drain it
            var p = g.Player;
            float f = p != null ? Mathf.Clamp01(p.Hp / p.MaxHp) : 1f;
            if (f < lastHpFrac - 0.0001f) { hpFlash = 0.07f; ghostHold = 0.4f; ghostHp = Mathf.Max(ghostHp, lastHpFrac); }
            lastHpFrac = f;
            if (ghostHold > 0f) ghostHold -= dt;
            else ghostHp = Mathf.MoveTowards(ghostHp, f, dt * 0.9f);
            if (ghostHp < f) ghostHp = f;
        }

        void DrawFlyers()
        {
            if (flyers.Count == 0) return;
            var frames = VfxLib.Frames("glowing_gold_coin");
            Sprite coin = frames != null && frames.Length > 0 ? frames[Mathf.FloorToInt(Time.time * 12f) % frames.Length] : null;
            foreach (var f in flyers)
            {
                var a = WorldToGui(f.from);
                float t = f.t * f.t;                                   // ease-in: starts slow, snaps into the counter
                var mid = new Vector2((a.x + creditTarget.x) / 2f, Mathf.Min(a.y, creditTarget.y) - 60f);
                var p = Vector2.Lerp(Vector2.Lerp(a, mid, t), Vector2.Lerp(mid, creditTarget, t), t);   // little arc
                float sz = Mathf.Lerp(16f, 11f, t) + Mathf.Min(8f, f.amount * 0.15f);
                var r = new Rect(p.x - sz / 2f, p.y - sz / 2f, sz, sz);
                if (coin != null)
                {
                    var tr = coin.textureRect; float tw = coin.texture.width, th = coin.texture.height;
                    GUI.DrawTextureWithTexCoords(r, coin.texture, new Rect(tr.x / tw, tr.y / th, tr.width / tw, tr.height / th), true);
                }
                else Box(r, Gold);
            }
        }

        void EndButtons()
        {
            if (Event.current.type == EventType.Repaint)
            {
                lastBtnCount = btnCounter;
                if (focusIndex >= lastBtnCount) focusIndex = lastBtnCount - 1;
                confirmPending = false;           // a confirm that found no button is dropped
            }
        }

        static float Punch(float t, float dur) => t > 0f ? 1f + 0.18f * Mathf.Sin((1f - t / dur) * Mathf.PI) : 1f;
        static Rect Scaled(Rect r, float k) => new Rect(r.center.x - r.width * k / 2f, r.center.y - r.height * k / 2f, r.width * k, r.height * k);
        Vector2 vs;

        static readonly Color Text = Aff.Hex("#e9ebf2");
        static readonly Color Dim = Aff.Hex("#a9d6de");
        static readonly Color Cyan = Aff.Hex("#4fe3ff");
        static readonly Color Magenta = Aff.Hex("#ff6fae");
        static readonly Color Gold = Aff.Hex("#ffd166");
        static readonly Color Shade = new Color(0.02f, 0.07f, 0.2f, 0.7f);
        static readonly Color HpRed = Aff.Hex("#d53a3b");

        void Awake()
        {
            g = GetComponent<GameManager>();
            white = Texture2D.whiteTexture;
            panel = T("pp_panel"); popupT = T("pp_popup"); scoreT = T("pp_score"); cardT = T("pp_card"); nodeT = T("pp_node");
            slotT = T("pp_slot"); inputT = T("pp_input"); infoT = T("pp_info"); bar = T("pp_bar"); barThin = T("pp_bar_thin");
            ring = T("pp_avatar_ring"); avatarBg = T("pp_avatar");
            btnNormal = T("pp_btn"); btnHover = T("pp_btn_hover"); btnPressed = T("pp_btn_pressed"); btnDisabled = T("pp_btn_disabled");
            btnRed = T("pp_btn_red"); btnRedHover = T("pp_btn_red_hover");
        }

        static Texture2D T(string n)
        {
            var s = Resources.Load<Sprite>("UI/" + n);
            var t = s != null ? s.texture : Resources.Load<Texture2D>("UI/" + n);
            if (t != null) { t.filterMode = FilterMode.Point; t.wrapMode = TextureWrapMode.Clamp; }
            return t;
        }

        void Styles()
        {
            if (txt != null) return;
            txt = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = false, clipping = TextClipping.Overflow };
            small = new GUIStyle(txt) { fontSize = 12, wordWrap = true };
            big = new GUIStyle(txt) { fontSize = 40 };
            title = new GUIStyle(txt) { fontSize = 30 };
            btnTxt = new GUIStyle(txt) { fontSize = 16 };
            pixelFont = Resources.Load<Font>("UI/BeachPixel");
            if (pixelFont != null)
                foreach (var st in new[] { txt, small, big, title, btnTxt }) { st.font = pixelFont; st.fontStyle = FontStyle.Normal; }
        }

        Font pixelFont;

        /// <summary>
        /// Draws text in SCREEN space at a font size snapped to the pixel font's 10-unit grid, so every
        /// font pixel is a whole number of screen pixels (IMGUI would otherwise raster at the virtual size
        /// and stretch it with GUI.matrix → blurry, uneven pixels). ox/oy = offset in font pixels.
        /// </summary>
        void Txt(Rect r, string s, GUIStyle st, int ox = 0, int oy = 0)
        {
            var m = GUI.matrix;
            if (pixelFont == null || st.font != pixelFont || Mathf.Abs(m.m01) > 1e-4f || Mathf.Abs(m.m10) > 1e-4f)
            {
                GUI.Label(new Rect(r.x + ox, r.y + oy, r.width, r.height), s, st);
                return;
            }
            float k = m.m00;
            int fs = st.fontSize;
            int px = Mathf.Max(1, Mathf.RoundToInt(fs * k / 10f));        // screen pixels per font pixel
            st.fontSize = px * 10;
            var sr = new Rect(Mathf.Round(m.m03 + r.x * k) + ox * px, Mathf.Round(m.m13 + r.y * k) + oy * px,
                              Mathf.Round(r.width * k), Mathf.Round(r.height * k));
            GUI.matrix = Matrix4x4.identity;
            GUI.Label(sr, s, st);
            GUI.matrix = m;
            st.fontSize = fs;
        }

        // ---------- drawing helpers ----------
        void Box(Rect r, Color c) { var o = GUI.color; GUI.color = c; GUI.DrawTexture(r, white); GUI.color = o; }

        /// <summary>Draws t 9-sliced into r. b = border in texture pixels, k = screen pixels per texture pixel.</summary>
        void Nine(Texture2D t, Rect r, float bx, float by, float k, Color tint)
        {
            var o = GUI.color; GUI.color = tint;
            if (t == null) { GUI.color = new Color(0.07f, 0.25f, 0.3f, tint.a); GUI.DrawTexture(r, white); GUI.color = o; return; }
            float tw = t.width, th = t.height;
            float ddx = Mathf.Min(bx * k, r.width / 2f), ddy = Mathf.Min(by * k, r.height / 2f);
            float[] sx = { 0, bx, tw - bx, tw }, sy = { 0, by, th - by, th };
            // snap every slice edge to a real screen pixel so neighbouring slices share edges (no gaps / seams)
            float[] dx = { Px(r.x), Px(r.x + ddx), Px(r.xMax - ddx), Px(r.xMax) }, dy = { Px(r.y), Px(r.y + ddy), Px(r.yMax - ddy), Px(r.yMax) };
            const float e = 0.02f;   // keep point sampling off the exact texel boundary between slices
            for (int j = 0; j < 3; j++)
                for (int i = 0; i < 3; i++)
                {
                    var dst = new Rect(dx[i], dy[j], dx[i + 1] - dx[i], dy[j + 1] - dy[j]);
                    if (dst.width <= 0 || dst.height <= 0) continue;
                    // texture v runs bottom-up
                    float u0 = (sx[i] + e) / tw, u1 = (sx[i + 1] - e) / tw, v0 = 1f - (sy[j + 1] - e) / th, v1 = 1f - (sy[j] + e) / th;
                    var uv = new Rect(u0, v0, u1 - u0, v1 - v0);
                    GUI.DrawTextureWithTexCoords(dst, t, uv, true);
                }
            GUI.color = o;
        }
        float Px(float v) => scale > 0f ? Mathf.Round(v * scale) / scale : Mathf.Round(v);
        void Nine(Texture2D t, Rect r, float b, float k, Color tint) => Nine(t, r, b, b, k, tint);
        void Nine(Texture2D t, Rect r, float b, float k) => Nine(t, r, b, b, k, Color.white);

        /// <summary>Dark-water panel with white + sand frame. k scales the frame thickness.</summary>
        // k is a relative frame size (1 = big window); the panel sprite has a 14px frame
        void Panel(Rect r, float k = 0.6f) => Nine(panel, r, 22, Mathf.Clamp(k * 2f, 0.8f, 1.8f));
        void Panel(Rect r, Color tint, float k = 0.6f) => Nine(panel, r, 22, Mathf.Clamp(k * 2f, 0.8f, 1.8f), tint);
        void Slot(Rect r, Color tint) => Nine(slotT, r, 10, r.height / 35f, tint);
        void Card(Rect r, Color tint) => Nine(cardT, r, 14, 1.4f, tint);
        void NodeBox(Rect r, Color tint) => Nine(nodeT, r, 12, 1.5f, tint);

        /// <summary>Pool-style bar: white frame, dark interior, coloured fill (0..1).</summary>
        Rect Bar(Rect r, float frac, Color fill, bool thin = false, float ghost = -1f)
        {
            var t = thin ? barThin : bar;
            float k = r.height / (thin ? 13f : 23f);
            if (thin) Nine(t, r, 9, 5, k, Color.white); else Nine(t, r, 20, 8, k, Color.white);
            var inner = thin ? new Rect(r.x + 6 * k, r.y + 4 * k, r.width - 12 * k, r.height - 9 * k)
                             : new Rect(r.x + 17 * k, r.y + 6 * k, r.width - 34 * k, r.height - 12 * k);
            if (ghost > frac)
                Box(new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(ghost), inner.height), new Color(1f, 0.85f, 0.7f, 0.9f));
            if (frac > 0f)
            {
                var fr = new Rect(inner.x, inner.y, inner.width * Mathf.Clamp01(frac), inner.height);
                Box(fr, fill);
                Box(new Rect(fr.x, fr.y, fr.width, Mathf.Max(1f, fr.height * 0.25f)), new Color(1, 1, 1, 0.28f));
                Box(new Rect(fr.x, fr.yMax - Mathf.Max(1f, fr.height * 0.2f), fr.width, Mathf.Max(1f, fr.height * 0.2f)), new Color(0, 0, 0, 0.22f));
            }
            return inner;
        }

        /// <summary>Round portrait frame with a character inside.</summary>
        void RoundPortrait(string key, Rect r)
        {
            if (avatarBg != null) GUI.DrawTexture(r, avatarBg, ScaleMode.StretchToFill, true);
            float inset = r.width * 0.2f;
            Portrait(key, new Rect(r.x + inset, r.y + inset * 0.8f, r.width - inset * 2, r.height - inset * 2));
            if (ring != null) GUI.DrawTexture(r, ring, ScaleMode.StretchToFill, true);
        }

        /// <summary>Dark saturated colours (arcane purple, deep red) vanish on the navy panels: lift them toward white.</summary>
        static Color Readable(Color c)
        {
            float lum = 0.3f * c.r + 0.59f * c.g + 0.11f * c.b;
            if (lum >= 0.62f) return c;
            var o = Color.Lerp(c, Color.white, Mathf.Clamp01((0.62f - lum) / 0.62f) * 0.75f);
            o.a = c.a; return o;
        }

        void Label(Rect r, string s, GUIStyle st, Color c, TextAnchor a = TextAnchor.MiddleCenter, bool shadow = true)
        {
            c = Readable(c);
            st.alignment = a;
            if (shadow)
            {
                st.normal.textColor = new Color(0, 0, 0, c.a * 0.85f);
                Txt(r, s, st, 0, 1);   // drop shadow one font pixel down
            }
            st.normal.textColor = c;
            Txt(r, s, st);
        }

        /// <summary>Text with a 1px dark outline on all 8 sides (for text drawn straight over the playfield).</summary>
        void Outlined(Rect r, string s, GUIStyle st, Color c)
        {
            st.alignment = TextAnchor.MiddleCenter;
            st.normal.textColor = new Color(0.03f, 0.08f, 0.1f, c.a);
            for (int dx = -1; dx <= 1; dx++)
                for (int dy = -1; dy <= 1; dy++)
                    if (dx != 0 || dy != 0) Txt(r, s, st, dx, dy);
            st.normal.textColor = c;
            Txt(r, s, st);
        }

        /// <summary>Affinity shape icon (triangle / star / arrow) drawn in the HUD.</summary>
        void GlyphIcon(Affinity a, Rect r, float alpha = 1f)
        {
            var sp = SpriteFactory.Glyph(a);
            if (sp == null) return;
            var o = GUI.color; GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTexture(r, sp.texture, ScaleMode.ScaleToFit, true);
            GUI.color = o;
        }

        Vector2 WorldToGui(Vector2 world)
        {
            var c = g.Cam != null ? g.Cam : Camera.main;
            if (c == null) return new Vector2(-999, -999);
            Vector3 sp = c.WorldToScreenPoint(world);
            return new Vector2(sp.x / scale, (Screen.height - sp.y) / scale);
        }

        /// <summary>Draws the south-facing idle frame of a character (portrait).</summary>
        readonly System.Collections.Generic.Dictionary<string, Texture2D> portraitCache = new System.Collections.Generic.Dictionary<string, Texture2D>();
        void Portrait(string key, Rect r, float alpha = 1f)
        {
            if (!portraitCache.TryGetValue(key, out var tex))
            {
                tex = Resources.Load<Texture2D>($"Characters/{key}/idle");
                portraitCache[key] = tex;
            }
            if (tex == null) return;
            float fh = tex.height / 8f;
            var uv = new Rect(0f, (tex.height - 7f * fh) / tex.height, fh / tex.width, fh / tex.height);   // row 6 = south
            var o = GUI.color; GUI.color = new Color(1, 1, 1, alpha);
            GUI.DrawTextureWithTexCoords(r, tex, uv, true);
            GUI.color = o;
        }

        bool Button(Rect r, string label, bool enabled = true, bool red = false)
        {
            var e = Event.current;
            int idx = btnCounter++;
            bool focused = navAllowed && idx == focusIndex;
            if (focused) Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(Gold.r, Gold.g, Gold.b, 0.85f));
            bool over = r.Contains(e.mousePosition) || focused;
            bool down = over && UnityEngine.InputSystem.Mouse.current != null && UnityEngine.InputSystem.Mouse.current.leftButton.isPressed;
            Texture2D t = !enabled ? btnDisabled : red ? (over ? btnRedHover : btnRed) : down ? btnPressed : over ? btnHover : btnNormal;
            Nine(t, r, 12, Mathf.Min(1.6f, r.height / 38f));
            var lr = down && enabled ? new Rect(r.x, r.y + 2, r.width, r.height) : r;
            Label(lr, label, btnTxt, enabled ? Color.white : new Color(0.85f, 0.87f, 0.88f));
            bool clicked = enabled && GUI.Button(r, GUIContent.none, GUIStyle.none);
            if (!clicked && focused && confirmPending && enabled) { confirmPending = false; clicked = true; }
            if (clicked) Audio.Play("sfx_click", 0.7f, 0.02f);
            return clicked;
        }

        // ---------- main ----------
        Texture2D vignette;
        static Texture2D MakeVignette()
        {
            const int N = 64;
            var t = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;
                    float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d));
                    t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            t.Apply();
            return t;
        }

        void OnGUI()
        {
            if (g == null) return;
            Styles();
            // boss mood: soft colour wash + dark vignette over the world, under the HUD
            if (g.BossMood > 0.01f && Event.current.type == EventType.Repaint)
            {
                var keep = GUI.color; var km = GUI.matrix; GUI.matrix = Matrix4x4.identity;
                float m = g.BossMood;
                var mc = g.MoodColor;
                GUI.color = new Color(mc.r, mc.g, mc.b, 0.13f * m);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
                if (vignette == null) vignette = MakeVignette();
                GUI.color = new Color(0.05f, 0.02f, 0.08f, 0.75f * m);
                GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), vignette);
                GUI.color = keep; GUI.matrix = km;
            }
            // INTEGER scale whenever possible so pixel frames and text stay crisp
            // (1080p -> 2x, 1440p -> 2x, 4K -> 4x, 720p -> 1x). Virtual height then lands in 540..800.
            float si = Mathf.Max(1f, Mathf.Floor(Screen.height / 540f) + Settings.UiSize);
            scale = Screen.height / si > 800f ? Screen.height / 600f * (1f + 0.2f * Settings.UiSize) : si;
            vs = new Vector2(Screen.width / scale, Screen.height / scale);
            H = vs.y;
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));

            if (Event.current.type == EventType.Repaint)
            {
                DrawFloatTexts();
                if (g.State != GameState.Menu && g.Player != null) DrawHud();
            }

            // ---- focus navigation (menus, pause, game over, settings) ----
            var ev = Event.current;
            string ctx = g.State + "|" + settingsOpen + "|" + controlsPage;
            if (ctx != focusContext) { focusContext = ctx; focusIndex = -1; confirmPending = false; if (g.State != GameState.Over) nameFocused = false; }
            navAllowed = g.State == GameState.Menu || g.State == GameState.Paused || g.State == GameState.Over || settingsOpen;
            bool typing = GUI.GetNameOfFocusedControl() == "name";
            if (navAllowed && rebinding < 0 && ev.type == EventType.KeyDown)
            {
                var kc = ev.keyCode;
                int dir = kc == KeyCode.UpArrow || (!typing && kc == KeyCode.W) ? -1 : kc == KeyCode.DownArrow || kc == KeyCode.Tab || (!typing && kc == KeyCode.S) ? 1 : 0;
                if (dir != 0 && lastBtnCount > 0)
                {
                    focusIndex = focusIndex < 0 ? (dir > 0 ? 0 : lastBtnCount - 1) : (focusIndex + dir + lastBtnCount) % lastBtnCount;
                    Audio.Play("sfx_click", 0.35f, 0.02f, 0.03f, 1.4f);
                    ev.Use();
                }
                else if ((kc == KeyCode.Return || kc == KeyCode.KeypadEnter) && focusIndex >= 0) { confirmPending = true; ev.Use(); }
            }
            MenuFocusActive = navAllowed && focusIndex >= 0;
            btnCounter = 0;

            if (settingsOpen && (g.State == GameState.Menu || g.State == GameState.Paused)) { SettingsScreen(); EndButtons(); return; }
            settingsOpen = false;

            switch (g.State)
            {
                case GameState.Menu: Menu(); break;
                case GameState.Upgrade: UpgradeScreen(); break;
                case GameState.SkillTree: TreeScreen(); break;
                case GameState.Paused: Popup("PAUSED", "Esc / P to resume", "RESUME", g.TogglePause); break;
                case GameState.Over:
                    GameOverScreen();
                    RecordEntry();
                    break;
            }
            if (g.State != GameState.Play) CreditLine();
            EndButtons();
        }

        public const string AuthorName = "Sitvikorn Chankhem";
        public const string AuthorId = "1690704968";
        public const string AuthorCourse = "GI161  Sec 229A";

        /// <summary>Author credit, shown in the top-left corner of every menu / pause / game-over screen.</summary>
        void CreditLine()
        {
            Label(new Rect(10, 6, 520, 18), "BEACH PARTY SWARM  by " + AuthorName + "  ·  " + AuthorId + "  ·  " + AuthorCourse, small, new Color(1f, 1f, 1f, 0.92f), TextAnchor.MiddleLeft);
        }

        void DrawCredits(Rect r)
        {
            Panel(r, 0.6f);
            Label(new Rect(r.x, r.y + 16, r.width, 24), "CREDITS", txt, Magenta);
            string[] lines =
            {
                "BEACH PARTY SWARM",
                "",
                "Created by",
                AuthorName,
                "Student ID " + AuthorId,
                AuthorCourse,
                "",
                "Game design · code · art direction",
                AuthorName,
            };
            for (int i = 0; i < lines.Length; i++)
            {
                bool name = lines[i] == AuthorName;
                bool head = i == 0;
                Label(new Rect(r.x + 10, r.y + 44 + i * 17, r.width - 20, 17), lines[i], small,
                      head ? Gold : name ? Cyan : Text);
            }
        }

        void DrawFloatTexts()
        {
            var cam = Camera.main;
            if (cam == null) return;
            foreach (var e in g.Effects)
            {
                if (!(e is FloatText f) || f.Dead) continue;
                Vector3 sp = cam.WorldToScreenPoint(f.Pos);
                float x = sp.x / scale, y = (Screen.height - sp.y) / scale;
                var c = f.TextColor; c.a = f.Alpha;
                small.fontSize = f.Size;
                Outlined(new Rect(x - 60, y - 10, 120, 20), f.Text, small, c);
            }
            small.fontSize = 12;
        }

        void DrawHud()
        {
            var p = g.Player;
            float W = vs.x;

            // --- player: round portrait + hp bar ---
            var av = new Rect(8, 6, 84, 84);
            RoundPortrait(p.Form.Name, av);

            var hb = new Rect(av.xMax + 4, 18, 230, 32);
            float f = Mathf.Clamp01(p.Hp / p.MaxHp);
            var fill = Bar(hb, f, HpRed, false, ghostHp);
            if (hpFlash > 0f) Box(new Rect(fill.x, fill.y, fill.width * f, fill.height), new Color(1f, 1f, 1f, 0.8f));
            if (f < 0.3f)
            {
                // low HP: hatched fill (readable without colour) + slow pulse if flashing is allowed
                for (float x = fill.x; x < fill.x + fill.width * f; x += 6f) Box(new Rect(x, fill.y, 2f, fill.height), new Color(0f, 0f, 0f, 0.35f));
                if (Settings.Flashing)
                {
                    float a = 0.12f + 0.12f * Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f);
                    Box(new Rect(0, 0, vs.x, 6), new Color(1f, 0.2f, 0.2f, a));
                    Box(new Rect(0, H - 6, vs.x, 6), new Color(1f, 0.2f, 0.2f, a));
                    Box(new Rect(0, 0, 6, H), new Color(1f, 0.2f, 0.2f, a));
                    Box(new Rect(vs.x - 6, 0, 6, H), new Color(1f, 0.2f, 0.2f, a));
                }
            }
            Label(new Rect(hb.x + 4, hb.yMax, hb.width, 18), $"HP {Mathf.CeilToInt(p.Hp)} / {Mathf.CeilToInt(p.MaxHp)}", small, Text, TextAnchor.UpperLeft);


            // --- score + combo (top right) ---
            var sc = new Rect(W - 8 - 150, 8, 150, 46);
            Nine(scoreT, sc, 12, 1.4f);
            txt.fontSize = 18;
            displayScore = g.Score < displayScore ? g.Score : Mathf.Lerp(displayScore, g.Score, 1f - Mathf.Exp(-Time.unscaledDeltaTime * 12f));
            if (g.Score - displayScore < 1f) displayScore = g.Score;
            Label(sc, Mathf.RoundToInt(displayScore).ToString("N0"), txt, Text);
            txt.fontSize = 15;
            var cb = new Rect(W - 8 - 84, sc.yMax + 4, 84, 44);
            var cbDraw = Scaled(cb, Punch(comboPunch, 0.15f));
            if (comboBreak > 0f) cbDraw.x += Mathf.Sin(comboBreak * 60f) * 4f * (comboBreak / 0.35f);
            Nine(scoreT, cbDraw, 12, 1.2f, comboBreak > 0f ? new Color(1f, 0.55f, 0.55f, 1f) : g.Combo > 1 ? Color.white : new Color(1, 1, 1, 0.6f));
            Label(cbDraw, comboBreak > 0f ? "BREAK" : "x" + g.Combo, txt, comboBreak > 0f ? Aff.Hex("#ff8a8a") : g.Combo > 1 ? Gold : Color.white);
            var crr = new Rect(W - 208, cb.yMax + 2, 200, 18);
            txt.fontSize = credPunch > 0f ? 18 : 15;
            Label(crr, Mathf.Max(0, g.Credits - inFlight).ToString("N0") + " CR", txt, Gold, TextAnchor.UpperRight);
            txt.fontSize = 15;
            creditTarget = new Vector2(crr.xMax - 70, crr.center.y);
            DrawFlyers();

            // --- boss bar (top centre) ---
            var bs = g.CurrentBoss;
            if (bs != null && !bs.Dead)
            {
                float bw = Mathf.Min(420f, W - 2 * 330f);
                if (bw < 220f) bw = 220f;
                var bp = new Rect(W / 2 - (bw + 64) / 2, 8, 64, 64);
                var bb = new Rect(bp.xMax + 4, 26, bw, 30);
                var bc = bs.Color; bc.a = 1f;
                Bar(bb, Mathf.Clamp01(bs.Hp / bs.MaxHp), bc);
                RoundPortrait(bs.ArtKey, bp);
                GlyphIcon(bs.Affinity, new Rect(bp.xMax - 22, bp.yMax - 22, 22, 22));   // what the boss is weak to NOW
                Label(new Rect(bb.x, bb.y - 18, bb.width, 18), bs.PhaseIndex > 1 ? bs.BossName + "   ·   PHASE " + bs.PhaseIndex : bs.BossName, small, bs.PhaseIndex == 3 ? Aff.Hex("#ff4f6a") : bs.Color);
                // NEXT > [shape] 3s
                int secs = Mathf.CeilToInt(Mathf.Max(0f, bs.ShiftIn));
                var nr = new Rect(bb.xMax - 96, bb.yMax + 1, 96, 20);
                Label(new Rect(nr.x, nr.y, 44, 20), "NEXT", small, Text, TextAnchor.MiddleRight);
                GlyphIcon(bs.Next, new Rect(nr.x + 48, nr.y + 1, 18, 18));
                Label(new Rect(nr.x + 70, nr.y, 26, 20), secs + "s", small, bs.ShiftIn < 1.2f ? Gold : Text, TextAnchor.MiddleLeft);

                // telegraph ABOVE the boss (where the player is looking)
                var head = WorldToGui(bs.Pos + Vector2.up * (bs.DisplayHeight * 0.5f + U.P(62f)));
                bool urgent = bs.ShiftIn < 1.2f;
                float pulse = urgent && Settings.Flashing ? 1f + 0.18f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 2.5f)) : urgent ? 1.15f : 1f;   // <= 2.5 pulses/s
                float gs = 30f * pulse;
                var gr = new Rect(head.x - gs / 2f, head.y - gs / 2f, gs, gs);
                Box(new Rect(gr.x - 3, gr.y - 3, gr.width + 6, gr.height + 6), new Color(0.03f, 0.1f, 0.13f, 0.75f));
                GlyphIcon(bs.Next, gr, urgent ? 1f : 0.85f);
                float frac = Mathf.Clamp01(bs.ShiftIn / Mathf.Max(0.1f, bs.ShiftEvery));
                var cd = new Rect(head.x - 20, gr.yMax + 5, 40, 5);
                Box(cd, new Color(0, 0, 0, 0.6f));
                Box(new Rect(cd.x, cd.y, cd.width * frac, cd.height), urgent ? Gold : Color.white);
            }

            // --- form slots (bottom centre) ---
            float isz = 62f, gap = 12f, total = isz * 3 + gap * 2;
            float slotY = H - isz - 10;
            for (int i = 0; i < 3; i++)
            {
                var fm = p.Forms[i];
                bool active = i == p.FormIndex;
                var r = new Rect(W / 2 - total / 2 + i * (isz + gap), slotY, isz, isz);
                if (active) { r.y -= 6; Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(fm.Color.r, fm.Color.g, fm.Color.b, 0.6f)); }
                var bossNow = g.CurrentBoss;
                if (bossNow != null && !bossNow.Dead && bossNow.ShiftIn < 1.5f && bossNow.Next == fm.Key)
                {
                    float a = Settings.Flashing ? 0.45f + 0.45f * Mathf.Abs(Mathf.Sin(Time.time * Mathf.PI * 2.5f)) : 0.8f;
                    Box(new Rect(r.x - 7, r.y - 7, r.width + 14, r.height + 14), new Color(Gold.r, Gold.g, Gold.b, a));
                }
                Slot(r, active ? Color.white : new Color(0.7f, 0.7f, 0.75f, 0.85f));
                Portrait(fm.Name, new Rect(r.x + 10, r.y + 8, r.width - 20, r.height - 20), active ? 1f : 0.55f);
                float ready = Mathf.Clamp01(fm.SpecialReady);
                if (ready < 1f) Box(new Rect(r.x + 12, r.y + 12, r.width - 24, (r.height - 24) * (1f - ready)), new Color(0, 0, 0, 0.5f));
                else if (active) Outlined(new Rect(r.x, r.yMax - 17, r.width, 14), "READY", small, Gold);
                Label(new Rect(r.x + 7, r.y + 5, 14, 14), (i + 1).ToString(), small, Text, TextAnchor.UpperLeft);
                GlyphIcon(fm.Key, new Rect(r.xMax - 22, r.y + 4, 18, 18), active ? 1f : 0.7f);
            }

            // --- overdrive meter (above the form slots) ---
            {
                var ob = new Rect(W / 2 - 130, slotY - 32, 260, 18);
                if (p.Overdrive)
                {
                    float t = p.OverdriveTime / Player.OverdriveDuration;
                    Bar(ob, t, Color.Lerp(Gold, Magenta, Mathf.PingPong(Time.time * 4f, 1f)), true);
                    Label(new Rect(ob.x, ob.y - 18, ob.width, 16), "OVERDRIVE  -  ALL COLOURS HIT WEAK", small, Gold);
                }
                else
                {
                    Bar(ob, p.Charge, p.Charge >= 1f ? Gold : new Color(Gold.r, Gold.g, Gold.b, 0.6f), true);
                    if (p.Charge >= 1f && Mathf.Repeat(Time.unscaledTime, 0.8f) < 0.55f)
                        Label(new Rect(ob.x, ob.y - 18, ob.width, 16), "PRESS  R  -  OVERDRIVE", small, Gold);
                }
                if (p.SwapStrike > 0f)
                    Label(new Rect(ob.x, ob.y - 36, ob.width, 16), "SWAP STRIKE  x1.5", small, p.Color);
            }

            // --- wave label (top centre; the boss bar takes this spot on boss waves) ---
            if (g.CurrentBoss == null || g.CurrentBoss.Dead)
            {
                var wr2 = new Rect(W / 2 - 70, 8, 140, 34);
                Nine(scoreT, wr2, 12, 1.1f);
                Label(wr2, "WAVE " + g.Wave, txt, Text);
            }

            // --- player pip: current form shape + special cooldown + mini HP when hurt (in the eye-line) ---
            {
                var feet = WorldToGui(p.Pos - Vector2.up * (U.P(30f)));
                float ready = Mathf.Clamp01(p.Form.SpecialReady);
                GlyphIcon(p.Form.Key, new Rect(feet.x - 30, feet.y - 2, 12, 12), 0.95f);
                var cdb = new Rect(feet.x - 15, feet.y + 2, 40, 4);
                Box(cdb, new Color(0, 0, 0, 0.55f));
                Box(new Rect(cdb.x, cdb.y, cdb.width * ready, cdb.height), ready >= 1f ? Gold : new Color(1, 1, 1, 0.7f));
                if (f < 0.5f)
                {
                    var hpb = new Rect(feet.x - 15, feet.y + 8, 40, 4);
                    Box(hpb, new Color(0, 0, 0, 0.55f));
                    Box(new Rect(hpb.x, hpb.y, hpb.width * f, hpb.height), HpRed);
                }
            }

            // --- wave banner: upper third, slides in, never over the player ---
            if (g.Banner > 0f && g.State == GameState.Play)
            {
                float a = Mathf.Min(1f, g.Banner);
                float slide = Mathf.Clamp01((2f - g.Banner) / 0.2f);          // first ~0.2 s eases in
                float yy = H * 0.2f - 20f * (1f - slide * (2f - slide));
                Outlined(new Rect(0, yy, W, 60), g.BannerText, big, new Color(Text.r, Text.g, Text.b, a));
            }
        }

        // ---------------- MAIN MENU (animated beach video behind a right-hand menu column) ----------------
        UnityEngine.Video.VideoPlayer menuVideo;
        RenderTexture menuRT, menuShown;     // menuShown only changes when a real frame arrives
        int sidePanel;                       // 0 none, 1 leaderboard, 2 controls help, 3 credits
        Texture2D logoTex;
        bool videoReady;                     // latched once the first frame arrives (frame resets to 0 on every loop!)

        void EnsureMenuVideo()
        {
            if (menuVideo != null) return;
            var go = new GameObject("MenuVideo");
            go.transform.SetParent(transform, false);
            menuRT = new RenderTexture(1216, 832, 0) { name = "MenuVideoRT" };
            menuVideo = go.AddComponent<UnityEngine.Video.VideoPlayer>();
            menuVideo.playOnAwake = false;
            menuVideo.source = UnityEngine.Video.VideoSource.Url;
            // StreamingAssets + URL works for both Windows and WebGL builds
            menuVideo.url = System.IO.Path.Combine(Application.streamingAssetsPath, "menu_bg.mp4");
            menuVideo.isLooping = true;
            menuVideo.renderMode = UnityEngine.Video.VideoRenderMode.RenderTexture;
            menuVideo.targetTexture = menuRT;
            menuVideo.audioOutputMode = UnityEngine.Video.VideoAudioOutputMode.None;
            menuVideo.skipOnDrop = true;
            menuVideo.waitForFirstFrame = true;
            menuVideo.sendFrameReadyEvents = true;
            // VideoPlayer briefly clears its target texture when the clip loops (the "blue flash").
            // So we copy each finished frame into a second texture and only ever draw that copy:
            // during the loop restart no frame is ready, nothing is copied, the last frame stays on screen.
            menuShown = new RenderTexture(1216, 832, 0) { name = "MenuVideoShown" };
            menuVideo.frameReady += (vp, idx) =>
            {
                Graphics.Blit(menuRT, menuShown);
                videoReady = true;
            };
            menuVideo.Prepare();
        }

        Texture2D menuCover; bool coverTried;
        Texture2D MenuCover()
        {
            if (!coverTried)
            {
                coverTried = true;
                menuCover = Resources.Load<Texture2D>("UI/menu_cover");
                if (menuCover != null) { menuCover.filterMode = FilterMode.Bilinear; menuCover.wrapMode = TextureWrapMode.Clamp; }
            }
            return menuCover;
        }

        void UpdateMenuVideo()
        {
            if (g == null) return;
            if (MenuCover() != null) return;          // static key art replaces the video
            EnsureMenuVideo();
            bool want = g.State == GameState.Menu;
            if (want && !menuVideo.isPlaying) menuVideo.Play();
            else if (!want && menuVideo.isPlaying) menuVideo.Pause();
        }

        Texture2D menuGrad;
        void Menu()
        {
            float W = vs.x;

            // background video (cover the screen, crop the overflow); fallback colour until it is ready
            if (Event.current.type == EventType.Repaint)
            {
                var cov = MenuCover();
                if (cov != null)
                {
                    // fill the height; crop any overflow from the right
                    float iw = H * cov.width / (float)cov.height;
                    if (iw < W) GUI.DrawTexture(new Rect(0, 0, W, H), cov, ScaleMode.ScaleAndCrop, false);
                    else
                    {
                        // keep the LEFT edge (pink-haired girl uncropped); the overflow is cut from the blurred right side
                        GUI.DrawTextureWithTexCoords(new Rect(0, 0, W, H), cov, new Rect(0f, 0f, W / iw, 1f), false);
                    }
                }
                else if (videoReady && menuShown != null) GUI.DrawTexture(new Rect(0, 0, W, H), menuShown, ScaleMode.ScaleAndCrop, false);
                else Box(new Rect(0, 0, W, H), Aff.Hex("#0e5f7a"));
            }

            // soft darkening on the right so the menu reads over the bright sea/sand
            // one smooth horizontal gradient texture (stacked boxes made visible vertical bands)
            if (menuGrad == null)
            {
                menuGrad = new Texture2D(256, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
                for (int x = 0; x < 256; x++)
                {
                    float t = x / 255f;
                    menuGrad.SetPixel(x, 0, new Color(0.02f, 0.08f, 0.11f, 0.5f * t * t * (3f - 2f * t)));
                }
                menuGrad.Apply();
            }
            if (Event.current.type == EventType.Repaint)
                GUI.DrawTexture(new Rect(W * 0.5f, 0, W * 0.5f, H), menuGrad, ScaleMode.StretchToFill, true);

            // ---- menu column (right side; the character lies on the left of the video) ----
            // ---- game logo: above the menu column on the right, so the mascot on the left stays clear ----
            if (logoTex == null) { logoTex = Resources.Load<Texture2D>("UI/logo"); if (logoTex != null) logoTex.filterMode = FilterMode.Bilinear; }
            const float winW = 340f, winH = 480f;
            float winCx = W - 28f - winW / 2f;
            float lw = 0f, lh = 0f;
            if (logoTex != null)
            {
                lw = Mathf.Min(400f, W * 0.32f);
                lh = lw * logoTex.height / logoTex.width;
                float maxLh = H - winH - 40f;                       // keep the window + hint on screen
                if (lh > maxLh) { lh = Mathf.Max(60f, maxLh); lw = lh * logoTex.width / logoTex.height; }
            }
            var wr = new Rect(W - winW - 28, Mathf.Max(12f, lh > 0 ? lh + 8f : H / 2 - 220), winW, winH);
            if (logoTex != null)
            {
                float bob = Mathf.Sin(Time.unscaledTime * 1.6f) * 3f;
                float tilt = Mathf.Sin(Time.unscaledTime * 0.9f) * 1.2f;
                float lx = Mathf.Min(winCx - lw / 2f, W - lw - 8f);
                var lr = new Rect(lx, 4f + bob, lw, lh);
                var m0 = GUI.matrix;
                GUI.matrix = m0 * Matrix4x4.TRS(new Vector3(lr.center.x, lr.center.y, 0f), Quaternion.Euler(0, 0, tilt), Vector3.one) * Matrix4x4.TRS(new Vector3(-lr.center.x, -lr.center.y, 0f), Quaternion.identity, Vector3.one);
                GUI.DrawTexture(lr, logoTex, ScaleMode.ScaleToFit, true);
                GUI.matrix = m0;
            }

            Panel(wr, 1f);
            Label(new Rect(wr.x + 30, wr.y + 34, wr.width - 60, 40), "Match your form to the enemy's shape.\nWrong form = 25% damage.", small, Dim);

            float bx = wr.x + 56, bw = wr.width - 112, by = wr.y + 88, bh = 42, step = 50;
            if (sidePanel == 0)
            {
                if (Button(new Rect(bx, by, bw, bh), "START", true, true)) g.StartGame();
                if (Button(new Rect(bx, by + step, bw, bh), "SUMMER TREE")) g.OpenSkillTree();
                if (Button(new Rect(bx, by + step * 2, bw, bh), "TOP SPLASHERS")) sidePanel = 1;
                if (Button(new Rect(bx, by + step * 3, bw, bh), "CONTROLS")) sidePanel = 2;
                if (Button(new Rect(bx, by + step * 4, bw, bh), "SETTINGS")) settingsOpen = true;
                if (Button(new Rect(bx, by + step * 5, bw, bh), "CREDITS")) sidePanel = 3;
                Label(new Rect(wr.x, by + step * 6 + 6, wr.width, 26), "BEST  " + g.Best.ToString("N0"), txt, Gold);
                if (SkillTree.Shards > 0) Label(new Rect(wr.x, by + step * 6 + 32, wr.width, 20), SkillTree.Shards + " SHARDS to spend", small, Magenta);
            }
            else
            {
                // scores / controls are shown INSIDE the column, so the character art is never covered
                var inner = new Rect(wr.x + 18, wr.y + 78, wr.width - 36, wr.height - 150);
                if (sidePanel == 1) DrawLeaderboard(inner);
                else if (sidePanel == 3) DrawCredits(inner);
                else
                {
                    Panel(inner, 0.45f);
                    string[] lines =
                    {
                        $"{Settings.KeyName(Settings.Up)}{Settings.KeyName(Settings.Left)}{Settings.KeyName(Settings.Down)}{Settings.KeyName(Settings.Right)} / arrows  move",
                        "Mouse  aim + hold to attack",
                        $"{Settings.KeyName(Settings.Form1)} {Settings.KeyName(Settings.Form2)} {Settings.KeyName(Settings.Form3)} / {Settings.KeyName(Settings.PrevForm)} {Settings.KeyName(Settings.NextForm)} / wheel  swap",
                        $"{Settings.KeyName(Settings.Special)} / right-click  special",
                        $"{Settings.KeyName(Settings.Overdrive)} / middle-click  OVERDRIVE",
                        $"Esc / {Settings.KeyName(Settings.Pause)} pause · M music · N sound",
                    };
                    for (int i = 0; i < lines.Length; i++) Label(new Rect(inner.x + 22, inner.y + 18 + i * 22, inner.width - 40, 20), lines[i], small, Text, TextAnchor.MiddleLeft);
                    string[] info = { "BLADE  parry · Alpha Strike", "ARCANE  orb · Nova", "RANGER  triple shot · Homing" };
                    for (int i = 0; i < 3; i++)
                    {
                        GlyphIcon(Aff.All[i], new Rect(inner.x + 22, inner.y + 162 + i * 24, 18, 18));
                        Label(new Rect(inner.x + 46, inner.y + 160 + i * 24, inner.width - 64, 22), info[i], small, Aff.Col(Aff.All[i]), TextAnchor.MiddleLeft);
                    }
                }
                if (Button(new Rect(bx, wr.yMax - 64, bw, bh), "BACK")) sidePanel = 0;
            }

            // ---- bottom-left: quit + quick audio toggles; bottom hint under the column ----
#if UNITY_WEBGL && !UNITY_EDITOR
            MuteButtons(new Vector2(14, H - 52));                 // no QUIT in the browser (Application.Quit does nothing there)
#else
            if (Button(new Rect(14, H - 52, 96, 38), "QUIT")) Application.Quit();
            MuteButtons(new Vector2(118, H - 52));
#endif
            Outlined(new Rect(wr.x - 60, Mathf.Min(H - 26, wr.yMax + 4), wr.width + 60, 20), "Enter to start  ·  ENDLESS mode", small, Text);
        }

        void DrawLeaderboard(Rect r)
        {
            Panel(r, 0.6f);
            Label(new Rect(r.x, r.y + 28, r.width, 22), "TOP SPLASHERS", txt, Magenta);
            var list = Leaderboard.Entries;
            if (list.Count == 0)
            {
                Label(new Rect(r.x, r.y + 60, r.width, 40), "No runs yet.\nBe the first.", small, Dim);
                return;
            }
            int fit = Mathf.Max(1, Mathf.FloorToInt((r.height - 84f) / 24f));
            for (int i = 0; i < list.Count && i < Leaderboard.Max && i < fit; i++)
            {
                var e = list[i];
                float y = r.y + 56 + i * 24;
                var c = i == 0 ? Gold : i < 3 ? Cyan : Text;
                if (i % 2 == 0) Box(new Rect(r.x + 30, y, r.width - 60, 23), new Color(1, 1, 1, 0.06f));
                Label(new Rect(r.x + 34, y, 26, 23), (i + 1).ToString(), small, Dim, TextAnchor.MiddleLeft);
                Label(new Rect(r.x + 54, y, 100, 23), e.name, small, c, TextAnchor.MiddleLeft);
                Label(new Rect(r.x + 150, y, 50, 23), "W" + e.wave, small, Dim, TextAnchor.MiddleLeft);
                Label(new Rect(r.x + 150, y, r.width - 184, 23), e.score.ToString(), small, c, TextAnchor.MiddleRight);
            }
        }

        string nameBuffer;
        GUIStyle fieldStyle;
        bool nameFocused;

        void RecordEntry()
        {
            float W = vs.x;
            var r = new Rect(W / 2 - 210, H / 2 + 150 + 6, 420, 128);
            if (r.yMax > H - 2) r.y = H - 2 - r.height;
            Panel(r, 0.55f);

            // shards earned + way into the skill tree
            Label(new Rect(r.x + 20, r.y + 82, 220, 28), $"+{g.LastShards} SHARDS   (total {SkillTree.Shards})", txt, Magenta, TextAnchor.MiddleLeft);
            if (Button(new Rect(r.xMax - 176, r.y + 78, 158, 34), "SUMMER TREE")) g.OpenSkillTree();

            if (g.LastRank < 0)
            {
                Label(new Rect(r.x, r.y + 14, r.width, 50), $"Best {g.Best}   ·   not in the top {Leaderboard.Max} this time", txt, Dim);
                return;
            }
            Label(new Rect(r.x, r.y + 12, r.width, 22), $"NEW RECORD  #{g.LastRank + 1}", txt, Gold);
            if (nameBuffer == null) nameBuffer = g.PlayerName;
            Label(new Rect(r.x + 24, r.y + 42, 70, 24), "NAME", small, Dim, TextAnchor.MiddleLeft);
            var fr = new Rect(r.x + 80, r.y + 38, r.width - 104, 32);
            Nine(inputT, fr, 8, 6, fr.height / 17f, Color.white);
            if (fieldStyle == null) fieldStyle = new GUIStyle(GUI.skin.label) { font = pixelFont, fontSize = 20, fontStyle = FontStyle.Normal, alignment = TextAnchor.MiddleLeft, padding = new RectOffset(10, 6, 0, 0) };
            fieldStyle.normal.textColor = Color.white; fieldStyle.focused.textColor = Color.white; fieldStyle.hover.textColor = Color.white;
            GUI.SetNextControlName("name");
            if (!nameFocused) { GUI.FocusControl("name"); nameFocused = true; }
            string edited = GUI.TextField(new Rect(fr.x + 4, fr.y + 5, fr.width - 8, fr.height - 10), nameBuffer, 12, fieldStyle);
            if (edited != nameBuffer)
            {
                nameBuffer = edited;
                g.SetPlayerName(edited);
            }
        }

        void UpgradeScreen()
        {
            float W = vs.x;
            Box(new Rect(0, 0, W, H), Shade);
            Label(new Rect(0, 60, W, 50), $"WAVE {g.Wave} CLEARED", big, Text);
            Label(new Rect(0, 110, W, 24), "Choose an upgrade  (1 / 2 / 3 or click)", txt, Dim);

            int n = g.Offer.Count;
            float cw = 129 * 1.55f, ch = 154 * 1.55f, gap = 24;
            float total = n * cw + (n - 1) * gap;
            for (int i = 0; i < n; i++)
            {
                var u = g.Offer[i];
                var r = new Rect(W / 2 - total / 2 + i * (cw + gap), 170, cw, ch);
                bool over = r.Contains(Event.current.mousePosition);
                if (over && !g.UpgradeInputLocked) r.y -= 8;
                if (over) Box(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8), new Color(u.Color.r, u.Color.g, u.Color.b, 0.55f));
                Panel(r, 0.75f);
                // text stays inside the bamboo frame and clear of the corner flowers/leaves
                const float inset = 22f;
                // fixed rows, top to bottom, none of them share space: number | title | description | level
                Label(new Rect(r.x, r.y + 18, r.width, 20), (i + 1).ToString(), txt, Dim);
                if (u.FormIndex >= 0) GlyphIcon((Affinity)u.FormIndex, new Rect(r.center.x + 14, r.y + 19, 18, 18));
                Box(new Rect(r.x + inset, r.y + 44, r.width - inset * 2, 3), u.Color);
                txt.fontSize = 15; txt.wordWrap = true;
                Label(new Rect(r.x + inset, r.y + 52, r.width - inset * 2, 44), u.Title, txt, u.Color);
                txt.fontSize = 15; txt.wordWrap = false;
                small.fontSize = 14;
                Label(new Rect(r.x + inset - 6, r.y + 100, r.width - inset * 2 + 12, ch - 100 - 44), u.Desc, small, Text, TextAnchor.UpperCenter);
                small.fontSize = 12;
                int lv = u.Level(g.Player);
                string lvText = lv > 0 ? $"LV {lv} > {lv + 1}" + (u.MaxStacks < 100 ? $"  (max {u.MaxStacks})" : "") : "NEW!";
                Box(new Rect(r.x + inset, r.y + ch - 42, r.width - inset * 2, 1), new Color(1f, 1f, 1f, 0.18f));
                Label(new Rect(r.x + inset, r.y + ch - 38, r.width - inset * 2, 18), lvText, small, lv > 0 ? Gold : Cyan);
                if (g.UpgradeInputLocked) Box(r, new Color(0f, 0f, 0f, 0.25f));
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) g.ChooseUpgrade(i);
            }
            if (n == 0)
            {
                Label(new Rect(0, 230, W, 30), "Every upgrade is maxed out.", txt, Gold);
                if (Button(new Rect(W / 2 - 80, 280, 160, 40), "CONTINUE")) g.ContinueFromBreak();
            }

            // ---- shop ----
            float sy = 170 + ch + 14, sw = 196, sh = 84, sg = 10;
            int m = g.Shop.Count;
            float stotal = m * sw + (m - 1) * sg;
            Label(new Rect(0, sy - 2, W, 16), "TIKI BAR  (keys 4 5 6 7)", small, Dim);
            for (int i = 0; i < m; i++)
            {
                var it = g.Shop[i];
                var r = new Rect(W / 2 - stotal / 2 + i * (sw + sg), sy + 16, sw, sh);
                bool ok = it.CanBuy(g), avail = it.Available(g);
                bool over = r.Contains(Event.current.mousePosition);
                if (over && ok) Box(new Rect(r.x - 3, r.y - 3, r.width + 6, r.height + 6), new Color(it.Color.r, it.Color.g, it.Color.b, 0.55f));
                Card(r, ok ? Color.white : new Color(0.65f, 0.65f, 0.7f, 1f));
                // insets keep the text off the bamboo and the leaves in the bottom-right corner
                Label(new Rect(r.x + 22, r.y + 14, r.width - 44, 18), $"{i + 4}  {it.Title}", small, ok ? it.Color : Dim, TextAnchor.MiddleLeft);
                Label(new Rect(r.x + 22, r.y + 32, r.width - 44, 30), it.Desc, small, avail ? Text : Dim, TextAnchor.UpperLeft);
                Label(new Rect(r.x + 22, r.y + sh - 28, r.width - 62, 16), avail ? it.Price + " CR" : "—", small, g.Credits >= it.Price ? Gold : Aff.Hex("#ff4f6a"), TextAnchor.MiddleRight);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none)) g.BuyItem(i);
            }
        }

        // ---------------- NEURAL TREE (permanent skills) ----------------
        static readonly string[] BranchNames = { "BLADE", "ARCANE", "RANGER", "CORE" };

        // ---------------- SUMMER TREE: radial skill web (Graph + BFS) ----------------
        Vector2 treePan;
        float treeZoom = 0.6f;
        bool treeDragging, treeInit;
        Vector2 treeDownPos;
        int treeHover = -1;

        Vector2 WebToScreen(Vector2 p, Vector2 center) => center + treePan + p * treeZoom;

        void Line(Vector2 a, Vector2 b, float w, Color c)
        {
            var d = b - a; float len = d.magnitude;
            if (len < 0.5f) return;
            float ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
            var m = GUI.matrix; var oc = GUI.color;
            GUI.matrix = m * Matrix4x4.TRS(new Vector3(a.x, a.y, 0f), Quaternion.Euler(0f, 0f, ang), Vector3.one);
            GUI.color = c;
            GUI.DrawTexture(new Rect(0f, -w / 2f, len, w), white);
            GUI.matrix = m; GUI.color = oc;
        }

        void Disc(Vector2 c, float r, Color col)
        {
            var o = GUI.color; GUI.color = col;
            GUI.DrawTexture(new Rect(c.x - r, c.y - r, r * 2f, r * 2f), SpriteFactory.Circle.texture, ScaleMode.StretchToFill, true);
            GUI.color = o;
        }

        static float NodeRadius(WebNode n) =>
            n.Kind == WebKind.Keystone ? 19f : n.Kind == WebKind.Notable ? 14f : n.Kind == WebKind.Root ? 17f : n.Kind == WebKind.Ring ? 11f : 9f;

        void TreeScreen()
        {
            SkillWeb.Ensure();
            var G = SkillWeb.G;
            float W = vs.x;
            var ev = Event.current;
            var center = new Vector2(W / 2f, (H + 40f) / 2f);
            if (!treeInit) { treeInit = true; treeZoom = Mathf.Clamp((H - 150f) / 1450f * 1.25f, 0.3f, 1.2f); treePan = Vector2.zero; }
            float nodeScale = Mathf.Clamp(treeZoom * 1.4f, 0.75f, 1.6f);

            // ---- input: drag to pan, wheel to zoom (around the cursor), click to buy ----
            var viewRect = new Rect(0, 70, W, H - 70 - 60);
            bool inView = viewRect.Contains(ev.mousePosition);
            if (ev.type == EventType.ScrollWheel && inView)
            {
                float nz = Mathf.Clamp(treeZoom * (1f - ev.delta.y * 0.08f), 0.3f, 2.2f);
                var mouseRel = ev.mousePosition - center - treePan;
                treePan += mouseRel - mouseRel * (nz / treeZoom);
                treeZoom = nz; ev.Use();
            }
            if (ev.type == EventType.MouseDown && inView) { treeDragging = true; treeDownPos = ev.mousePosition; }
            if (ev.type == EventType.MouseDrag && treeDragging) { treePan += ev.delta; ev.Use(); }
            if (ev.type == EventType.MouseUp && treeDragging)
            {
                treeDragging = false;
                if ((ev.mousePosition - treeDownPos).magnitude < 5f && treeHover >= 0)
                {
                    if (SkillWeb.IsReachable(treeHover)) { if (SkillWeb.Buy(treeHover)) Audio.Play("sfx_pickup", 0.8f); else Audio.Play("sfx_hit", 0.4f, 0f, 0.1f, 0.5f); }
                    else if (!SkillWeb.IsOwned(treeHover)) { if (SkillWeb.BuyPath(treeHover)) Audio.Play("sfx_wave_clear", 0.6f, 0f, 0.3f); else Audio.Play("sfx_hit", 0.4f, 0f, 0.1f, 0.5f); }
                }
            }

            // hover = nearest node under the cursor
            if (ev.type == EventType.MouseMove || ev.type == EventType.Repaint || ev.type == EventType.MouseDrag)
            {
                treeHover = -1; float best = float.MaxValue;
                if (inView)
                    for (int i = 0; i < G.Count; i++)
                    {
                        var sp = WebToScreen(G[i].Pos, center);
                        float d = (sp - ev.mousePosition).sqrMagnitude, r = NodeRadius(G[i]) * nodeScale + 4f;
                        if (d < r * r && d < best) { best = d; treeHover = i; }
                    }
            }

            if (ev.type != EventType.Repaint) { TreeButtons(); return; }

            // ---- draw ----
            Box(new Rect(0, 0, W, H), Aff.Hex("#2b241d"));
            // BFS path to the hovered skill (cheapest chain from what you own)
            List<int> path = null; HashSet<int> onPath = null;
            if (treeHover >= 0 && !SkillWeb.IsOwned(treeHover) && !SkillWeb.IsReachable(treeHover))
            {
                path = SkillWeb.PathTo(treeHover);
                if (path != null) onPath = new HashSet<int>(path);
            }
            float pulse = Settings.Flashing ? 0.6f + 0.4f * Mathf.Sin(Time.unscaledTime * 4f) : 0.85f;

            // edges
            for (int i = 0; i < G.Count; i++)
                foreach (int j in G.Neighbors(i))
                {
                    if (j < i) continue;
                    bool oi = SkillWeb.IsOwned(i), oj = SkillWeb.IsOwned(j);
                    Color c; float w;
                    bool pathEdge = onPath != null && (onPath.Contains(i) || oi) && (onPath.Contains(j) || oj) && (onPath.Contains(i) || onPath.Contains(j));
                    if (pathEdge) { c = new Color(1f, 1f, 1f, pulse); w = 4f; }
                    else if (oi && oj) { c = Aff.Hex("#f2d675"); w = 4f; }
                    else if (oi || oj) { c = new Color(0.9f, 0.82f, 0.5f, 0.75f); w = 3f; }
                    else { c = new Color(0.55f, 0.5f, 0.38f, 0.55f); w = 2f; }
                    Line(WebToScreen(G[i].Pos, center), WebToScreen(G[j].Pos, center), w * Mathf.Clamp(treeZoom, 0.6f, 1.3f), c);
                }

            // nodes
            for (int i = 0; i < G.Count; i++)
            {
                var n = G[i];
                var sp = WebToScreen(n.Pos, center);
                if (sp.x < -30 || sp.y < 40 || sp.x > W + 30 || sp.y > H + 30) continue;
                float r = NodeRadius(n) * nodeScale;
                bool owned = SkillWeb.IsOwned(i), reach = SkillWeb.IsReachable(i), afford = reach && SkillTree.Shards >= n.Cost;
                var bc = n.Branch >= 0 ? SkillWeb.BranchColors[n.Branch] : Aff.Hex("#f2d675");

                if (afford) Disc(sp, r + 6f * pulse, new Color(bc.r, bc.g, bc.b, 0.35f));                // "you can buy this" glow
                if (onPath != null && onPath.Contains(i)) Disc(sp, r + 5f, new Color(1f, 1f, 1f, 0.5f * pulse));
                Disc(sp, r + 2.5f, owned ? Aff.Hex("#f2d675") : reach ? Aff.Hex("#d9c38a") : Aff.Hex("#1a1410"));   // rim
                Color fill = owned ? bc : reach ? Color.Lerp(bc, Aff.Hex("#2b241d"), 0.45f) : Color.Lerp(bc, Aff.Hex("#2b241d"), 0.78f);
                Disc(sp, r, fill);
                if (owned) Disc(sp + new Vector2(-r * 0.3f, -r * 0.3f), r * 0.35f, new Color(1f, 1f, 1f, 0.35f));   // shine

                // icon: form shapes for the three form branches, symbols for the rest
                float ir = r * 1.15f;
                var iconRect = new Rect(sp.x - ir / 2f, sp.y - ir / 2f, ir, ir);
                float ia = owned ? 1f : reach ? 0.8f : 0.4f;
                if (n.Branch == 0) GlyphIcon(Affinity.Blade, iconRect, ia);
                else if (n.Branch == 2) GlyphIcon(Affinity.Arcane, iconRect, ia);
                else if (n.Branch == 4) GlyphIcon(Affinity.Ranger, iconRect, ia);
                else if (n.Kind != WebKind.Minor || r > 8f)
                {
                    string sym = n.Kind == WebKind.Root ? "S" : n.Kind == WebKind.Ring || n.Branch < 0 ? "+" : n.Branch == 1 ? "»" : n.Branch == 3 ? "♥" : "$";
                    small.fontSize = Mathf.RoundToInt(Mathf.Clamp(r * 1.1f, 8f, 20f));
                    Label(new Rect(sp.x - r, sp.y - r, r * 2f, r * 2f), sym, small, new Color(1f, 1f, 1f, ia));
                    small.fontSize = 12;
                }
                if (n.Kind == WebKind.Keystone && treeZoom > 0.45f)
                    Outlined(new Rect(sp.x - 90, sp.y + r + 2, 180, 18), n.Name, small, owned ? Gold : new Color(Gold.r, Gold.g, Gold.b, 0.7f));
            }

            // branch names near the centre spokes
            if (treeZoom > 0.35f)
                for (int b = 0; b < 6; b++)
                {
                    float ang = (-90f + b * 60f) * Mathf.Deg2Rad;
                    var p = WebToScreen(new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 440f, center);
                    var bc = SkillWeb.BranchColors[b];
                    Outlined(new Rect(p.x - 70, p.y - 30, 140, 18), SkillWeb.BranchNames[b], small, bc);
                }

            // ---- header ----
            Box(new Rect(0, 0, W, 66), new Color(0.1f, 0.07f, 0.05f, 0.85f));
            Label(new Rect(0, 6, W, 34), "SUMMER TREE", title, Text);
            Label(new Rect(0, 40, W, 20), $"{SkillTree.Shards} SHARDS   ·   {SkillWeb.Owned.Count - 1} skills owned   ·   drag to move · wheel to zoom · click to buy", small, Gold);

            // ---- tooltip ----
            if (treeHover >= 0)
            {
                var n = G[treeHover];
                bool owned = SkillWeb.IsOwned(treeHover), reach = SkillWeb.IsReachable(treeHover);
                string status; Color sc;
                if (n.Kind == WebKind.Root) { status = "START"; sc = Gold; }
                else if (owned) { status = "OWNED"; sc = Aff.Hex("#8be36a"); }
                else if (reach) { status = SkillTree.Shards >= n.Cost ? $"CLICK TO BUY  ·  {n.Cost} SHARDS" : $"NEED {n.Cost - SkillTree.Shards} MORE SHARDS"; sc = SkillTree.Shards >= n.Cost ? Magenta : Aff.Hex("#ff8a8a"); }
                else if (path != null)
                {
                    int pc = SkillWeb.PathCost(path);
                    status = SkillTree.Shards >= pc ? $"CLICK TO BUY PATH  ·  {path.Count} skills, {pc} SHARDS" : $"PATH: {path.Count} skills, {pc} SHARDS (need {pc - SkillTree.Shards})";
                    sc = SkillTree.Shards >= pc ? Magenta : Aff.Hex("#ff8a8a");
                }
                else { status = "UNREACHABLE"; sc = Dim; }

                var mp = ev.mousePosition;
                var tr = new Rect(mp.x + 18, mp.y + 12, 300, 92);
                if (tr.xMax > W - 6) tr.x = mp.x - 18 - tr.width;
                if (tr.yMax > H - 64) tr.y = mp.y - 12 - tr.height;
                Panel(tr, 0.45f);
                string kind = n.Kind == WebKind.Keystone ? "KEYSTONE" : n.Kind == WebKind.Notable ? "NOTABLE" : n.Kind == WebKind.Ring ? "RING" : "";
                Label(new Rect(tr.x + 18, tr.y + 12, tr.width - 36, 20), n.Name.ToUpper() + (kind != "" ? "   " + kind : ""), small,
                      n.Branch >= 0 ? SkillWeb.BranchColors[n.Branch] : Gold, TextAnchor.MiddleLeft);
                Label(new Rect(tr.x + 18, tr.y + 32, tr.width - 36, 34), n.Desc, small, Text, TextAnchor.UpperLeft);
                Label(new Rect(tr.x + 18, tr.y + 64, tr.width - 36, 18), status, small, sc, TextAnchor.MiddleLeft);
            }

            // ---- footer ----
            Box(new Rect(0, H - 58, W, 58), new Color(0.1f, 0.07f, 0.05f, 0.85f));
            TreeButtons();
        }

        void TreeButtons()
        {
            float W = vs.x;
            if (Button(new Rect(16, H - 48, 140, 38), "BACK")) g.CloseSkillTree();
            if (Button(new Rect(164, H - 48, 140, 38), "CENTRE")) { treePan = Vector2.zero; treeInit = false; }
            int spent = SkillWeb.Spent();
            if (Button(new Rect(W - 196, H - 48, 180, 38), "RESPEC  +" + spent, spent > 0)) SkillWeb.Respec();
        }

        // ---------------- SETTINGS (audio + accessibility) ----------------
        void MuteButtons(Vector2 at)
        {
            if (Button(new Rect(at.x, at.y, 128, 36), Settings.MusicOn ? "MUSIC ON" : "MUSIC OFF", true, !Settings.MusicOn)) Settings.ToggleMusic();
            if (Button(new Rect(at.x + 136, at.y, 128, 36), Settings.SfxOn ? "SFX ON" : "SFX OFF", true, !Settings.SfxOn)) Settings.ToggleSfx();
        }

        void SettingRow(Rect row, string name, string value, System.Action minus, System.Action plus, System.Action toggle = null)
        {
            Label(new Rect(row.x, row.y, 200, row.height), name, txt, Text, TextAnchor.MiddleLeft);
            float bx = row.xMax - 230;
            if (minus != null && Button(new Rect(bx, row.y + 3, 40, row.height - 6), "-")) { minus(); Settings.Save(); }
            if (toggle != null)
            {
                if (Button(new Rect(bx + 46, row.y + 3, 138, row.height - 6), value)) { toggle(); Settings.Save(); }
            }
            else Label(new Rect(bx + 46, row.y, 138, row.height), value, txt, Gold);
            if (plus != null && Button(new Rect(bx + 190, row.y + 3, 40, row.height - 6), "+")) { plus(); Settings.Save(); }
        }

        void ControlsScreen()
        {
            float W = vs.x;
            Box(new Rect(0, 0, W, H), Shade);
            var r = new Rect(W / 2 - 300, Mathf.Max(10f, H / 2 - 245), 600, 490);
            Panel(r, 0.8f);
            Label(new Rect(r.x, r.y + 24, r.width, 34), "CONTROLS", title, Text);
            Label(new Rect(r.x, r.y + 60, r.width, 18), rebinding >= 0 ? "Press a key for " + Settings.ActionNames[rebinding] + "   (Esc = cancel)" : "Click an action, then press the new key", small, rebinding >= 0 ? Gold : Dim);
            int n = Settings.ActionNames.Length, half = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                int col = i / half, row = i % half;
                var rr = new Rect(r.x + 36 + col * 270, r.y + 90 + row * 46, 258, 40);
                Label(new Rect(rr.x, rr.y, 130, rr.height), Settings.ActionNames[i], small, Text, TextAnchor.MiddleLeft);
                string kn = rebinding == i ? "..." : Settings.KeyName(i);
                int idx = i;
                if (Button(new Rect(rr.x + 132, rr.y + 2, 120, rr.height - 4), kn, true, rebinding == i)) rebinding = idx;
            }
            Label(new Rect(r.x, r.yMax - 92, r.width, 18), "Also: arrow keys move · mouse aims/fires · right-click special · wheel swaps · 4-7 buy · Enter confirm", small, Dim);
            if (Button(new Rect(r.center.x - 170, r.yMax - 62, 160, 40), "RESET")) { Settings.ResetKeys(); rebinding = -1; }
            if (Button(new Rect(r.center.x + 10, r.yMax - 62, 160, 40), "BACK")) { controlsPage = false; rebinding = -1; Settings.Save(); }
        }

        void SettingsScreen()
        {
            if (controlsPage) { ControlsScreen(); return; }
            float W = vs.x;
            Box(new Rect(0, 0, W, H), Shade);
            var r = new Rect(W / 2 - 260, Mathf.Max(8f, H / 2 - 260), 520, Mathf.Min(520f, H - 16f));
            Panel(r, 0.8f);
            Label(new Rect(r.x, r.y + 22, r.width, 34), "SETTINGS", title, Text);
            float y = r.y + 62, rh = 34, x = r.x + 40, w = r.width - 80;
            string Pct(float v) => Mathf.RoundToInt(v * 100f) + "%";
            SettingRow(new Rect(x, y, w, rh), "MUSIC", Settings.MusicOn ? Pct(Settings.MusicVol) : "OFF",
                () => Settings.MusicVol = Mathf.Max(0f, Settings.MusicVol - 0.1f), () => { Settings.MusicVol = Mathf.Min(1f, Settings.MusicVol + 0.1f); Settings.MusicOn = true; },
                () => Settings.MusicOn = !Settings.MusicOn); y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "SOUND FX", Settings.SfxOn ? Pct(Settings.SfxVol) : "OFF",
                () => Settings.SfxVol = Mathf.Max(0f, Settings.SfxVol - 0.1f), () => { Settings.SfxVol = Mathf.Min(1f, Settings.SfxVol + 0.1f); Settings.SfxOn = true; },
                () => Settings.SfxOn = !Settings.SfxOn); y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "SCREEN SHAKE", Pct(Settings.Shake),
                () => Settings.Shake = Mathf.Max(0f, Settings.Shake - 0.25f), () => Settings.Shake = Mathf.Min(1f, Settings.Shake + 0.25f)); y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "FLASHING", Settings.Flashing ? "ON" : "OFF", null, null, () => Settings.Flashing = !Settings.Flashing); y += rh + 3;
            string[] dn = { "OFF", "MINIMAL", "FULL" };
            SettingRow(new Rect(x, y, w, rh), "DAMAGE NUMBERS", dn[Mathf.Clamp(Settings.DamageNumbers, 0, 2)], null, null, () => Settings.DamageNumbers = (Settings.DamageNumbers + 1) % 3); y += rh + 3;
            string[] us = { "SMALLER", "AUTO", "LARGER" };
            SettingRow(new Rect(x, y, w, rh), "UI SIZE", us[Mathf.Clamp(Settings.UiSize + 1, 0, 2)], null, null, () => Settings.UiSize = Settings.UiSize >= 1 ? -1 : Settings.UiSize + 1); y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "FORM COLOURS", Aff.PaletteNames[Mathf.Clamp(Settings.Palette, 0, 2)], null, null, () => Settings.Palette = (Settings.Palette + 1) % Aff.PaletteNames.Length);
            for (int i = 0; i < 3; i++) GlyphIcon(Aff.All[i], new Rect(x + 150 + i * 22, y + 7, 20, 20));
            y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "EFFECT OPACITY", Pct(Settings.VfxOpacity),
                () => Settings.VfxOpacity = Mathf.Max(0.3f, Settings.VfxOpacity - 0.1f), () => Settings.VfxOpacity = Mathf.Min(1f, Settings.VfxOpacity + 0.1f)); y += rh + 3;
            SettingRow(new Rect(x, y, w, rh), "ASSIST MODE", Settings.Assist ? $"ON  -{Mathf.RoundToInt((1f - Settings.AssistMul) * 100f)}% DMG" : "OFF", null, null, () => Settings.Assist = !Settings.Assist); y += rh + 6;
            Label(new Rect(r.x, y, r.width, 18), "Hotkeys anywhere:  M = music on/off   ·   N = sound on/off", small, Dim);
            if (Button(new Rect(r.center.x - 170, r.yMax - 54, 160, 38), "CONTROLS")) controlsPage = true;
            if (Button(new Rect(r.center.x + 10, r.yMax - 54, 160, 38), "BACK")) { settingsOpen = false; Settings.Save(); }
        }

        void GameOverScreen()
        {
            float W = vs.x;
            Box(new Rect(0, 0, W, H), Shade);
            float recordTop = Mathf.Min(H / 2 + 156, H - 2 - 128);
            var pr = new Rect(W / 2 - 260, Mathf.Max(8f, recordTop - 8 - 360), 520, Mathf.Min(360f, recordTop - 16));
            Nine(popupT, pr, 18, 2.2f);
            Label(new Rect(pr.x, pr.y + 26, pr.width, 50), g.NewBest ? "NEW BEST!" : "GAME OVER", big, g.NewBest ? Gold : Aff.Hex("#ff6b6b"));

            int secs = Mathf.FloorToInt(g.RunTime);
            float matched = g.DmgTotal > 0f ? g.DmgMatched / g.DmgTotal : 0f;
            float lx = pr.x + 50, rx = pr.center.x + 10, y = pr.y + 86;
            void Stat(float x, float yy, string k, string v, Color c)
            {
                Label(new Rect(x, yy, 120, 22), k, small, Dim, TextAnchor.MiddleLeft);
                Label(new Rect(x + 110, yy, 110, 22), v, txt, c, TextAnchor.MiddleLeft);
            }
            Stat(lx, y, "SCORE", g.Score.ToString("N0"), Text);
            Stat(rx, y, "BEST", g.Best.ToString("N0"), Gold); y += 26;
            Stat(lx, y, "WAVE", g.Wave.ToString(), Text);
            Stat(rx, y, "TIME", $"{secs / 60}:{secs % 60:00}", Text); y += 26;
            Stat(lx, y, "KILLS", g.Kills.ToString("N0"), Text);
            Stat(rx, y, "MATCHED DMG", Mathf.RoundToInt(matched * 100f) + "%", matched >= 0.7f ? Aff.Hex("#8dffa0") : matched >= 0.5f ? Gold : Aff.Hex("#ff8a8a")); y += 30;

            // kills per form, with the shape icons
            Label(new Rect(lx, y, 120, 22), "KILLS BY FORM", small, Dim, TextAnchor.MiddleLeft);
            for (int i = 0; i < 3; i++)
            {
                GlyphIcon(Aff.All[i], new Rect(lx + 120 + i * 96, y + 2, 18, 18));
                Label(new Rect(lx + 142 + i * 96, y, 70, 22), g.KillsByForm[i].ToString(), txt, Text, TextAnchor.MiddleLeft);
            }
            y += 28;
            if (matched < 0.7f && g.DmgTotal > 0f)
                Label(new Rect(pr.x + 30, y, pr.width - 60, 20), "Tip: swap to the form whose SHAPE floats over the enemy for full damage.", small, Gold);

            // RETRY first (it is the most common choice), MENU second
            var b1 = new Rect(pr.x + 60, pr.yMax - 66, 180, 44);
            var b2 = new Rect(pr.xMax - 240, pr.yMax - 66, 180, 44);
            if (Button(b1, "RETRY", true, true)) g.StartGame();
            if (Button(b2, "MENU")) g.QuitToMenu();
        }

        void Popup(string head, string sub, string primary, System.Action onPrimary)
        {
            float W = vs.x;
            Box(new Rect(0, 0, W, H), Shade);
            var pr = new Rect(W / 2 - 230, H / 2 - 150, 460, 300);
            Nine(popupT, pr, 18, 2.2f);
            Label(new Rect(pr.x, pr.y + 40, pr.width, 60), head, big, head == "GAME OVER" ? Aff.Hex("#ff6b6b") : Text);
            Label(new Rect(pr.x, pr.y + 110, pr.width, 24), sub, txt, Dim);

            bool paused = g.State == GameState.Paused;
            if (paused && g.Player != null)
            {
                // current build (recognition over recall)
                var parts = new System.Collections.Generic.List<string>();
                foreach (var f in Upgrade.Pool) { var u = f(); int lv = u.Level(g.Player); if (lv > 0) parts.Add(u.Title + " " + lv); }
                Label(new Rect(pr.x + 40, pr.y + 138, pr.width - 80, 44), parts.Count > 0 ? string.Join("  ·  ", parts) : "No upgrades yet", small, Text);
            }

            var b1 = new Rect(pr.x + 50, pr.yMax - (paused ? 112 : 100), 160, 44);
            var b2 = new Rect(pr.xMax - 210, pr.yMax - (paused ? 112 : 100), 160, 44);
            if (Button(b1, primary)) onPrimary();
            if (Button(b2, "MENU", true, true)) g.QuitToMenu();
            if (paused)
            {
                if (Button(new Rect(pr.center.x - 80, pr.yMax - 62, 160, 36), "SETTINGS")) settingsOpen = true;
                MuteButtons(new Vector2(pr.x, pr.yMax + 8));
            }
        }
    }
}
