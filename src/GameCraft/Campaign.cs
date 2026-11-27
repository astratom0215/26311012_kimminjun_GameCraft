enum GamePhase { Title, Playing, Transition, GameOver, Clear }

readonly record struct Controls(int Move = 0, bool Jump = false, bool Dash = false,
    bool Charge = false, bool Release = false, bool Push = false, bool Pickup = false,
    float AimX = 480, float AimY = 385, bool Start = false)
{
    public Controls HeldOnly() => new(Move: Move, AimX: AimX, AimY: AimY);
}

sealed class Campaign
{
    public static readonly string[] Names = ["외성", "내성", "왕좌의 방"];
    public GamePhase Phase { get; private set; } = GamePhase.Title;
    public int Stage { get; private set; }
    public Player Player { get; private set; } = new();
    public Spear Spear { get; private set; } = new();
    public List<Enemy> Enemies { get; } = [];
    public List<Arrow> Arrows { get; } = [];
    public float Time { get; private set; }
    public int Recovered => Math.Min(40, 100 - Player.Health);

    private void LoadStage(int stage, int health)
    {
        Stage = stage;
        Player = new Player(health);
        Spear = new Spear();
        Arrows.Clear();
        Enemies.Clear();
        switch (stage)
        {
            case 0:
                Enemies.Add(new(Species.Knight, 426));
                Enemies.Add(new(Species.Archer, 826));
                break;
            case 1:
                Enemies.Add(new(Species.Knight, 410));
                Enemies.Add(new(Species.Archer, 735));
                Enemies.Add(new(Species.Tanker, 900));
                break;
            default:
                Enemies.Add(new(Species.Boss, 620));
                break;
        }
        Phase = GamePhase.Playing;
        Time = 0;
    }

    public void Tick(Controls input, float dt)
    {
        Time += dt;
        if (Phase is GamePhase.Title or GamePhase.Clear or GamePhase.GameOver)
        {
            if (Phase == GamePhase.GameOver) Player.UpdateDeath(dt);
            if (input.Start) LoadStage(0, 100);
            return;
        }
        if (Phase == GamePhase.Transition)
        {
            if (Time >= 1.25f) LoadStage(Stage + 1, Player.Health + Recovered);
            return;
        }
        if (input.Charge && Spear.IsHeld) Player.BeginCharge();
        Player.Update(input, dt, Spear.IsHeld);
        if (Player.IsCharging) Player.FaceToward(input.AimX);
        if (input.Release && Player.IsCharging && Spear.IsHeld)
        {
            float ratio = Player.ChargeRatio;
            Player.ReleaseCharge();
            Spear.Throw(Player, input.AimX, input.AimY, ratio);
        }
        if (input.Pickup && Spear.CanPickUp(Player)) Spear.PickUp();
        if (input.Push && Spear.IsHeld && Player.TryPush())
            foreach (Enemy enemy in Enemies) enemy.Push(Player);

        Spear.Update(dt, Enemies);
        foreach (Enemy enemy in Enemies)
        {
            enemy.Update(Player, Arrows, dt);
            // Let the player reach the shaft if a living enemy stands on it.
            bool guardingSpear = Spear.State == SpearState.Dropped &&
                Math.Abs(enemy.CenterX - Spear.X) <= enemy.HalfWidth + CombatSettings.SpearPickUpRange;
            if (!guardingSpear) Player.ResolveBodyCollision(enemy);
        }
        foreach (Arrow arrow in Arrows) arrow.Update(Player, dt);
        Arrows.RemoveAll(a => a.Done);
        if (Player.Health <= 0)
        {
            Player.StartDeath();
            Phase = GamePhase.GameOver;
            Time = 0;
        }
        else if (Enemies.All(e => e.DeathFinished))
        {
            Arrows.Clear();
            Phase = Stage == 2 ? GamePhase.Clear : GamePhase.Transition;
            Time = 0;
        }
    }
}
