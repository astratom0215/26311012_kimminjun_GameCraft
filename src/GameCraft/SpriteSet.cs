using System.Numerics;
using Vortice.Direct2D1;
using Vortice.Mathematics;

sealed class SpriteSet : IDisposable
{
    private readonly Dictionary<string, G2Texture[]> _animations = new();
    private readonly float _size;
    private readonly float _footPadding;

    public SpriteSet(string root, float size, float padding, params string[] actions)
    {
        _size = size;
        _footPadding = padding;
        foreach (string action in actions)
        {
            var files = Directory.GetFiles(Path.Combine(AppContext.BaseDirectory, root, action), "*.png");
            Array.Sort(files, StringComparer.Ordinal);
            if (files.Length == 0) throw new InvalidDataException($"Missing animation: {root}/{action}");
            _animations[action] = files.Select(path => new G2Texture(path)).ToArray();
        }
    }

    public bool Has(string action) => _animations.ContainsKey(action);

    public void Draw(string action, float elapsed, float fps, float x, float y,
                     bool faceRight, ID2D1HwndRenderTarget target, bool loop)
    {
        var frames = _animations[action];
        int index = (int)MathF.Floor(elapsed * fps);
        index = loop ? index % frames.Length : Math.Clamp(index, 0, frames.Length - 1);
        DrawFrame(frames[index], x, y, faceRight, target);
    }

    public void DrawFraction(string action, float fraction, float x, float y,
                             bool faceRight, ID2D1HwndRenderTarget target)
    {
        var frames = _animations[action];
        int index = Math.Clamp((int)(fraction * (frames.Length - 1)), 0, frames.Length - 1);
        DrawFrame(frames[index], x, y, faceRight, target);
    }

    private void DrawFrame(G2Texture frame, float x, float y, bool faceRight,
                           ID2D1HwndRenderTarget target)
    {
        float drawX = x + 32f - _size / 2f;
        float drawY = y + CombatSettings.LogicalSpriteSize -
                      _size + _footPadding;

        var saved = target.Transform;
        try
        {
            if (!faceRight)
            {
                float pivotX = drawX + _size / 2f;
                float pivotY = drawY + _size / 2f;
                target.Transform = Matrix3x2.CreateScale(-1f, 1f,
                    new Vector2(pivotX, pivotY)) * saved;
            }

            frame.Draw(
                new Rect(drawX, drawY, _size,
                         _size),
                new Rect(0, 0, CombatSettings.SourceSpriteSize,
                         CombatSettings.SourceSpriteSize),
                1f, BitmapInterpolationMode.NearestNeighbor);
        }
        finally
        {
            target.Transform = saved;
        }
    }

    public void Dispose()
    {
        foreach (var frames in _animations.Values)
            foreach (var frame in frames)
                frame.Dispose();
        _animations.Clear();
    }
}
