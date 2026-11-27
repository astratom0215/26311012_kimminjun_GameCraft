using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Mathematics;

enum SpearState { Held, Flying, Falling, Dropped }

class Spear
{
    public SpearState State { get; private set; } = SpearState.Held;
    public bool IsHeld => State == SpearState.Held;
    public float X { get; private set; }
    public float Y { get; private set; }
    public string StatusText => State switch
    {
        SpearState.Held => "보유",
        SpearState.Flying => "비행 중",
        SpearState.Falling => "낙하 중",
        _ => "바닥 (E 회수)"
    };

    private float _vx, _vy;
    private float _distance, _maxDistance;
    private float _angle;
    private int _damage;

    public void Throw(Player player, float mouseX, float mouseY, float charge)
    {
        if (!IsHeld) return;
        X = player.CenterX + player.Facing * 32f;
        Y = player.FeetY - 65f;
        float dx = mouseX - X, dy = mouseY - Y;
        float length = MathF.Sqrt(dx * dx + dy * dy);
        if (length < 8f)
        {
            dx = player.Facing;
            dy = 0f;
            length = 1f;
        }
        dx /= length;
        dy /= length;
        _vx = dx * CombatSettings.ThrowSpeed;
        _vy = dy * CombatSettings.ThrowSpeed;
        _angle = MathF.Atan2(dy, dx);
        _distance = 0f;
        _maxDistance = CombatSettings.MinThrowRange +
            (CombatSettings.MaxThrowRange - CombatSettings.MinThrowRange) * charge;
        _damage = (int)MathF.Round(CombatSettings.MinThrowDamage +
            (CombatSettings.MaxThrowDamage - CombatSettings.MinThrowDamage) * charge);
        State = SpearState.Flying;
    }

    public void Update(float dt, IReadOnlyList<Enemy> enemies)
    {
        if (State == SpearState.Flying)
        {
            float stepDistance = CombatSettings.ThrowSpeed * dt;
            int steps = Math.Max(1, (int)MathF.Ceiling(stepDistance / 5f));
            float step = dt / steps;
            for (int i = 0; i < steps; i++)
            {
                float travel = MathF.Min(CombatSettings.ThrowSpeed * step, _maxDistance - _distance);
                X += _vx / CombatSettings.ThrowSpeed * travel;
                Y += _vy / CombatSettings.ThrowSpeed * travel;
                _distance += travel;
                // X/Y track the tip. Stop at the first body along the flight path.
                Enemy? hit = enemies.FirstOrDefault(e => !e.IsDead && e.HitTestSpear(X, Y));
                if (hit != null)
                {
                    hit.ReceiveDamage(_damage);
                    State = SpearState.Falling;
                    X = Math.Clamp(X, 32f, 928f);
                    break;
                }
                if (_distance >= _maxDistance || X <= 12f || X >= 948f ||
                    Y >= CombatSettings.GroundY - CombatSettings.SpearDisplayHeight / 2f || Y < 115f)
                {
                    State = SpearState.Falling;
                    X = Math.Clamp(X, 32f, 928f);
                    break;
                }
            }
        }
        else if (State == SpearState.Falling)
        {
            Y += CombatSettings.FallSpeed * dt;
            if (Y >= CombatSettings.GroundY - CombatSettings.SpearDisplayHeight / 2f)
            {
                Y = CombatSettings.GroundY - CombatSettings.SpearDisplayHeight / 2f;
                X = Math.Clamp(X, 52f, 908f);
                State = SpearState.Dropped;
            }
        }
    }

    public bool CanPickUp(Player player)
    {
        return State == SpearState.Dropped &&
               MathF.Abs(player.CenterX - X) <= CombatSettings.SpearPickUpRange &&
               player.FeetY > CombatSettings.GroundY - 65f;
    }

    public void PickUp()
    {
        if (State == SpearState.Dropped) State = SpearState.Held;
    }

    public void Draw(G2Texture texture, ID2D1HwndRenderTarget target)
    {
        if (IsHeld) return;
        float angle = State == SpearState.Dropped ? 0f : _angle;
        float width = CombatSettings.SpearDisplayWidth;
        float height = CombatSettings.SpearDisplayHeight;
        float cx = State == SpearState.Flying ? X - MathF.Cos(angle) * width / 2 : X;
        float cy = State == SpearState.Flying ? Y - MathF.Sin(angle) * width / 2 : Y;
        var saved = target.Transform;
        target.Transform = Matrix3x2.CreateRotation(angle + MathF.PI, new Vector2(cx, cy)) * saved;
        texture.Draw(new Rect(cx - width * .5f, cy - height * .5f, width, height),
                     new Rect(0, 0, 512, 96), 1f, BitmapInterpolationMode.NearestNeighbor);
        target.Transform = saved;
    }
}

