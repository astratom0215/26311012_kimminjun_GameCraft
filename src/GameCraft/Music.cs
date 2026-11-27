using NAudio.Wave;

// Both supplied tracks are 44.1 kHz stereo PCM. Loop at the sample boundary.
sealed class Music : IDisposable
{
    private sealed class Loop(WaveFileReader source) : IWaveProvider
    {
        public WaveFormat WaveFormat => source.WaveFormat;
        public int Read(Span<byte> buffer)
        {
            int filled = 0;
            while (filled < buffer.Length && source.Length > 0)
            {
                int n = source.Read(buffer[filled..]);
                if (n == 0) source.Position = 0;
                filled += n;
            }
            return filled;
        }
    }
    private WaveOut? output;
    private WaveFileReader? reader;
    private string? playing;
    public bool Silent { get; private set; }
    public void Set(string? track)
    {
        if (playing == track) return;
        Dispose();
        playing = track;
        if (track == null) return;
        reader = new WaveFileReader(G2Util.FindFilePath("Assets/bgm/" + track + ".wav"));
        try
        {
            output = new WaveOut();
            output.Init(new Loop(reader));
            output.Volume = .48f;
            output.Play();
            Silent = false;
        }
        catch (Exception ex) when (ex is NAudio.MmException or InvalidOperationException or System.Runtime.InteropServices.COMException)
        {
            Dispose();
            playing = track;
            Silent = true;
        }
    }
    public void Dispose()
    {
        output?.Stop();
        output?.Dispose();
        output = null;
        reader?.Dispose();
        reader = null;
        playing = null;
    }
}


