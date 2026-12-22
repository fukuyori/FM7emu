// FM7emu loopback diagnostic (MIT). Uses NAudio 2.2.1 (see LICENSE.NAudio.txt).
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;
using NAudio.CoreAudioApi;
using NAudio.Wave;

static class Program
{
    [DllImport("kernel32.dll")]
    static extern void GetSystemTimePreciseAsFileTime(out long value);
    static long UnixUs()
    {
        GetSystemTimePreciseAsFileTime(out long value);
        return (value - 116_444_736_000_000_000) / 10;
    }
    static long Qpc100ns() => (long)((Int128)Stopwatch.GetTimestamp() * 10_000_000 / Stopwatch.Frequency);
    static void JsonFile(string path, object value) => File.WriteAllText(path, JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));
    static object Endpoint(MMDevice d) => new { id = d.ID, name = d.FriendlyName,
        volume = d.AudioEndpointVolume.MasterVolumeLevelScalar, muted = d.AudioEndpointVolume.Mute };

    [MTAThread]
    static int Main(string[] args)
    {
        if (args.Length == 1 && args[0] == "--help")
        {
            Console.WriteLine("LoopbackCapture OUTPUT_DIR MAX_SECONDS -- COMMAND [ARG ...]\nRecords default render endpoint packets and launches the specified test. Does not change volume/mute.\nRaw WAV omits unobserved intervals; packets.jsonl retains positions, QPC times and flags.");
            return 0;
        }
        if (args.Length < 4 || args[2] != "--" || !double.TryParse(args[1], out double limit) || limit <= 0 || limit > 360)
            throw new ArgumentException("Use --help; maximum capture duration is 360 seconds.");
        string output = Path.GetFullPath(args[0]);
        if (Directory.Exists(output)) throw new IOException("Output directory already exists: " + output);
        Directory.CreateDirectory(output);
        using var enumerator = new MMDeviceEnumerator();
        using var device = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
        using var multimedia = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Multimedia);
        object before = Endpoint(device);
        using var client = device.AudioClient;
        WaveFormat format = client.MixFormat;
        client.Initialize(AudioClientShareMode.Shared, AudioClientStreamFlags.Loopback, 1_000_000, 0, format, Guid.Empty);
        var capture = client.AudioCaptureClient;
        using var writer = new WaveFileWriter(Path.Combine(output, "capture.wav"), format);
        using var packets = new StreamWriter(Path.Combine(output, "packets.jsonl"));
        var info = new ProcessStartInfo(args[3]) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true };
        foreach (string arg in args.Skip(4)) info.ArgumentList.Add(arg);
        Process? child = null;
        long started = Qpc100ns(), childStarted = 0, childEnded = 0, totalFrames = 0, lastEnd = -1;
        int packetCount = 0, discontinuities = 0, timestampErrors = 0;
        long missingFrames = 0;
        string? error = null;
        Task<string>? stdout = null, stderr = null;
        try
        {
            client.Start();
            Console.WriteLine("CAPTURE-READY");
            Console.Out.Flush();
            while (Qpc100ns() - started < (long)(limit * 10_000_000))
            {
                if (child == null && Qpc100ns() - started >= 2_500_000)
                {
                    childStarted = Qpc100ns();
                    child = Process.Start(info) ?? throw new IOException("Could not start test process");
                    stdout = child.StandardOutput.ReadToEndAsync();
                    stderr = child.StandardError.ReadToEndAsync();
                }
                while (capture.GetNextPacketSize() > 0)
                {
                    IntPtr ptr = capture.GetBuffer(out int frames, out AudioClientBufferFlags flags, out long position, out long qpc);
                    try
                    {
                        long readQpc = Qpc100ns();
                        long readUnixUs = UnixUs();
                        byte[] bytes = new byte[checked(frames * format.BlockAlign)];
                        bool silent = (flags & AudioClientBufferFlags.Silent) != 0;
                        if (!silent) Marshal.Copy(ptr, bytes, 0, bytes.Length);
                        long delta = lastEnd < 0 ? 0 : position - lastEnd;
                        packets.WriteLine(JsonSerializer.Serialize(new { packet = packetCount, wav_frame = totalFrames,
                            frames, device_position = position, qpc_100ns = qpc, read_qpc_100ns = readQpc,
                            read_unix_us = readUnixUs,
                            missing_frames_before = delta, flags = (int)flags, silent }));
                        writer.Write(bytes, 0, bytes.Length);
                        if ((flags & AudioClientBufferFlags.DataDiscontinuity) != 0) discontinuities++;
                        if ((flags & AudioClientBufferFlags.TimestampError) != 0) timestampErrors++;
                        if (delta > 0) missingFrames += delta;
                        lastEnd = position + frames;
                        totalFrames += frames;
                        packetCount++;
                    }
                    finally { capture.ReleaseBuffer(frames); }
                }
                if (child != null && child.HasExited)
                {
                    if (childEnded == 0) childEnded = Qpc100ns();
                    if (Qpc100ns() - childEnded > 5_000_000) break;
                }
                Thread.Sleep(2);
            }
            if (child == null || !child.HasExited) throw new TimeoutException("Test did not finish within capture deadline");
        }
        catch (Exception ex)
        {
            error = ex.ToString();
            if (child != null && !child.HasExited) child.Kill(entireProcessTree: true);
        }
        finally
        {
            client.Stop();
            using var defaultAfter = enumerator.GetDefaultAudioEndpoint(DataFlow.Render, Role.Console);
            if (child != null) child.WaitForExit();
            if (stdout != null) File.WriteAllText(Path.Combine(output, "child.log"), stdout.GetAwaiter().GetResult());
            if (stderr != null) File.WriteAllText(Path.Combine(output, "child.err"), stderr.GetAwaiter().GetResult());
            JsonFile(Path.Combine(output, "capture.json"), new { format = new { format.SampleRate, format.Channels,
                format.BitsPerSample, format.BlockAlign, encoding = format.Encoding.ToString(), description = format.ToString() },
                endpoint_before = before, endpoint_after = Endpoint(device), multimedia_endpoint = Endpoint(multimedia),
                default_endpoint_after = defaultAfter.ID,
                started_qpc_100ns = started, child_started_qpc_100ns = childStarted, child_ended_qpc_100ns = childEnded,
                stopped_qpc_100ns = Qpc100ns(), packet_count = packetCount, frames = totalFrames,
                discontinuities, timestamp_errors = timestampErrors, missing_frames = missingFrames,
                child_pid = child?.Id, child_exit = child?.ExitCode, error,
                note = "Packet data is contiguous in capture.wav; unobserved intervals are not synthesized as silence. Loopback records the whole selected endpoint; physical speakers and subjective listening are separate." });
            child?.Dispose();
        }
        Console.WriteLine($"CAPTURE-END packets={packetCount} frames={totalFrames} missing={missingFrames} discontinuities={discontinuities} timestamp_errors={timestampErrors}");
        return error == null ? 0 : 1;
    }
}
