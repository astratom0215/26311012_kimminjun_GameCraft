using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Mathematics;

sealed class GameMain(Func<Campaign, Controls>? replayInput = null) : G2AppBase
{
    public override System.Drawing.Size ScreenSize => GameGlobal.ScreenSize;
    public override string GameName => GameGlobal.GameName;
    private readonly Campaign game = new();
    private readonly Music music = new();
    private readonly List<IDisposable> assets = [];
    private readonly Dictionary<Species, SpriteSet> mobs = [];
    private readonly List<G2Texture> backgrounds = [];
    private G2Texture spear = null!, arrow = null!;
    private SpriteSet armed = null!, unarmed = null!;
    private G2Font small = null!, normal = null!, title = null!;
    private ID2D1SolidColorBrush brush = null!;
    private static readonly Color4 Ink = new(.045f,.051f,.067f,.92f),
        White = new(.97f,.94f,.88f,1), Muted = new(.78f,.79f,.80f,1),
        Gold = new(.96f,.72f,.39f,1), Blood = new(.79f,.22f,.23f,1);
    private T Own<T>(T asset) where T : IDisposable { assets.Add(asset); return asset; }

    protected override void Initialize()
    {
        foreach (string file in new[] {"out_castle", "in_castle", "throne"})
            backgrounds.Add(Own(new G2Texture($"Assets/background/{file}.jpg")));
        spear = Own(new G2Texture("Assets/spear_icon.png"));
        arrow = Own(new G2Texture("Assets/Characters/mob/archer/Arrow/arrow_01.png"));
        const string pc = "Assets/Characters/main_character/";
        armed = Own(new SpriteSet(pc+"WithSpear",128,12,"Idle","Run","Jump","Fall","Dash","Death","Charge","Push","Throw"));
        unarmed = Own(new SpriteSet(pc+"WithoutSpear",128,10,"Idle","Run","Jump","Fall","Dash","Death"));
        foreach (Species kind in Enum.GetValues<Species>())
        {
            bool boss = kind == Species.Boss;
            mobs[kind] = Own(new SpriteSet("Assets/Characters/mob/" + kind.ToString().ToLowerInvariant(),
                boss ? 160 : 128, boss ? 5 : kind == Species.Tanker ? 10 : 6,
                boss ? ["Idle","Run","Attack1","Attack2","Attack3","Death"] : ["Idle","Run","Attack","Death"]));
        }
        brush = Own(RenderTarget.CreateSolidColorBrush(White));
        small = Own(new G2Font("Malgun Gothic", 14, Vortice.DirectWrite.FontWeight.Normal));
        normal = Own(new G2Font("Malgun Gothic", 20));
        title = Own(new G2Font("Georgia", 58));
    }

    private Controls ReadInput()
    {
        bool Held(Keys key) => Input.IsKeyDown(key) || Input.IsKeyPress(key);
        return new Controls((Held(Keys.D)?1:0) - (Held(Keys.A)?1:0),
            Input.IsKeyDown(Keys.Space), Input.IsKeyDown(Keys.ShiftKey),
            Input.IsButtonDown(MouseButtons.Left),
            Input.IsButtonUp(MouseButtons.Left) || (game.Player.IsCharging && !Input.IsButtonPress(MouseButtons.Left) && !Input.IsButtonDown(MouseButtons.Left)),
            Input.IsButtonDown(MouseButtons.Right), Input.IsKeyDown(Keys.E),
            Input.MousePosition.X, Input.MousePosition.Y,
            Input.IsKeyDown(Keys.Enter) || Input.IsKeyDown(Keys.R));
    }
    protected override void Update()
    {
        if (Input.IsKeyDown(Keys.Escape)) { Close(); return; }
        var controls = replayInput?.Invoke(game) ?? ReadInput();
        float dt = (float)Math.Clamp(DeltaTime, 0, .05);
        int steps = Math.Max(1,(int)MathF.Ceiling(dt * 120));
        for (int i=0; i<steps; i++) game.Tick(i == 0 ? controls : controls.HeldOnly(), dt/steps);
        music.Set(game.Phase is GamePhase.Title or GamePhase.GameOver or GamePhase.Clear ? null :
            game.Stage == 2 ? "boss_battle_bgm" : "battle_bgm");
    }
    private void Fill(float x,float y,float w,float h,Color4 c)
    {
        if (w <= 0 || h <= 0) return;
        brush.Color = c;
        RenderTarget.FillRectangle(new Rect(x,y,w,h),brush);
    }
    private static void Label(G2Font font,string text,float x,float y,float w,Color4 c,float h=30)
        => font.DrawText(text,new Rect(x,y,w,h),c);
    private void Meter(float x,float y,float w,float h,float fraction,Color4 c)
    {
        Fill(x,y,w,h,new Color4(.23f,.23f,.26f,1));
        Fill(x,y,w*Math.Clamp(fraction,0,1),h,c);
    }
    protected override void Render()
    {
        backgrounds[game.Stage].Draw(new Rect(0,0,960,640),new Rect(0,0,960,640));
        if (game.Phase == GamePhase.Title)
        {
            Fill(0,0,960,640,new Color4(.02f,.025f,.04f,.33f));
            Fill(54,150,550,318,Ink);
            Fill(54,150,4,318,Gold);
            Label(small,"성채의 집행자",84,178,440,Gold);
            Label(title,"RE:SPEAR",78,204,500,White,90);
            Label(normal,"창 한 자루로 왕좌의 방까지.",84,306,500,White);
            Label(small,"던진 창은 바닥에 떨어진다. 적을 뛰어넘어 E로 회수하자.",84,351,490,Muted);
            Label(normal,"ENTER   전투 시작",84,404,400,Gold);
            Footer(); return;
        }
        foreach (var e in game.Enemies)
        {
            if (e.State is Behavior.Warning or Behavior.Attack)
            {
                Area a = e.State == Behavior.Warning ? e.Lane : e.Blade;
                if (e.Kind == Species.Archer && e.State == Behavior.Attack) continue;
                Fill(a.X,a.Y,a.W,a.H,new Color4(1,.19f,.08f,e.State == Behavior.Warning ? .23f : .42f));
                Fill(a.X,a.Y+a.H-2,a.W,2,Gold);
                if (e.State == Behavior.Warning) Meter(a.X,a.Y-5,a.W,3,e.Time/e.Warning,Gold);
            }
        }
        foreach (var e in game.Enemies)
        {
            if (e.DeathFinished && !game.Enemies.All(v=>v.IsDead)) continue;
            if (e.Enraged)
            {
                float pulse = .45f+.2f*MathF.Sin((float)TotalTime*7);
                for(int i=0;i<9;i++)
                {
                    float phase = ((float)TotalTime*36+i*9)%60;
                    Fill(e.CenterX-38+i*9,CombatSettings.GroundY-phase,3,6,new Color4(1,.18f,.045f,pulse));
                }
            }
            e.Draw(mobs[e.Kind],RenderTarget);
            if (!e.IsDead && e.Kind!=Species.Boss)
                Meter(e.CenterX-25,CombatSettings.GroundY-e.BodyHeight-9,50,4,(float)e.Health/e.Stats.Hp,Blood);
        }
        game.Player.Draw(armed,unarmed,game.Spear.IsHeld,RenderTarget);
        game.Spear.Draw(spear,RenderTarget);
        foreach (var shot in game.Arrows)
        {
            var saved = RenderTarget.Transform;
            float cx = shot.X-shot.Facing*16;
            if (shot.Facing<0) RenderTarget.Transform=Matrix3x2.CreateScale(-1,1,new Vector2(cx,shot.Y))*saved;
            arrow.Draw(new Rect(cx-16,shot.Y-3,32,6),new Rect(14,30,37,4),1,BitmapInterpolationMode.NearestNeighbor);
            RenderTarget.Transform=saved;
        }
        Hud();
        Footer();
        if (game.Phase == GamePhase.Transition)
            Panel("구역 돌파", $"{Campaign.Names[game.Stage+1]} 진입   ·   체력 +{game.Recovered}");
        if (game.Phase == GamePhase.GameOver && game.Time > .55f)
            Panel("게임 오버","R 또는 ENTER   외성에서 다시 시작");
        if (game.Phase == GamePhase.Clear)
            Panel("게임 클리어","성채의 집행자를 쓰러뜨렸다.     R 또는 ENTER   다시 도전");
    }
    private void Panel(string heading,string body)
    {
        Fill(231,200,498,132,Ink); Fill(231,200,498,3,Gold);
        Label(normal,heading,258,226,430,Gold);
        Label(small,body,258,277,453,White);
    }
    private void Hud()
    {
        var p=game.Player;
        Fill(16,16,302,91,Ink);
        Label(small,$"0{game.Stage+1}   /   {Campaign.Names[game.Stage]}",30,24,270,Gold);
        Label(normal,$"HP   {p.Health} / 100",30,48,260,White);
        Meter(30,84,270,7,p.Health/100f,Blood);
        Fill(648,16,296,game.Enemies.Count*29+38,Ink);
        float y=26;
        foreach(var e in game.Enemies)
        {
            string phase=e.IsDead ? "  ·  처치" : e.Kind == Species.Boss ? (e.Enraged ? "  ·  2페이즈" : "  ·  1페이즈") : "";
            Label(small,$"{e.Stats.Name}{phase}     {e.Health} / {e.Stats.Hp}",662,y,275,e.Enraged?Gold:White);
            Meter(663,y+22,265,3,(float)e.Health/e.Stats.Hp,Blood); y+=29;
        }
        string ready(float t) => t<=0 ? "준비" : $"{t:0.0}초";
        Fill(16,494,928,69,Ink);
        Label(small,$"창   {game.Spear.StatusText}",30,505,195,Gold);
        Label(small,$"차징   {p.ChargeRatio:P0}",225,505,150,White);
        Meter(225,539,146,5,p.ChargeRatio,Gold);
        Label(small,$"대시   {ready(p.DashWait)}",405,505,120,White);
        Label(small,$"밀쳐내기   {ready(p.PushWait)}",548,505,152,White);
        if (game.Phase == GamePhase.Playing && game.Spear.CanPickUp(p))
            Label(normal,"E   창 회수",760,508,165,Gold);
        else if(game.Phase==GamePhase.Playing && game.Spear.State==SpearState.Dropped)
            Label(small,game.Spear.X>p.CenterX?"창 위치   →":"←   창 위치",766,510,150,Gold);
        if(music.Silent) Label(small,"오디오 출력 장치 없음",32,536,180,Muted);
    }
    private void Footer()
    {
        Fill(0,588,960,52,Ink);
        Label(small,"A/D  이동     SPACE  점프     SHIFT  대시     좌클릭  차징 / 떼어 투척     우클릭  밀쳐내기     E  회수     ESC  종료",30,604,920,Muted);
    }
    public override void Dispose()
    {
        music.Dispose();
        for (int i=assets.Count-1;i>=0;i--) assets[i].Dispose();
        base.Dispose();
    }
}
