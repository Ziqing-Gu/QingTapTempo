using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace QingTapTempo
{
    public sealed class ClickSynth
    {
        public const int SampleRate = 48000;
        public double Bpm = 120;
        public double Volume = 0.55;
        public int BeatsPerBar = 4;
        public bool Accent = true;
        private double phase = 1.0;
        private int beat = -1;
        private int clickAge = 100000;
        private int stress;
        public int LastBeat { get { return beat; } }
        public long BeatCount { get; private set; }
        public long SampleCount { get; private set; }
        public long LastBeatSample { get; private set; }
        public void Render(short[] output)
        {
            double increment = Math.Max(20, Math.Min(300, Bpm)) / (60.0 * SampleRate);
            double volume = Math.Max(0, Math.Min(1, Volume));
            for (int i = 0; i < output.Length; i++)
            {
                if (phase >= 1.0)
                {
                    phase -= 1.0;
                    beat = (beat + 1) % Math.Max(1, BeatsPerBar);
                    stress = !Accent?0:beat==0?2:RhythmLibrary.IsGroupStart(beat,BeatsPerBar)?1:0;
                    clickAge = 0; LastBeatSample = SampleCount; BeatCount++;
                }
                double sample = 0;
                if (clickAge < 1440)
                {
                    double t = clickAge / (double)SampleRate;
                    double envelope = Math.Min(1.0, clickAge / 48.0) * Math.Exp(-t * 180.0);
                    double f = stress==2?1760.0:stress==1?1440.0:1120.0;
                    sample = (Math.Sin(2 * Math.PI * f * t) * 0.78 + Math.Sin(2 * Math.PI * f * 2.37 * t) * 0.22) * envelope;
                    sample *= stress==2?.9:stress==1?.78:.66;
                    clickAge++;
                }
                output[i] = (short)Math.Round(sample * volume * 28000.0);
                phase += increment; SampleCount++;
            }
        }
    }

    public sealed class MetronomeEngine : IDisposable
    {
        [StructLayout(LayoutKind.Sequential, Pack = 2)]
        private struct WaveFormat
        {
            public ushort formatTag, channels;
            public uint sampleRate, bytesPerSecond;
            public ushort blockAlign, bitsPerSample, extraSize;
        }
        [StructLayout(LayoutKind.Sequential)]
        private struct WaveHeader
        {
            public IntPtr data;
            public uint bufferLength, bytesRecorded;
            public UIntPtr user;
            public uint flags, loops;
            public IntPtr next;
            public UIntPtr reserved;
        }
        [DllImport("winmm.dll")] private static extern uint waveOutOpen(out IntPtr handle, uint device, ref WaveFormat format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")] private static extern uint waveOutPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutWrite(IntPtr handle, IntPtr header, uint size);
        [StructLayout(LayoutKind.Sequential)] private struct WavePosition { public uint type, value, unused; }
        [DllImport("winmm.dll")] private static extern uint waveOutGetPosition(IntPtr handle, ref WavePosition position, uint size);
        [DllImport("winmm.dll")] private static extern uint waveOutPause(IntPtr handle);
        [DllImport("winmm.dll")] private static extern uint waveOutRestart(IntPtr handle);
        [DllImport("winmm.dll")] private static extern uint waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")] private static extern uint waveOutClose(IntPtr handle);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)] private static extern uint waveOutGetErrorText(uint error, System.Text.StringBuilder text, uint length);
        private sealed class Buffer
        {
            public IntPtr Data, Header;
            public bool Prepared;
            public short[] Samples = new short[2048];
        }
        private sealed class BeatMarker { public long Sample; public int Beat, Serial; }
        private readonly Queue<BeatMarker> visualBeats = new Queue<BeatMarker>();
        private readonly object visualLock = new object();
        private readonly object settingsLock = new object();
        private double bpm = 120, volume = 0.55;
        private int beatsPerBar = 4, pattern = 0;
        private bool accent = true;
        private volatile bool running;
        private Thread thread;
        private AutoResetEvent audioEvent;
        private IntPtr device;
        private Buffer[] buffers;
        private readonly uint headerSize = (uint)Marshal.SizeOf(typeof(WaveHeader));
        public volatile int CurrentBeat = -1;
        public volatile int BeatSerial;
        public int VisibleBeatSerial { get; private set; }
        public void SyncVisualBeat()
        {
            if (!running) return;
            long played = PlayedSamples;
            lock (visualLock)
            {
                while (visualBeats.Count > 0 && visualBeats.Peek().Sample <= played)
                {
                    BeatMarker marker = visualBeats.Dequeue();
                    CurrentBeat = marker.Beat; VisibleBeatSerial = marker.Serial;
                }
            }
        }
        private volatile string lastError;
        public string LastError { get { return lastError; } }
        public bool IsRunning { get { return running; } }
        public long PlayedSamples
        {
            get
            {
                if (device == IntPtr.Zero) return 0;
                WavePosition position = new WavePosition { type = 2 };
                Check(waveOutGetPosition(device, ref position, 12));
                return position.type == 2 ? position.value : position.type == 4 ? position.value / 4 : position.type == 1 ? position.value * 48L : 0;
            }
        }
        public void Configure(double newBpm, double newVolume, int newBeats, bool newAccent, int newPattern = 0)
        {
            lock (settingsLock)
            {
                bpm = Math.Max(20, Math.Min(300, newBpm));
                volume = Math.Max(0, Math.Min(1, newVolume));
                beatsPerBar = Math.Max(1, Math.Min(12, newBeats)); accent = newAccent; pattern = Math.Max(0, Math.Min(4, newPattern));
            }
        }
        public void Start()
        {
            if (running) return;
            Stop(); lastError = null;
            WaveFormat format = new WaveFormat { formatTag = 1, channels = 2, sampleRate = ClickSynth.SampleRate, bytesPerSecond = ClickSynth.SampleRate * 4, blockAlign = 4, bitsPerSample = 16, extraSize = 0 };
            audioEvent = new AutoResetEvent(false);
            try
            {
                Check(waveOutOpen(out device, unchecked((uint)-1), ref format, audioEvent.SafeWaitHandle.DangerousGetHandle(), IntPtr.Zero, 0x00050000));
                Check(waveOutPause(device));
                buffers = new Buffer[6];
                for (int i = 0; i < buffers.Length; i++)
                {
                    Buffer buffer = new Buffer(); buffers[i] = buffer;
                    buffer.Data = Marshal.AllocHGlobal(buffer.Samples.Length * 2);
                    buffer.Header = Marshal.AllocHGlobal((int)headerSize);
                    WaveHeader header = new WaveHeader { data = buffer.Data, bufferLength = (uint)(buffer.Samples.Length * 2) };
                    Marshal.StructureToPtr(header, buffer.Header, false);
                    Check(waveOutPrepareHeader(device, buffer.Header, headerSize)); buffer.Prepared = true;
                }
                CurrentBeat = -1; BeatSerial = 0; VisibleBeatSerial = 0; running = true;
                thread = new Thread(Run) { IsBackground = true, Name = "TapTempo Audio", Priority = ThreadPriority.AboveNormal };
                thread.Start();
            }
            catch { Stop(); throw; }
        }
        private void Run()
        {
            try
            {
                int selectedPattern; lock(settingsLock) selectedPattern=pattern;
                RhythmSynth synth = new RhythmSynth(selectedPattern);
                int index = 0; bool started = false;
                while (running)
                {
                    Buffer buffer = buffers[index];
                    WaveHeader header = (WaveHeader)Marshal.PtrToStructure(buffer.Header, typeof(WaveHeader));
                    if ((header.flags & 16) != 0) { audioEvent.WaitOne(10); continue; }
                    lock (settingsLock)
                    {
                        synth.Bpm = bpm; synth.Volume = volume;
                        synth.BeatsPerBar = beatsPerBar; synth.Accent = accent;
                    }
                    long count = synth.BeatCount;
                    synth.Render(buffer.Samples);
                    Marshal.Copy(buffer.Samples, 0, buffer.Data, buffer.Samples.Length);
                    Check(waveOutWrite(device, buffer.Header, headerSize));
                    if (count != synth.BeatCount)
                    {
                        BeatSerial = (int)(synth.BeatCount % int.MaxValue);
                        lock (visualLock) visualBeats.Enqueue(new BeatMarker { Sample = synth.LastBeatSample, Beat = synth.LastBeat, Serial = BeatSerial });
                    }
                    index = (index + 1) % buffers.Length;
                    if (index == 0 && !started) { Check(waveOutRestart(device)); started = true; }
                }
            }
            catch (Exception ex) { lastError = ex.Message; running = false; }
        }
        public void Stop()
        {
            running = false;
            if (audioEvent != null) audioEvent.Set();
            if (thread != null) { thread.Join(); thread = null; }
            if (device != IntPtr.Zero)
            {
                waveOutReset(device);
                if (buffers != null)
                {
                    foreach (Buffer buffer in buffers)
                    {
                        if (buffer == null) continue;
                        if (buffer.Prepared) waveOutUnprepareHeader(device, buffer.Header, headerSize);
                        if (buffer.Header != IntPtr.Zero) Marshal.FreeHGlobal(buffer.Header);
                        if (buffer.Data != IntPtr.Zero) Marshal.FreeHGlobal(buffer.Data);
                    }
                }
                buffers = null; waveOutClose(device); device = IntPtr.Zero;
            }
            if (audioEvent != null) { audioEvent.Dispose(); audioEvent = null; }
            lock (visualLock) visualBeats.Clear();
            VisibleBeatSerial = 0;
            CurrentBeat = -1;
        }
        private static void Check(uint error)
        {
            if (error == 0) return;
            System.Text.StringBuilder message = new System.Text.StringBuilder(256);
            waveOutGetErrorText(error, message, (uint)message.Capacity);
            throw new InvalidOperationException("音频设备不可用：" + message.ToString());
        }
        public void Dispose() { Stop(); }
    }
}




