using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace QingTapTempo
{
    public static class SelfTest
    {
        private static readonly List<string> lines = new List<string>();
        private static int failures;
        private static void Check(bool condition, string description)
        {
            lines.Add((condition ? "PASS " : "FAIL ") + description);
            if (!condition) failures++;
        }
        private static bool Near(double x, double y, double tolerance) { return Math.Abs(x - y) <= tolerance; }
        private static void EstimatorTests()
        {
            TempoEstimator tap = new TempoEstimator();
            Check(!tap.Result.HasTempo, "Empty input has no invented BPM");
            tap.Tap(0); Check(tap.Result.TotalTaps == 1 && !tap.Result.HasTempo, "First tap does not invent an interval");
            tap.Tap(0.5); Check(Near(tap.Result.Bpm, 120, 1e-8) && !tap.Result.HasRange, "Two taps produce provisional 120 BPM");
            for (int i = 2; i < 10; i++) tap.Tap(i * 0.5);
            Check(Near(tap.Result.Bpm, 120, 1e-8) && Near(tap.Result.Low, 120, 1e-8) && Near(tap.Result.High, 120, 1e-8), "Steady taps return exact 120 BPM and 120-120 range");
            int previousCount = tap.Result.TotalTaps;
            Check(tap.Tap(4.53) == TapOutcome.Ignored && tap.Result.TotalTaps == previousCount, "30 ms switch bounce is ignored without moving timestamp");
            Check(tap.Tap(double.NaN) == TapOutcome.Ignored && tap.Tap(double.PositiveInfinity) == TapOutcome.Ignored, "Non-finite timestamps rejected");
            Check(tap.Tap(9) == TapOutcome.Restarted && tap.Result.TotalTaps == 1 && !tap.Result.HasTempo, "Gap over 4 seconds resets old sample window");
            tap.Reset();
            double[] missed = { 0, .5, 1, 1.5, 2, 3, 3.5, 4, 4.5, 5 };
            foreach (double t in missed) tap.Tap(t);
            Check(Near(tap.Result.Bpm, 120, 1e-8) && tap.Result.UsedCount == 8 && tap.Result.WindowCount == 9, "Single missed beat excluded as outlier");
            tap.Reset(); tap.Tap(0); double now = 0;
            foreach (double interval in new[] { .48, .49, .50, .51, .52 }) { now += interval; tap.Tap(now); }
            Check(Near(tap.Result.Bpm, 120, 1e-7) && Near(tap.Result.Low, 60 / .516, 1e-7) && Near(tap.Result.High, 60 / .484, 1e-7), "P10-P90 range matches interpolated interval quantiles");
            for (int i = 0; i < 20; i++) { now += .6; tap.Tap(now); }
            Check(tap.Result.WindowCount == 16 && Near(tap.Result.Bpm, 100, 1e-7), "Rolling 16 intervals adapts to a changed tempo");
            foreach (double bpm in new[] { 20.0, 73.0, 300.0 })
            {
                tap.Reset(); for (int i = 0; i < 12; i++) tap.Tap(i * 60.0 / bpm);
                Check(Near(tap.Result.Bpm, bpm, 1e-7), "Tap estimation at " + bpm + " BPM");
            }
            tap.Reset(); Check(tap.Result.TotalTaps == 0 && tap.Result.WindowCount == 0 && !tap.Result.HasRange, "Explicit clear removes all statistics");
        }
        private static void SynthTests()
        {
            foreach (double bpm in new[] { 20.0, 73.0, 120.0, 299.9 })
            {
                ClickSynth synth = new ClickSynth { Bpm = bpm, Volume = .65, Accent = false };
                short[] samples = new short[ClickSynth.SampleRate * 12]; synth.Render(samples);
                List<int> onsets = new List<int>(); int silence = 10000;
                for (int i = 0; i < samples.Length; i++)
                {
                    if (Math.Abs((int)samples[i]) > 30) { if (silence > 1000) onsets.Add(i); silence = 0; }
                    else silence++;
                }
                double expectedPeriod = ClickSynth.SampleRate * 60.0 / bpm;
                bool accurate = onsets.Count >= 3;
                for (int i = 1; i < onsets.Count; i++) accurate &= Math.Abs((onsets[i] - onsets[0]) - expectedPeriod * i) <= 2;
                Check(accurate, "PCM click timing at " + bpm + " BPM has <= 2 samples cumulative error over 12 s");
                Check(samples.Max(x => Math.Abs((int)x)) < 32767, "No PCM clipping at " + bpm + " BPM");
            }
            ClickSynth silent = new ClickSynth { Volume = 0 };
            short[] mute = new short[48000]; silent.Render(mute);
            Check(mute.All(x => x == 0), "Zero volume produces exact silence");
            ClickSynth accented = new ClickSynth { Bpm = 120, Volume = 1, BeatsPerBar = 4, Accent = true };
            short[] bar = new short[96000]; accented.Render(bar);
            int firstPeak = bar.Take(1400).Max(x => Math.Abs((int)x));
            int secondPeak = bar.Skip(24000).Take(1402).Max(x => Math.Abs((int)x));
            Check(firstPeak > secondPeak * 1.15 && accented.BeatCount == 4, "First beat accent and 4 beat bar verified");
            ClickSynth changing = new ClickSynth { Bpm = 60 };
            changing.Render(new short[24000]); changing.Bpm = 120; changing.Render(new short[12002]);
            Check(changing.BeatCount == 2, "Live tempo change preserves beat phase");
        }
        private static void LayoutChecks(FrameworkElement element, FrameworkElement root)
        {
            if (element.Visibility == Visibility.Visible && element.ActualWidth > 0 && element.ActualHeight > 0)
            {
                TextBlock text = element as TextBlock;
                if (text != null && !string.IsNullOrEmpty(text.Name))
                {
                    Point at = text.TranslatePoint(new Point(), root);
                    Check(at.X >= -1 && at.Y >= -1 && at.X + text.ActualWidth <= root.ActualWidth + 1 && at.Y + text.ActualHeight <= root.ActualHeight + 1, "UI element stays inside client bounds: " + text.Name);
                    FormattedText measured = new FormattedText(text.Text, CultureInfo.CurrentUICulture, FlowDirection.LeftToRight, new Typeface(text.FontFamily, text.FontStyle, text.FontWeight, text.FontStretch), text.FontSize, text.Foreground, 1.0);
                    Check(measured.Width <= text.ActualWidth + 2, "UI text fits horizontally: " + text.Name);
                }
            }
            int count = VisualTreeHelper.GetChildrenCount(element);
            for (int i = 0; i < count; i++) { FrameworkElement child = VisualTreeHelper.GetChild(element, i) as FrameworkElement; if (child != null) LayoutChecks(child, root); }
        }
        private static void UiTests(string directory)
        {
            using (MainController controller = new MainController(false))
            {
                controller.RenderPreview(Path.Combine(directory, "preview-empty.png"), 844, 761);
                Check(controller.Find<TextBlock>("BpmText").Text == "—", "Initial UI has no fake measurement");
                double now = 0; controller.ApplyTap(now);
                foreach (double interval in new[] { .50, .501, .495, .505, .498, .503, .499, .5 }) { now += interval; controller.ApplyTap(now); }
                Check(controller.Find<TextBlock>("BpmText").Text == "120.0", "Measured BPM is displayed");
                Check(controller.Find<TextBox>("TempoInput").Text == "120.0", "Auto-follow updates metronome tempo");
                controller.Find<Button>("PlusButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(controller.Find<TextBox>("TempoInput").Text == "121.0" && controller.Find<CheckBox>("FollowCheck").IsChecked == false, "Manual increment disables auto-follow");
                controller.Find<CheckBox>("FollowCheck").IsChecked = true;
                Check(controller.Find<TextBox>("TempoInput").Text == "120.0", "Re-enabling follow restores measured tempo");
                controller.RenderPreview(Path.Combine(directory, "preview-measured.png"), 844, 761);
                LayoutChecks((FrameworkElement)controller.Window.Content, (FrameworkElement)controller.Window.Content);
                controller.RenderPreview(Path.Combine(directory, "preview-minimum.png"), 744, 731);
                LayoutChecks((FrameworkElement)controller.Window.Content, (FrameworkElement)controller.Window.Content);
                controller.Find<Button>("ResetButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(controller.Find<TextBlock>("BpmText").Text == "—" && controller.Find<TextBox>("TempoInput").Text == "120.0", "Clear resets measurements and retains metronome setting");
                controller.Find<TextBox>("TempoInput").Text = "NaN";
                controller.Find<TextBox>("TempoInput").RaiseEvent(new System.Windows.Input.KeyboardFocusChangedEventArgs(System.Windows.Input.Keyboard.PrimaryDevice, 0, controller.Find<TextBox>("TempoInput"), null) { RoutedEvent = System.Windows.Input.Keyboard.LostKeyboardFocusEvent });
                Check(controller.Find<TextBox>("TempoInput").Text == "120.0", "Invalid numeric input restores last valid tempo");
                controller.Find<ComboBox>("BarCombo").SelectedIndex=2;
                Check(controller.Find<ComboBox>("BarCombo").Items.Count==12,"Every integer meter from 1 to 12 is selectable");
                for(int bar=0;bar<12;bar++)
                {
                    controller.Find<ComboBox>("BarCombo").SelectedIndex=bar;
                    Check(controller.Find<StackPanel>("BeatDots").Children.Count==bar+1,"Classic click displays "+(bar+1)+" beat lights");
                }
                controller.Find<ComboBox>("BarCombo").SelectedIndex=2;
                for(int pattern=1;pattern<=4;pattern++)
                {
                    controller.Find<ComboBox>("PatternCombo").SelectedIndex=pattern;
                    Check(controller.Find<ComboBox>("BarCombo").IsEnabled && controller.Find<ComboBox>("BarCombo").SelectedIndex==2,"Drum choice "+pattern+" retains the selected three-beat meter");
                    Check(controller.Find<TextBlock>("PatternDescription").Text==RhythmLibrary.Describe(pattern,3),"Drum choice "+pattern+" displays its source and current meter");
                    for(int bar=0;bar<RhythmLibrary.BeatOptions.Length;bar++)
                    {
                        controller.Find<ComboBox>("BarCombo").SelectedIndex=bar;
                        Check(controller.Find<StackPanel>("BeatDots").Children.Count==RhythmLibrary.BeatOptions[bar] && controller.Find<TextBlock>("PatternDescription").Text==RhythmLibrary.Describe(pattern,RhythmLibrary.BeatOptions[bar]),"Drum choice "+pattern+": controls reflect "+RhythmLibrary.BeatOptions[bar]+" beats");
                    }
                    controller.Find<ComboBox>("BarCombo").SelectedIndex=2;
                }
                controller.RenderPreview(Path.Combine(directory,"preview-drums.png"),844,761);
                LayoutChecks((FrameworkElement)controller.Window.Content,(FrameworkElement)controller.Window.Content);
                controller.Find<ComboBox>("BarCombo").SelectedIndex=11;
                controller.RenderPreview(Path.Combine(directory,"preview-12beats.png"),744,731);
                LayoutChecks((FrameworkElement)controller.Window.Content,(FrameworkElement)controller.Window.Content);
                foreach(int beats in new[]{5,7,9,11})
                {
                    controller.Find<ComboBox>("BarCombo").SelectedIndex=beats-1;
                    Check(controller.Find<CheckBox>("AccentCheck").Content.ToString()=="分组重音","Odd meter shows group-accent control");
                    for(int i=1;i<beats;i++)Check((controller.Find<StackPanel>("BeatDots").Children[i] as FrameworkElement).Margin.Left==(RhythmLibrary.IsGroupStart(i,beats)?12:4),"Beat-light gap marks group boundary for "+beats+" / "+i);
                    controller.RenderPreview(Path.Combine(directory,"preview-grouped-"+beats+".png"),744,731);
                    LayoutChecks((FrameworkElement)controller.Window.Content,(FrameworkElement)controller.Window.Content);
                }
                controller.Find<ComboBox>("BarCombo").SelectedIndex=2;
                controller.Find<ComboBox>("PatternCombo").SelectedIndex=0;
                Check(controller.Find<ComboBox>("BarCombo").IsEnabled && controller.Find<ComboBox>("BarCombo").SelectedIndex==2,"Returning to classic click restores the previous three-beat meter");
                controller.Find<Slider>("VolumeSlider").Value=0;
                controller.Find<Button>("PlayButton").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                controller.Find<ComboBox>("PatternCombo").SelectedIndex=2;
                Check(controller.Find<TextBlock>("PlaybackState").Text=="播放中","Changing rhythm during playback safely restarts the selected pattern");
                controller.Find<ComboBox>("BarCombo").SelectedIndex=11;
                Check(controller.Find<TextBlock>("PlaybackState").Text=="播放中" && controller.Find<StackPanel>("BeatDots").Children.Count==12,"Changing meter during playback restarts with twelve beat lights");
                controller.StopPlayback();
                Check(controller.Find<TextBlock>("PlaybackState").Text=="已停止","Drum playback can be stopped from the same controls");
                controller.Window.Close();
            }
        }
        private static void DeviceTests()
        {
            using (MetronomeEngine engine = new MetronomeEngine())
            {
                try
                {
                    for (int i = 0; i < 5; i++)
                    {
                        engine.Configure(i==4?300:120+i*30, 0, i==4?12:4, true, i); engine.Start(); Thread.Sleep(2200);
                        long played = engine.PlayedSamples;
                        engine.SyncVisualBeat();
                        Check(engine.VisibleBeatSerial > 0 && engine.VisibleBeatSerial <= engine.BeatSerial && engine.CurrentBeat >= 0, "Visual beat follows actual device playback, cycle " + (i + 1));
                        if(i==4)Check(engine.CurrentBeat>=8 && engine.CurrentBeat<12,"Hardware playback reaches the newly enabled beats 9–12");
                        lines.Add("INFO audio cycle " + (i + 1) + ": generated beats=" + engine.BeatSerial + ", device played samples=" + played + ", error=" + engine.LastError);
                        Check(engine.IsRunning && engine.BeatSerial >= 4 && played >= 72000 && engine.LastError == null, "Windows audio device sustains PCM stream through 4+ beats and >= 1.5 s hardware progress, cycle " + (i + 1));
                        if (i == 0)
                        {
                            long startPosition = engine.PlayedSamples;
                            System.Diagnostics.Stopwatch realTime = System.Diagnostics.Stopwatch.StartNew();
                            Thread.Sleep(2400);
                            long advanced = engine.PlayedSamples - startPosition;
                            double expected = realTime.Elapsed.TotalSeconds * ClickSynth.SampleRate;
                            lines.Add("INFO steady device samples=" + advanced + ", expected=" + expected.ToString("0") + ", ratio=" + (advanced / expected).ToString("0.000"));
                            Check(Math.Abs(advanced - expected) <= ClickSynth.SampleRate * 0.1, "Sustained device audio clock matches wall clock within 100 ms");
                        }
                        engine.Configure(90, 0, i==0?3:4, false, i); Thread.Sleep(30); engine.Stop();
                        Check(!engine.IsRunning && engine.CurrentBeat == -1, "Stop flushes and closes audio, cycle " + (i + 1));
                    }
                }
                catch (Exception ex) { Check(false, "Windows audio device test: " + ex.Message); }
            }
        }
        public static int Run(string directory)
        {
            Directory.CreateDirectory(directory);
            try
            {
                EstimatorTests(); SynthTests(); RhythmTests.Run(directory, Check); UiTests(directory); DeviceTests();
            }
            catch (Exception ex) { Check(false, ex.ToString()); }
            lines.Add("TOTAL: " + lines.Count(x => x.StartsWith("PASS ")) + " passed, " + failures + " failed.");
            File.WriteAllLines(Path.Combine(directory, "self-test.txt"), lines.ToArray(), new UTF8Encoding(false));
            return failures == 0 ? 0 : 1;
        }
    }
}





