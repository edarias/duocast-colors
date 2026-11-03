using Microsoft.Win32.SafeHandles;

namespace DuoCastColors;

/// <summary>
/// The DuoCast's lighting controller (USB 03F0:098C, interface 0). All commands are 65-byte feature
/// reports: byte 0 is the report ID (0), byte 1 is 0x04 and byte 2 the command. The mic answers a command
/// by echoing it in the next feature report, with byte 4 = 1 on success.
/// </summary>
internal sealed class DuoCast : IDisposable
{
    private const string LightingInterface = "vid_03f0&pid_098c&mi_00";
    private const int ReportLength = 65;

    public const int LedCount = 2;
    public const int FramesPerSecond = 25;
    public const int MaxFrames = 720;

    private const byte CmdEnd = 0x02, CmdCommit = 0x23, CmdUpload = 0x53, CmdSetInfo = 0x57,
                       CmdGetInfo = 0x58, CmdLive = 0xF2, CmdFactoryReset = 0xFD;

    private readonly SafeFileHandle _handle;
    private readonly object _lock = new();

    private DuoCast(SafeFileHandle handle) => _handle = handle;

    public static bool IsPresent() => Hid.FindPaths(LightingInterface).Count > 0;

    /// <summary>Opens the mic's lighting controller, or returns null if the mic is not plugged in.</summary>
    public static DuoCast? TryOpen()
    {
        string? path = Hid.FindPaths(LightingInterface).FirstOrDefault();
        if (path == null) return null;
        try { return new DuoCast(Hid.Open(path)); }
        catch (IOException) { return null; }
    }

    public void Dispose() => _handle.Dispose();

    private static byte[] Command(byte cmd, byte param = 0)
    {
        var b = new byte[ReportLength];
        b[1] = 0x04; b[2] = cmd; b[9] = param;
        return b;
    }

    private bool Verify(byte cmd)
    {
        Thread.Sleep(20);
        var r = Hid.GetFeature(_handle, ReportLength);
        bool ok = r != null && r[2] == cmd && r[4] == 1;
        if (ok) Thread.Sleep(10);
        return ok;
    }

    /// <summary>Brightness 0–100 %, as stored in the mic.</summary>
    public int? ReadBrightness()
    {
        lock (_lock)
        {
            Hid.SetFeature(_handle, Command(CmdGetInfo));
            Thread.Sleep(40);
            var r = Hid.GetFeature(_handle, ReportLength);
            if (r == null || r[2] != CmdGetInfo) return null;
            return (int)Math.Round(r[9] * 100 / 255.0);
        }
    }

    public void SetBrightness(int percent)
    {
        lock (_lock)
        {
            Hid.SetFeature(_handle, Command(CmdSetInfo, 1));
            if (!Verify(CmdSetInfo)) throw new IOException("The mic did not confirm the brightness change.");
            var b = new byte[ReportLength];
            b[13] = (byte)Math.Round(Math.Clamp(percent, 0, 100) / 100.0 * 255);
            b[17] = 0; // "reverse lights" flag, left off
            Hid.SetFeature(_handle, b);
            Thread.Sleep(5);
        }
    }

    /// <summary>Shows one frame right now. The mic keeps it only while frames keep arriving (~25 fps).</summary>
    public void ShowLive(Color led1, Color led2)
    {
        lock (_lock)
        {
            Hid.SetFeature(_handle, Command(CmdLive, 1));
            Thread.Sleep(2);
            var b = new byte[ReportLength];
            for (int i = 0; i < 14; i++)
            {
                Color c = i == 0 ? led1 : i == 1 ? led2 : Color.Black;
                b[1 + i * 4] = 0x81; b[2 + i * 4] = c.R; b[3 + i * 4] = c.G; b[4 + i * 4] = c.B;
            }
            Hid.SetFeature(_handle, b);
            Thread.Sleep(2);
        }
    }

    /// <summary>Stores an animation in the mic. It plays by itself, with no software running, until replaced.</summary>
    public void Upload(IReadOnlyList<Color[]> frames)
    {
        if (frames.Count == 0 || frames.Count > MaxFrames) throw new ArgumentOutOfRangeException(nameof(frames));
        var data = new byte[frames.Count * 8];
        for (int i = 0; i < frames.Count; i++)
            for (int led = 0; led < LedCount; led++)
            {
                int o = i * 8 + led * 4;
                Color c = frames[i][led];
                data[o] = 0x81; data[o + 1] = c.R; data[o + 2] = c.G; data[o + 3] = c.B;
            }
        int chunks = (data.Length + 63) / 64;

        lock (_lock)
        {
            var b = Command(CmdUpload);
            b[9] = (byte)(chunks & 0xFF); b[10] = (byte)(chunks >> 8);
            Hid.SetFeature(_handle, b);
            if (!Verify(CmdUpload)) throw new IOException("The mic refused to start the upload.");

            for (int k = 0; k < chunks; k++)
            {
                b = new byte[ReportLength];
                Array.Copy(data, k * 64, b, 1, Math.Min(64, data.Length - k * 64));
                Hid.SetFeature(_handle, b);
                Thread.Sleep(10);
            }

            Hid.SetFeature(_handle, Command(CmdEnd));
            if (!Verify(CmdEnd)) throw new IOException("The mic did not confirm the uploaded data.");

            Hid.SetFeature(_handle, Command(CmdCommit, 1));
            if (!Verify(CmdCommit)) throw new IOException("The mic did not save the effect.");

            b = new byte[ReportLength];
            b[1] = 0x08;
            b[60] = (byte)(1000 / FramesPerSecond);
            b[61] = (byte)(frames.Count & 0xFF); b[62] = (byte)(frames.Count >> 8);
            b[63] = 0xAA; b[64] = 0x55;
            Hid.SetFeature(_handle, b);
            Thread.Sleep(50);

            Hid.SetFeature(_handle, Command(CmdEnd));
            Verify(CmdEnd);
            Thread.Sleep(1000);
        }
    }

    public void FactoryReset()
    {
        lock (_lock)
        {
            Hid.SetFeature(_handle, Command(CmdFactoryReset));
            Thread.Sleep(1000);
        }
    }
}
