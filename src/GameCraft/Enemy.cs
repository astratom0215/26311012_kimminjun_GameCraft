using Vortice.Direct2D1;

enum Species { Knight, Archer, Tanker, Boss }
enum Behavior { Idle, Chase, Warning, Attack, Recovery, Cooldown, Dead }
enum Strike { Swing, Slam, Rush }

readonly record struct EnemyStats(string Name, int Hp, int Damage, float Speed, float Sight,
    float Range, float Warning, float Active, float Cooldown, float Armor)
{
    public static EnemyStats For(Species kind) => kind switch
    {
        Species.Knight => new("기사", 250, 30, 48, 300, 72, .5f, .125f, 1.5f, 0),
        Species.Archer => new("궁수", 200, 45, 72, 360, 180, .6f, .2f, 2, 0),
        Species.Tanker => new("탱커", 500, 25, 36, 280, 72, .8f, .2f, 3, .4f),
        _ => new("성채의 집행자", 600, 25, 54, 550, 120, .7f, .24f, 1.8f, 0)
    };
}

// World-space rectangles are shared by the warning overlay and combat.
readonly record struct Area(float X, float Y, float W, float H)
{
    public bool Hits(Player p) => X < p.CenterX + CombatSettings.PlayerBodyHalfWidth &&
        X + W > p.CenterX - CombatSettings.PlayerBodyHalfWidth && Y < p.FeetY &&
        Y + H > p.FeetY - CombatSettings.PlayerBodyHeight;
}

sealed class Enemy
{
    public Species Kind { get; }
    public EnemyStats Stats { get; }
    public Behavior State { get; private set; }
    public Strike Pattern { get; private set; }
    public int Health { get; private set; }
    public float CenterX { get; private set; }
    public float Facing { get; private set; } = -1;
    public float HalfWidth => Kind == Species.Boss ? 29 : Kind == Species.Archer ? 19 : 23;
    public float BodyHeight => Kind switch { Species.Boss => 112, Species.Knight => 103, _ => 85 };
    public bool IsDead => State == Behavior.Dead;
    public bool DeathFinished => IsDead && Time >= .85f;
    public bool Enraged => Kind == Species.Boss && Health <= 300 && !IsDead;
    public float Time { get; private set; }
    public Area Lane { get; private set; }
    public Area Blade { get; private set; }
    public float Warning => Kind != Species.Boss ? Stats.Warning :
        Pattern switch { Strike.Slam => 1f, Strike.Rush => .8f, _ => .7f };
    public float Active => Kind == Species.Boss && Pattern != Strike.Swing ? .48f : Stats.Active;
    public float Speed => Enraged ? 66 : Stats.Speed;
    public float Cooldown => Enraged ? 1.5f : Stats.Cooldown;
    public int Damage => Kind == Species.Boss ? Pattern switch { Strike.Slam => 35, Strike.Rush => 30, _ => 25 } : Stats.Damage;
    private float origin, reach;
    private bool hit;
    private int cycle;

    public Enemy(Species kind, float position)
    {
        Kind = kind; Stats = EnemyStats.For(kind); CenterX = position; Health = Stats.Hp;
    }
    private void Enter(Behavior next) { State = next; Time = 0; }
    public void ReceiveDamage(int raw)
    {
        if (IsDead) return;
        Health = Math.Max(0, Health - (int)MathF.Round(raw * (1 - Stats.Armor)));
        if (Health == 0) Enter(Behavior.Dead);
    }
    public bool HitTestSpear(float x, float y) => MathF.Abs(x - CenterX) <= HalfWidth &&
        y >= CombatSettings.GroundY - BodyHeight && y <= CombatSettings.GroundY;

    public void Push(Player p)
    {
        float distance = (CenterX - p.CenterX) * p.Facing;
        if (IsDead || distance < 0 || distance > 82 || p.FeetY <= CombatSettings.GroundY - BodyHeight) return;
        CenterX = Math.Clamp(CenterX + p.Facing * (Kind == Species.Boss ? 20 : 70), 32, 928);
        if (Kind != Species.Boss && State == Behavior.Warning) Enter(Behavior.Cooldown);
    }

    private Area Band(float a, float b, float height, float bottom)
    {
        return new Area(Math.Min(a,b), bottom-height, MathF.Abs(a-b), height);
    }
    private void Telegraph()
    {
        origin = CenterX;
        Pattern = Kind == Species.Boss ? (Strike)(cycle++ % 3) : Strike.Swing;
        float range = Kind == Species.Boss && Pattern != Strike.Swing ? 200 : Stats.Range;
        reach = MathF.Abs(Math.Clamp(origin + Facing * range, 0, 960) - origin);
        float height = Kind == Species.Archer ? 8 : Pattern switch { Strike.Slam => 28, Strike.Rush => 70, _ => 82 };
        float bottom = CombatSettings.GroundY - (Kind == Species.Archer ? 48 : 0);
        Lane = Band(origin, origin + Facing * reach, height, bottom);
        Blade = Lane; hit = false;
        Enter(Behavior.Warning);
    }

    public void Update(Player p, List<Arrow> arrows, float dt)
    {
        Time += dt;
        switch (State)
        {
            case Behavior.Dead: return;
            case Behavior.Idle:
            case Behavior.Chase:
                float dx = p.CenterX - CenterX;
                Facing = dx >= 0 ? 1 : -1;
                float trigger = Kind == Species.Boss && cycle % 3 != 0 ? 200 : Stats.Range;
                if (MathF.Abs(dx) <= trigger) Telegraph();
                else if (MathF.Abs(dx) <= Stats.Sight)
                {
                    if (State != Behavior.Chase) Enter(Behavior.Chase);
                    CenterX = Math.Clamp(CenterX + Facing * Speed * dt, 32, 928);
                }
                else if (State != Behavior.Idle) Enter(Behavior.Idle);
                break;
            case Behavior.Warning:
                if (Time >= Warning)
                {
                    Enter(Behavior.Attack);
                    if (Kind == Species.Archer) arrows.Add(new Arrow(origin, Facing, Lane, Stats.Damage));
                    else ApplyAttack(p, 0, 0);
                }
                break;
            case Behavior.Attack:
                if (Kind != Species.Archer) ApplyAttack(p, Math.Max(0, Time - dt), Time);
                if (Time >= Active) Enter(Behavior.Recovery);
                break;
            case Behavior.Recovery:
                if (Time >= .25f) Enter(Behavior.Cooldown);
                break;
            case Behavior.Cooldown:
                if (Time >= Cooldown) Enter(Behavior.Idle);
                break;
        }
    }

    private void ApplyAttack(Player player, float previous, float now)
    {
        Blade = Lane;
        if (Kind == Species.Boss && Pattern != Strike.Swing)
        {
            float length = Pattern == Strike.Rush ? 52 : 25;
            float advance = Math.Max(0, reach - length);
            float start = origin + Facing * advance * Math.Clamp(previous / Active, 0, 1);
            float edge = origin + Facing * advance * Math.Clamp(now / Active, 0, 1);
            float end = edge + Facing * Math.Min(reach, length);
            Blade = Band(start, end, Lane.H, Lane.Y + Lane.H);
            if (Pattern == Strike.Rush)
                CenterX = Math.Clamp(CenterX + Facing * advance * (Math.Clamp(now / Active, 0, 1) - Math.Clamp(previous / Active, 0, 1)), 32, 928);
        }
        if (!hit && Blade.Hits(player))
        {
            player.TakeDamage(Damage);
            hit = true;
        }
    }

    public void Draw(SpriteSet sprites, ID2D1HwndRenderTarget target)
    {
        float x = CenterX - 32, y = CombatSettings.GroundY - 64;
        bool right = Facing > 0;
        if (State is Behavior.Warning or Behavior.Attack or Behavior.Recovery)
        {
            string motion = Kind == Species.Boss ? $"Attack{(int)Pattern + 1}" : "Attack";
            float progress = State switch {
                Behavior.Warning => .48f * Time / Warning,
                Behavior.Attack => .5f + .32f * Time / Active,
                _ => .83f + .17f * Time / .25f };
            sprites.DrawFraction(motion, progress, x, y, right, target);
            return;
        }
        string action = IsDead ? "Death" : State == Behavior.Chase ? "Run" : "Idle";
        sprites.Draw(action, Time, IsDead ? 10 : 8, x, y, right, target, !IsDead);
    }
}

sealed class Arrow(float origin, float facing, Area lane, int damage)
{
    public float X { get; private set; } = origin;
    public float Y => lane.Y + lane.H / 2;
    public float Facing => facing;
    public bool Done { get; private set; }
    public void Update(Player p, float dt)
    {
        float previous = X;
        X = Math.Clamp(X + facing * 400 * dt, lane.X, lane.X + lane.W);
        var swept = new Area(Math.Min(previous,X), lane.Y, Math.Abs(previous-X), lane.H);
        if (swept.Hits(p)) { p.TakeDamage(damage); Done = true; }
        if (X <= lane.X || X >= lane.X + lane.W) Done = true;
    }
}
