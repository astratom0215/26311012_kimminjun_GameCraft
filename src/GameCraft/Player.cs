using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Mathematics;

class Player
{
    public Player(int health = 100) => Health = health;
    public float DashWait => _dashCooldown;
    public float PushWait => _pushCooldown;
    public float X { get; private set; } = 98f;
    public float Y { get; private set; } = CombatSettings.GroundY - 64f;
    public float CenterX => X + 32f;
    public float CenterY => Y + 30f;
    public float FeetY => Y + CombatSettings.LogicalSpriteSize;
    public float Facing { get; private set; } = 1f;

    public void FaceToward(float mouseX)
    {
        Facing = mouseX >= CenterX ? 1f : -1f;
    }
    public int Health { get; private set; } = 100;
    public bool IsCharging { get; private set; }
    public float ChargeSeconds { get; private set; }
    public float ChargeRatio => Math.Clamp(ChargeSeconds / CombatSettings.ChargeMaxSeconds, 0f, 1f);

    private float _velocityY;
    private float _dashRemaining;
    private float _dashCooldown;
    private float _pushCooldown;
    private float _pushAnimationRemaining;
    private float _throwAnimationRemaining;
    private float _immuneRemaining;
    private float _motionTime;
    private string _motion = "Idle";
    private bool _moving;
    private float _deathTime;

    public void BeginCharge()
    {
        if (Health <= 0 || IsCharging || _dashRemaining > 0f || _throwAnimationRemaining > 0f) return;
        IsCharging = true;
        ChargeSeconds = 0f;
    }

    public void ReleaseCharge()
    {
        IsCharging = false;
        ChargeSeconds = 0f;
        _throwAnimationRemaining = 0.45f;
    }

    public bool TryPush()
    {
        if (Health <= 0 || IsCharging || _pushCooldown > 0f || _dashRemaining > 0f) return false;
        _pushCooldown = CombatSettings.PushCooldown;
        _pushAnimationRemaining = 0.35f;
        return true;
    }

    public void Update(Controls input, float dt, bool hasSpear)
    {
        if (Health <= 0) return;
        _dashCooldown = MathF.Max(0f, _dashCooldown - dt);
        _pushCooldown = MathF.Max(0f, _pushCooldown - dt);
        _immuneRemaining = MathF.Max(0f, _immuneRemaining - dt);
        _pushAnimationRemaining = MathF.Max(0f, _pushAnimationRemaining - dt);
        _throwAnimationRemaining = MathF.Max(0f, _throwAnimationRemaining - dt);

        if (!hasSpear) IsCharging = false;
        if (IsCharging)
            ChargeSeconds = MathF.Min(CombatSettings.ChargeMaxSeconds, ChargeSeconds + dt);

        int horizontal = input.Move;
        if (horizontal != 0) Facing = horizontal;
        _moving = horizontal != 0;

        if (!IsCharging && _dashCooldown <= 0f && input.Dash)
        {
            _dashRemaining = CombatSettings.DashSeconds;
            _dashCooldown = CombatSettings.DashCooldown;
        }

        if (_dashRemaining > 0f)
        {
            X += Facing * CombatSettings.DashSpeed * dt;
            _dashRemaining = MathF.Max(0f, _dashRemaining - dt);
        }
        else
        {
            float speed = CombatSettings.PlayerSpeed * (IsCharging ? 0.45f : 1f);
            X += horizontal * speed * dt;
        }

        X = Math.Clamp(X, 0f, 960f - 64f);

        bool grounded = Y >= CombatSettings.GroundY - 64.01f;
        if (grounded && !IsCharging && input.Jump)
            _velocityY = -CombatSettings.JumpSpeed;
        _velocityY += CombatSettings.Gravity * dt;
        Y += _velocityY * dt;
        if (Y >= CombatSettings.GroundY - 64f)
        {
            Y = CombatSettings.GroundY - 64f;
            _velocityY = 0f;
        }

        string action = ChooseMotion();
        if (action != _motion)
        {
            _motion = action;
            _motionTime = 0f;
        }
        else _motionTime += dt;
    }

    private string ChooseMotion()
    {
        if (Health <= 0) return "Death";
        if (_throwAnimationRemaining > 0f) return "Throw";
        if (_pushAnimationRemaining > 0f) return "Push";
        if (IsCharging) return "Charge";
        if (_dashRemaining > 0f) return "Dash";
        if (_velocityY < -35f) return "Jump";
        if (_velocityY > 35f && FeetY < CombatSettings.GroundY - 1f) return "Fall";
        return _moving ? "Run" : "Idle";
    }

    public void ResolveBodyCollision(Enemy knight)
    {
        if (knight.IsDead) return;

        float playerTop = FeetY - CombatSettings.PlayerBodyHeight;
        float knightTop = CombatSettings.GroundY - knight.BodyHeight;
        if (FeetY <= knightTop || playerTop >= CombatSettings.GroundY) return;

        float pLeft = CenterX - CombatSettings.PlayerBodyHalfWidth;
        float pRight = CenterX + CombatSettings.PlayerBodyHalfWidth;
        float eLeft = knight.CenterX - knight.HalfWidth;
        float eRight = knight.CenterX + knight.HalfWidth;

        if (pRight > eLeft && pLeft < eRight)
        {
            float targetCenter = CenterX < knight.CenterX
                ? eLeft - CombatSettings.PlayerBodyHalfWidth
                : eRight + CombatSettings.PlayerBodyHalfWidth;
            X = Math.Clamp(targetCenter - CombatSettings.LogicalSpriteSize / 2f,
                           0f, 960f - CombatSettings.LogicalSpriteSize);
        }
    }

    public void TakeDamage(int damage)
    {
        if (Health <= 0 || _immuneRemaining > 0f) return;
        Health = Math.Max(0, Health - damage);
        _immuneRemaining = 0.45f;
    }

    public void StartDeath()
    {
        IsCharging = false;
        _motionTime = 0f;
        _motion = "Death";
        _deathTime = 0f;
    }

    public void UpdateDeath(float dt) => _deathTime += dt;

    public void Draw(SpriteSet withSpear, SpriteSet withoutSpear, bool isHoldingSpear,
                     ID2D1HwndRenderTarget target)
    {
        bool forceWithSpear = _motion == "Charge" || _motion == "Throw" || _motion == "Push";
        SpriteSet set = (isHoldingSpear || forceWithSpear) ? withSpear : withoutSpear;
        string action = Health <= 0 ? "Death" : _motion;
        if (!set.Has(action)) action = "Idle";
        float time = Health <= 0 ? _deathTime : _motionTime;
        if (action == "Charge") set.DrawFraction(action, ChargeRatio, X, Y, Facing > 0f, target);
        else set.Draw(action, time, action == "Run" ? 11f : action == "Dash" ? 16f : 10f,
                      X, Y, Facing > 0f, target, action != "Death" && action != "Throw" && action != "Push");
    }
}

