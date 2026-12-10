using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Polymorph
{
    public enum GameState { Menu, Play, Paused, Upgrade, Over, SkillTree }

    /// <summary>
    /// Owns every entity list, runs the single update loop (one loop, every class), resolves
    /// collisions, waves, score and combo. Created automatically by GameBootstrap.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }

        public Vector2 Half = new Vector2(9f, 6f);            // view half-size (camera follows the player)
        public bool Endless = true;                           // Vampire-Survivors style: no walls, camera locked on player
        public readonly InputReader Input = new InputReader();

        public Player Player { get; private set; }
        public readonly List<Enemy> Enemies = new List<Enemy>();
        public readonly List<Bullet> Bullets = new List<Bullet>();
        public readonly List<Pickup> Pickups = new List<Pickup>();
        public readonly List<Entity> Effects = new List<Entity>();

        public GameState State { get; private set; } = GameState.Menu;
        public int Score { get; private set; }
        public int Best { get; private set; }
        public int Wave { get; private set; }
        public int Combo { get; private set; } = 1;
        public float Banner { get; private set; }
        public string BannerText { get; private set; } = "";
        public void ShowBanner(string text, float seconds) { BannerText = text; Banner = seconds; }
        public Boss CurrentBoss { get; private set; }
        public readonly List<Upgrade> Offer = new List<Upgrade>();
        public int Kills { get; private set; }

        // ---- shop / economy ----
        public int Credits { get; private set; }
        public readonly List<ShopItem> Shop = new List<ShopItem>();
        public void SpendCredits(int n) => Credits = Mathf.Max(0, Credits - n);
        public void AddCredits(int n) => Credits += n;

        // ---- run statistics (end-of-run summary) ----
        public float RunTime { get; private set; }
        public float DmgTotal { get; private set; }
        public float DmgMatched { get; private set; }
        public readonly int[] KillsByForm = new int[3];
        public bool NewBest { get; private set; }
        public void RecordDamage(float dmg, bool matched) { DmgTotal += dmg; if (matched) DmgMatched += dmg; }

        /// <summary>Credits earned in the world; the HUD flies them to the counter (no floating text clutter).</summary>
        public readonly List<KeyValuePair<Vector2, int>> CreditDrops = new List<KeyValuePair<Vector2, int>>();
        public int LastShards { get; private set; }

        // ---- Neural Tree screen (opened from menu or game over) ----
        GameState treeReturn = GameState.Menu;
        public void OpenSkillTree() { if (State == GameState.Menu || State == GameState.Over) { treeReturn = State; State = GameState.SkillTree; } }
        public void CloseSkillTree() { if (State == GameState.SkillTree) State = treeReturn; }

        // ---- leaderboard ----
        public int LastRank { get; private set; } = -1;
        public string PlayerName { get; private set; }

        public void SetPlayerName(string n)
        {
            n = string.IsNullOrWhiteSpace(n) ? "RUNNER" : n.Trim().ToUpperInvariant();
            if (n.Length > 12) n = n.Substring(0, 12);
            PlayerName = n;
            PlayerPrefs.SetString("polymorph_name", n);
            Leaderboard.Rename(LastRank, n);
        }

        readonly Queue<Type> queue = new Queue<Type>();
        readonly List<Entity> frame = new List<Entity>();
        float spawnTimer, shake, hitstop;
        Camera cam;
        public Camera Cam => cam;
        Vector3 camHome;
        Transform floorTr;
        SpriteRenderer floorSr;
        float tileWorld = 1f;
        Transform world;

        void Awake()
        {
            I = this;
            Best = PlayerPrefs.GetInt("polymorph_best", 0);
            PlayerName = PlayerPrefs.GetString("polymorph_name", "RUNNER");
            cam = Camera.main;
            if (cam == null)
            {
                cam = new GameObject("Main Camera").AddComponent<Camera>();
                cam.tag = "MainCamera";
            }
            cam.orthographic = true;
            cam.orthographicSize = Half.y + 0.3f;
            cam.transform.position = new Vector3(0f, 0f, -10f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = Aff.Hex("#0e5f7a");
            camHome = cam.transform.position;

            floorTr = new GameObject("Floor").transform;
            var bg = floorTr.gameObject.AddComponent<SpriteRenderer>();
            floorSr = bg;
            SpriteFactory.ApplyMaterial(bg);
            bg.sortingOrder = -100;
            var tex = Resources.Load<Texture2D>("UI/sand_tile");
            if (tex != null)
            {
                tex.filterMode = FilterMode.Point;
                bg.sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), U.PX, 0, SpriteMeshType.FullRect);
                tileWorld = tex.width / U.PX;
                bg.drawMode = SpriteDrawMode.Tiled;
                bg.size = new Vector2(tileWorld * 4f, tileWorld * 3f);
            }
            else
            {
                bg.sprite = SpriteFactory.Grid(Mathf.RoundToInt(Half.x * 4f * U.PX), Mathf.RoundToInt(Half.y * 4f * U.PX));
                tileWorld = 1f;
            }

            Preload();
            Audio.Preload();
            Audio.Music("bgm_menu");
            NewWorld();
            gameObject.AddComponent<HUD>();
            gameObject.AddComponent<PropField>();
        }

        void NewWorld()
        {
            if (world != null) Destroy(world.gameObject);
            world = new GameObject("World").transform;
            Enemies.Clear(); Bullets.Clear(); Pickups.Clear(); Effects.Clear();
            Player = null; CurrentBoss = null;
            particleCount = 0;
            FloatText.Alive = 0;
            GetComponent<PropField>()?.Reseed();
        }

        // ---------------- factory helpers ----------------
        public T Create<T>(string objName) where T : Entity
        {
            var go = new GameObject(objName);
            go.transform.SetParent(world, false);
            return go.AddComponent<T>();
        }

        public void AddEffect(Entity e) => Effects.Add(e);

        public Bullet SpawnBullet(Vector2 pos, Vector2 dir, float speedPx, float dmg, Team team, Affinity aff, Color color, float radiusPx, bool pierce, float life)
        {
            var b = Create<Bullet>("Bullet").Init(pos, dir, speedPx, dmg, team, aff, color, radiusPx, pierce, life);
            Bullets.Add(b);
            return b;
        }

        public Enemy SpawnEnemy<T>(Vector2 pos, Affinity aff) where T : Enemy => SpawnEnemy(typeof(T), pos, aff);

        public Enemy SpawnEnemy(Type t, Vector2 pos, Affinity aff)
        {
            var go = new GameObject(t.Name);
            go.transform.SetParent(world, false);
            var e = (Enemy)go.AddComponent(t);
            switch (e)
            {
                case Boss b:
                    b.Init(pos, Wave);
                    if (CurrentBoss == null || CurrentBoss.Dead) { CurrentBoss = b; Audio.Music("bgm_boss"); }
                    break;
                case Chaser c: c.Init(pos, Wave, aff); break;        // Mini overrides Init (virtual)
                case Shooter s: s.Init(pos, Wave, aff); break;
                case Splitter sp: sp.Init(pos, Wave, aff); break;
                case Tank tk: tk.Init(pos, Wave, aff); break;
                case Lifeguard lg: lg.Init(pos, Wave, aff); break;
            }
            Enemies.Add(e);
            return e;
        }

        /// <summary>Load every character sheet and VFX strip up front so the first spawn of a
        /// new enemy colour or effect does not hitch mid-fight.</summary>
        void Preload()
        {
            foreach (var k in new[] { "Blade", "Arcane", "Ranger" }) DirectionalAnimator.Preload(k);
            foreach (var n in new[] { "Chaser", "Shooter", "Tank", "Splitter", "Mini", "Boss" })
                foreach (var c in new[] { "R", "P", "G" }) DirectionalAnimator.Preload(n + "_" + c);
            foreach (var t in Resources.LoadAll<Texture2D>("VFX")) VfxLib.Frames(t.name);
        }

        const int MaxParticles = 160;
        public void Burst(Vector2 pos, Color color, int n, float speedPx)
        {
            n = Mathf.Min(n, MaxParticles - particleCount);
            particleCount += Mathf.Max(0, n);
            for (int i = 0; i < n; i++) Effects.Add(Create<Particle>("P").Init(pos, color, speedPx));
        }

        /// <summary>Spawn an animated PixelLab VFX strip (Resources/VFX/name). sizePx is the on-screen size.</summary>
        public Vfx Fx(string name, Vector2 pos, float sizePx, float angleDeg = 0f, float fps = 30f, Entity follow = null)
        {
            if (VfxLib.Frames(name) == null) return null;
            var v = Create<Vfx>("Fx").Init(name, pos, U.P(sizePx), angleDeg, fps, follow);
            AddEffect(v);
            return v;
        }

        public void Shake(float px) => shake = Mathf.Max(shake, px * Settings.Shake);

        /// <summary>Freeze the action for a split second so big hits feel heavy.</summary>
        /// <summary>Freeze-frame for impact. Tiny stops (per-hit/per-kill) are rate-limited so
        /// rapid fire while running does not make the whole game (and the run cycle) stutter.</summary>
        public void HitStop(float seconds)
        {
            // tiny per-hit / per-kill freezes read as lag during big fights, so only big moments freeze
            if (seconds < 0.1f) return;
            hitstop = Mathf.Max(hitstop, seconds);
        }

        void OfferUpgrades()
        {
            Audio.Play("sfx_wave_clear", 0.9f, 0f, 0.5f);
            Offer.Clear();
            Offer.AddRange(Upgrade.Roll(Player, 3));
            State = GameState.Upgrade;          // break between waves: pick a card, shop, then continue
            upgradeOpenedAt = Time.unscaledTime;
        }

        float upgradeOpenedAt = -10f;
        /// <summary>Short input lock so keys/clicks still held from combat cannot pick a card by accident.</summary>
        public bool UpgradeInputLocked => Time.unscaledTime - upgradeOpenedAt < 0.35f;

        public void ChooseUpgrade(int i)
        {
            if (State != GameState.Upgrade || UpgradeInputLocked || i < 0 || i >= Offer.Count) return;
            var u = Offer[i];
            u.Apply(Player, this);
            AddEffect(Create<FloatText>("Upgrade").Init(Player.Pos + Vector2.up * U.P(30f), u.Title, u.Color, 16));
            AddEffect(Create<Shockwave>("Upgrade").Init(Player.Pos, U.P(90f), u.Color, 0.35f));
            Offer.Clear();
            State = GameState.Play;
            Player.GrantInvuln(1f);
            NextWave();
        }

        /// <summary>Used when every upgrade is maxed: leave the break without a card.</summary>
        public void ContinueFromBreak()
        {
            if (State != GameState.Upgrade || UpgradeInputLocked) return;
            Offer.Clear();
            State = GameState.Play;
            Player.GrantInvuln(1f);
            NextWave();
        }

        public void BuyItem(int i)
        {
            if (State != GameState.Upgrade || UpgradeInputLocked || i < 0 || i >= Shop.Count) return;
            var it = Shop[i];
            if (!it.CanBuy(this)) return;
            it.Buy(this);
            AddEffect(Create<FloatText>("Bought").Init(Player.Pos + Vector2.up * U.P(30f), it.Title, it.Color, 14));
        }

        public void RerollOffer()
        {
            Offer.Clear();
            Offer.AddRange(Upgrade.Roll(Player, 3));
        }

        public void ApplyRandomUpgrade()
        {
            var l = Upgrade.Roll(Player, 1);
            if (l.Count == 0) return;
            l[0].Apply(Player, this);
            AddEffect(Create<FloatText>("Chip").Init(Player.Pos + Vector2.up * U.P(46f), l[0].Title, l[0].Color, 14));
        }

        // ---------------- flow ----------------
        public void StartGame()
        {
            Audio.Music("bgm_main");
            NewWorld();
            Player = Create<Player>("Player").Init(Vector2.zero);
            Player.OnHurt += () =>
            {
                if (Combo > 1) AddEffect(Create<FloatText>("ComboLost").Init(Player.Pos + Vector2.up * U.P(26f), "combo lost", Aff.Hex("#868ea3"), 12));
                Combo = 1;
            };
            Score = 0; Wave = 0; Combo = 1; Kills = 0; Offer.Clear(); hitstop = 0f;
            RunTime = 0f; DmgTotal = 0f; DmgMatched = 0f; NewBest = false;
            for (int i = 0; i < KillsByForm.Length; i++) KillsByForm[i] = 0;
            Credits = 0; LastRank = -1;
            Shop.Clear(); Shop.AddRange(ShopItem.NewShop());
            LastShards = 0;
            SkillTree.ApplyAll(Player, this);              // permanent upgrades from the Neural Tree
            queue.Clear();
            spawnTimer = 0f;
            NextWave();
            State = GameState.Play;
        }

        const int MaxAlive = 140;
        int bossSpawned;

        /// <summary>1 boss on waves 5/10, 2 from 15, 3 from 30, 4 from 45.</summary>
        public static int BossCount(int wave) => wave < 15 ? 1 : wave < 30 ? 2 : wave < 45 ? 3 : 4;

        /// <summary>0..1 how much the boss mood is applied (floor, props, screen tint).</summary>
        public float BossMood { get; private set; }
        public Color MoodColor { get; private set; } = Color.white;

        void NextWave()
        {
            Wave++;
            Banner = 2.2f;
            if (Wave % 5 == 0)
            {
                int nb = BossCount(Wave);
                BannerText = nb > 1 ? "BOSS RUSH x" + nb + " · " + Boss.NameFor(Wave) : "BOSS · " + Boss.NameFor(Wave);
                for (int i = 0; i < nb; i++) queue.Enqueue(typeof(Boss));
                bossSpawned = 0;
                // escorts: a real horde around the boss, growing every boss wave
                var esc = new List<Type> { typeof(Chaser), typeof(Chaser), typeof(Shooter), typeof(Splitter), typeof(Tank) };
                for (int i = 0; i < (Wave <= 10 ? 4 + Wave : 8 + Wave * 2); i++) queue.Enqueue(esc[UnityEngine.Random.Range(0, esc.Count)]);
                return;
            }
            BannerText = Wave > 10 ? "ENDLESS · WAVE " + Wave : "WAVE " + Wave;
            // deep endless: an "encore" boss crashes some normal waves too
            if (Wave > 20 && Wave % 5 == 3) { BannerText = "ENCORE BOSS · WAVE " + Wave; queue.Enqueue(typeof(Boss)); bossSpawned = 1; }
            var pool = new List<Type> { typeof(Chaser), typeof(Chaser) };
            if (Wave >= 2) pool.Add(typeof(Shooter));
            if (Wave >= 3) pool.Add(typeof(Splitter));
            if (Wave >= 4) pool.Add(typeof(Tank));
            if (Wave >= 6) pool.Add(typeof(Chaser));         // swarm fodder keeps the screen busy
            if (Wave >= 4) pool.Add(typeof(Lifeguard));      // two shield layers: cycle all three forms
            if (Wave >= 9) pool.Add(typeof(Lifeguard));
            int count = 12 + Wave * 4 + Mathf.FloorToInt(Wave * Wave * 0.15f);   // wave 1: 16, 5: 35, 10: 67, 20: 152
            for (int i = 0; i < count; i++) queue.Enqueue(pool[UnityEngine.Random.Range(0, pool.Count)]);
        }

        void SpawnFromQueue()
        {
            var t = queue.Dequeue();
            Vector2 c = Player != null ? Player.Pos : Vector2.zero;
            Vector2 vh = ViewHalf + Vector2.one * 0.8f;
            if (t == typeof(Boss))
            {
                // first boss = this wave's kind at full HP; extras alternate kinds, a bit lighter
                int k = bossSpawned++;
                if (k > 0) { Boss.NextDj = (k % 2 == 1) ? !Boss.IsDjWave(Wave) : Boss.IsDjWave(Wave); Boss.NextHpMul = 0.7f; }
                float sx = k == 0 ? 0f : (k % 2 == 1 ? -1f : 1f) * vh.x * 0.6f;
                float sy = k == 0 ? vh.y + 0.6f : (k <= 2 ? vh.y + 0.6f : -(vh.y + 0.6f));
                SpawnEnemy(t, c + new Vector2(sx, sy), Affinity.Blade);
                return;
            }
            int side = UnityEngine.Random.Range(0, 4);
            float x = c.x + (side == 0 ? -vh.x : side == 1 ? vh.x : UnityEngine.Random.Range(-vh.x, vh.x));
            float y = c.y + (side == 2 ? vh.y : side == 3 ? -vh.y : UnityEngine.Random.Range(-vh.y, vh.y));
            var e = SpawnEnemy(t, new Vector2(x, y), Aff.Random());
            // ELITES from wave 3: a shield of another colour that has to be broken first
            float eliteChance = Wave >= 3 ? Mathf.Min(0.35f, 0.08f + Wave * 0.02f) : 0f;
            if (t != typeof(Mini) && t != typeof(Lifeguard) && UnityEngine.Random.value < eliteChance)
                e.MakeElite(Aff.RandomExcept(e.Affinity), e.MaxHp * 0.6f);
        }

        void LateUpdate()
        {
            if (Endless && Player != null) camHome = new Vector3(Player.Pos.x, Player.Pos.y, -10f);
            cam.transform.position = camHome + (Vector3)(UnityEngine.Random.insideUnitCircle * U.P(shake));
            // boss mood: sky/sand shift toward the boss's colour (Goth Queen = red dusk, DJ = neon night)
            bool bossUp = CurrentBoss != null && !CurrentBoss.Dead && (State == GameState.Play || State == GameState.Paused);
            BossMood = Mathf.MoveTowards(BossMood, bossUp ? 1f : 0f, Time.unscaledDeltaTime * (bossUp ? 0.6f : 0.9f));
            if (bossUp) MoodColor = CurrentBoss.IsDj ? Aff.Hex("#6a4cff") : Aff.Hex("#ff4a3a");
            float m = BossMood;
            Color floorTint = Color.Lerp(Color.white, Color.Lerp(MoodColor, new Color(0.35f, 0.3f, 0.45f), 0.45f), m * 0.6f);
            if (floorSr != null) floorSr.color = floorTint;
            cam.backgroundColor = Color.Lerp(Aff.Hex("#0e5f7a"), MoodColor * 0.35f, m);
            if (floorTr != null)
            {
                // floor follows the camera in whole-tile steps so the pattern never slides
                float t = tileWorld;
                floorTr.position = new Vector3(Mathf.Round(camHome.x / t) * t, Mathf.Round(camHome.y / t) * t, 1f);
            }
        }

        /// <summary>Half extents of the visible area in world units.</summary>
        public Vector2 ViewHalf => new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize);
        public Vector2 ViewCenter => (Vector2)camHome;

        void RecycleFarEnemies()
        {
            Vector2 c = Player.Pos, vh = ViewHalf;
            float limit = vh.magnitude * 2.2f;
            foreach (var e in Enemies)
            {
                if (e.Dead || e is Boss) continue;
                Vector2 d = e.Pos - c;
                if (d.magnitude < limit) continue;
                // teleport to the opposite edge of the screen, ahead of the player
                Vector2 dir = -d.normalized;
                e.Pos = c + new Vector2(dir.x * (vh.x + 0.8f), dir.y * (vh.y + 0.8f));
            }
        }

        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            Input.Read(cam);

            if (State == GameState.SkillTree)
            {
                if (Input.Pause) CloseSkillTree();
            }
            else if (State == GameState.Menu || State == GameState.Over)
            {
                if (Input.Confirm && !HUD.MenuFocusActive) StartGame();
            }
            else if (State == GameState.Upgrade)
            {
                if (Input.Swap >= 0 && Input.Swap <= 2) ChooseUpgrade(Input.Swap);
                if (Input.Buy >= 0) BuyItem(Input.Buy);
                if (Input.Confirm && Offer.Count == 0) ContinueFromBreak();
            }
            else if (Input.Pause) State = State == GameState.Play ? GameState.Paused : GameState.Play;

            shake = Mathf.Max(0f, shake - dt * 30f);

            if (State == GameState.Paused || State == GameState.Upgrade) return;
            if (hitstop > 0f) { hitstop -= Time.unscaledDeltaTime; return; }
            if (State != GameState.Play)
            {
                TickList(Effects, dt);
                Cleanup(Effects);
                return;
            }

            Banner = Mathf.Max(0f, Banner - dt);
            spawnTimer -= dt;
            RunTime += dt;
            if (queue.Count > 0 && spawnTimer <= 0f && Enemies.Count < MaxAlive)
            {
                // spawn in packs so hordes actually build up; capped for performance
                int pack = Mathf.Min(1 + Wave / 3, 6);
                for (int i = 0; i < pack && queue.Count > 0 && Enemies.Count < MaxAlive; i++) SpawnFromQueue();
                spawnTimer = Mathf.Max(0.25f, 0.6f - Wave * 0.02f);
            }

            // ONE LOOP, EVERY CLASS: each object decides what Tick() means (polymorphism)
            frame.Clear();
            frame.AddRange(Pickups); frame.AddRange(Enemies); frame.Add(Player); frame.AddRange(Bullets); frame.AddRange(Effects);
            foreach (var e in frame) if (!e.Dead) e.Tick(dt, this);

            if (Endless) RecycleFarEnemies();
            ResolveBullets();
            foreach (var p in Pickups)
                if (!p.Dead && p.Collides(Player)) { p.Apply(Player, this); p.Dead = true; Audio.Play("sfx_pickup", 0.8f); Burst(p.Pos, p.Color, 6, 220f); }

            foreach (var e in Enemies.Where(x => x.Dead).ToList()) OnEnemyKilled(e);

            Cleanup(Enemies); Cleanup(Bullets); Cleanup(Pickups); Cleanup(Effects);
            if (CurrentBoss != null && CurrentBoss.Dead)
            {
                CurrentBoss = null;
                foreach (var e in Enemies) if (e is Boss ob && !ob.Dead) { CurrentBoss = ob; break; }
                if (CurrentBoss == null) Audio.Music("bgm_main");
            }

            if (queue.Count == 0 && Enemies.Count == 0 && !Player.Dead) OfferUpgrades();

            if (Player.Dead && Player.TryRevive(this)) { }
            if (Player.Dead)
            {
                Burst(Player.Pos, Player.Color, 30, 380f);
                if (Player.HasArt) AddEffect(Create<DeathFx>("PlayerDeath").Init(Player.Pos, Player.Form.Name, 1.3f, Player.Aim));
                Shake(16f);
                Player.gameObject.SetActive(false);
                State = GameState.Over;
                Audio.Music("bgm_menu");
                Audio.Play("sfx_game_over", 1f, 0f);
                NewBest = Score > Best && Score > 0;
                if (Score > Best) { Best = Score; PlayerPrefs.SetInt("polymorph_best", Best); }
                if (Settings.Assist) { Settings.AssistDeaths++; Settings.Save(); }
                LastShards = SkillTree.Award(Score, Wave, Kills);
                LastRank = Leaderboard.Submit(new ScoreEntry
                {
                    name = PlayerName, score = Score, wave = Wave, kills = Kills,
                    date = DateTime.Now.ToString("dd/MM HH:mm"),
                });
            }
        }

        void ResolveBullets()
        {
            foreach (var b in Bullets)
            {
                if (b.Dead) continue;
                if (b.Team == Team.Player)
                {
                    foreach (var e in Enemies)
                    {
                        if (e.Dead || b.Hits.Contains(e) || !b.Collides(e)) continue;
                        e.TakeHit(b.Damage, b.Aff, this);
                        b.Hits.Add(e);
                        Fx(b.Aff == Affinity.Arcane ? "bps_bubble_hit" : b.Aff == Affinity.Ranger ? "bps_arrow_hit" : "bps_hit", b.Pos, b.Aff == Affinity.Arcane ? 80f : 64f, 0f, 24f);
                        if (!b.Pierce) { b.Dead = true; break; }
                    }
                }
                else if (!Player.Untargetable && b.Collides(Player))
                {
                    Player.TakeDamage(b.Damage);
                    b.Dead = true;
                    Burst(b.Pos, Color.white, 2, 140f);
                    Fx("bps_hit", b.Pos, 52f, 0f, 24f);
                    Shake(4f);
                }
            }
        }

        void OnEnemyKilled(Enemy e)
        {
            Kills++;
            if (Player != null) KillsByForm[Player.FormIndex]++;
            Audio.Play("sfx_kill", e is Boss ? 1f : 0.6f, 0.12f, 0.06f);
            int cr = Mathf.Max(1, Mathf.RoundToInt(e.Points / 2 * (Player != null ? Player.CreditMul : 1f)));
            Credits += cr;
            if (CreditDrops.Count < 64) CreditDrops.Add(new KeyValuePair<Vector2, int>(e.Pos, cr));
            else { var last = CreditDrops[CreditDrops.Count - 1]; CreditDrops[CreditDrops.Count - 1] = new KeyValuePair<Vector2, int>(last.Key, last.Value + cr); }
            if (e.LastHitEffective) { Combo = Mathf.Min(8, Combo + 1); Player.AddCharge(0.05f); HitStop(0.025f); }
            if (Player.LifeSteal > 0f) Player.Heal(Player.LifeSteal);
            if (Player.KillBoom > 0f && !(e is Boss))
            {
                // BEACH BALL BOOM: the kill splashes onto everything close by
                float rad = U.P(110f);
                foreach (var o in Enemies)
                    if (o != e && !o.Dead && (o.Pos - e.Pos).magnitude < rad) o.TakeHit(Player.KillBoom, Player.Form.Key, this);
                AddEffect(Create<Shockwave>("KillBoom").Init(e.Pos, rad, Aff.Hex("#ffd166"), 0.3f));
                Fx("bps_ball_boom", e.Pos, 140f, 0f, 20f);
            }
            Score += e.Points * Combo;
            e.OnDeath(this);                                     // polymorphic hook (Splitter splits)
            if (e.HasArt) AddEffect(Create<DeathFx>("Death").Init(e.Pos, e.ArtKey, e.DisplayHeight, e.Facing));
            bool big = e is Boss;
            string col = VfxLib.Col(e.Affinity);
            float boom = big ? 260f : Mathf.Max(56f, e.Radius / U.P(1f) * 3.2f);
            Fx(col + "_explosion_burst", e.Pos, boom, 0f, 26f);
            if (e is Splitter || e is Mini) Fx(col + "_slime_splash", e.Pos, boom * 0.9f, 0f, 22f);
            else Fx("bps_pop", e.Pos, boom * 0.85f, 0f, 18f);
            if (e.IsElite || big) Fx("glowing_gold_coin", e.Pos + Vector2.up * U.P(24f), 34f, 0f, 18f);
            Burst(e.Pos, e.Color, big ? 30 : e.Radius > U.P(15f) ? 8 : 4, big ? 420f : 240f);
            if (big) { Shake(18f); Player.Heal(40f); HitStop(0.25f); }
            else Shake(3f);
            if (UnityEngine.Random.value < (big ? 1f : 0.12f))
            {
                Pickup p = UnityEngine.Random.value < 0.55f ? (Pickup)Create<HealthPickup>("Health") : Create<OverclockPickup>("Overclock");
                Pickups.Add(p.Init(e.Pos));
            }
        }

        void TickList<T>(List<T> list, float dt) where T : Entity
        {
            frame.Clear();
            foreach (var e in list) frame.Add(e);
            foreach (var e in frame) if (!e.Dead) e.Tick(dt, this);
        }

        int particleCount;
        void Cleanup<T>(List<T> list) where T : Entity
        {
            list.RemoveAll(e =>
            {
                if (e == null) return true;
                if (!e.Dead) return false;
                if (e is Particle) particleCount = Mathf.Max(0, particleCount - 1);
                else if (e is FloatText) FloatText.Alive = Mathf.Max(0, FloatText.Alive - 1);
                Destroy(e.gameObject);
                return true;
            });
        }

        public void TogglePause()
        {
            if (State == GameState.Play) State = GameState.Paused;
            else if (State == GameState.Paused) State = GameState.Play;
        }

        public void QuitToMenu()
        {
            NewWorld();
            State = GameState.Menu;
            Audio.Music("bgm_menu");
        }
    }
}
