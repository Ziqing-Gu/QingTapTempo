using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

[assembly: AssemblyTitle("拍速节拍器")]
[assembly: AssemblyDescription("空格打拍、BPM 区间与可播放节拍器")]
[assembly: AssemblyCompany("Qing Audio")]
[assembly: AssemblyProduct("拍速节拍器")]
[assembly: AssemblyVersion("1.0.6.0")]
[assembly: AssemblyFileVersion("1.0.6.0")]
[assembly: AssemblyInformationalVersion("1.0.6")]

namespace QingTapTempo
{
    public sealed class MainController : IDisposable
    {
        public Window Window { get; private set; }
        private readonly TempoEstimator estimator = new TempoEstimator();
        private readonly MetronomeEngine engine = new MetronomeEngine();
        private readonly Stopwatch clock = Stopwatch.StartNew();
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private readonly TextBlock bpmText, rangeText, qualityText, countText, rangeNote, statusText, modeText, playbackState, volumeText, tapHint;
        private readonly Button tapButton, playButton;
        private readonly TextBox tempoInput;
        private readonly CheckBox followCheck, accentCheck;
        private readonly Slider volumeSlider;
        private readonly ComboBox barCombo, patternCombo;
        private readonly TextBlock patternDescription;
        private readonly StackPanel beatDots;
        private double playbackBpm = 120;
        private double flashUntil, beatUntil;
        private int lastBeatSerial;
        private bool updating, disposed;
        private string reportedAudioError;
        private static readonly Brush Mint = BrushFrom("#8EE6C1");
        private static readonly Brush LightMint = BrushFrom("#C5FFE6");
        private static readonly Brush Gold = BrushFrom("#EABF83");
        private static readonly Brush Dim = BrushFrom("#3B4B47");
        private static readonly Brush Muted = BrushFrom("#93A5A3");
        public MainController(bool interactive)
        {
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("MainWindow.xaml"))
                Window = (Window)XamlReader.Load(stream);
            using (Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("app.ico"))
                if (stream != null) { BitmapFrame frame = BitmapFrame.Create(stream, BitmapCreateOptions.None, BitmapCacheOption.OnLoad); frame.Freeze(); Window.Icon = frame; }
            bpmText = Find<TextBlock>("BpmText"); rangeText = Find<TextBlock>("RangeText"); qualityText = Find<TextBlock>("QualityText");
            countText = Find<TextBlock>("CountText"); rangeNote = Find<TextBlock>("RangeNote"); statusText = Find<TextBlock>("StatusText");
            modeText = Find<TextBlock>("TempoModeText"); playbackState = Find<TextBlock>("PlaybackState"); volumeText = Find<TextBlock>("VolumeText"); tapHint = Find<TextBlock>("TapHint");
            tapButton = Find<Button>("TapButton"); playButton = Find<Button>("PlayButton"); tempoInput = Find<TextBox>("TempoInput");
            followCheck = Find<CheckBox>("FollowCheck"); accentCheck = Find<CheckBox>("AccentCheck"); volumeSlider = Find<Slider>("VolumeSlider");
            patternCombo = Find<ComboBox>("PatternCombo"); patternDescription = Find<TextBlock>("PatternDescription");
            barCombo = Find<ComboBox>("BarCombo"); beatDots = Find<StackPanel>("BeatDots");
            tapButton.Click += delegate { Tap(); };
            playButton.Click += delegate { if (engine.IsRunning || CommitTempo()) TogglePlayback(); };
            Find<Button>("MinusButton").Click += delegate { AdjustTempo(-1); };
            Find<Button>("PlusButton").Click += delegate { AdjustTempo(1); };
            Find<Button>("ResetButton").Click += delegate { ResetTaps(); };
            tempoInput.LostKeyboardFocus += delegate { CommitTempo(); };
            followCheck.Checked += delegate { if (!updating && estimator.Result.HasTempo) FollowEstimate(); };
            followCheck.Unchecked += delegate { if (!updating) modeText.Text = "手动速度 · 支持 20–300 BPM"; };
            accentCheck.Checked += delegate { ConfigureAudio(); };
            accentCheck.Unchecked += delegate { ConfigureAudio(); };
            volumeSlider.ValueChanged += delegate { volumeText.Text = Math.Round(volumeSlider.Value).ToString() + "%"; ConfigureAudio(); };
            barCombo.SelectionChanged += delegate { ChangeBar(); };
            patternCombo.SelectionChanged += delegate { ChangePattern(); };
            Window.PreviewKeyDown += OnKeyDown;
            Window.Closed += delegate { Dispose(); };
            Window.Loaded += delegate
            {
                Rect area = SystemParameters.WorkArea;
                Window.MinHeight = Math.Min(Window.MinHeight, Math.Max(560, area.Height));
                Window.MinWidth = Math.Min(Window.MinWidth, Math.Max(640, area.Width));
                Window.Height = Math.Min(Window.Height, area.Height);
                Window.Width = Math.Min(Window.Width, area.Width);
            };
            RebuildDots(); ConfigureAudio();
            timer.Interval = TimeSpan.FromMilliseconds(16);
            timer.Tick += OnTimer;
            if (interactive) timer.Start();
        }
        public T Find<T>(string name) where T : FrameworkElement { return (T)Window.FindName(name); }
        private static Brush BrushFrom(string color) { SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(color); b.Freeze(); return b; }
        private int BeatsPerBar { get { return int.Parse(((ComboBoxItem)barCombo.SelectedItem).Tag.ToString(), CultureInfo.InvariantCulture); } }
        private void ConfigureAudio() { engine.Configure(playbackBpm, volumeSlider.Value / 100.0, BeatsPerBar, accentCheck.IsChecked == true, patternCombo.SelectedIndex); }
        private void ChangePattern()
        {
            bool wasPlaying=engine.IsRunning;
            if(wasPlaying) StopPlayback();
            int selected=patternCombo.SelectedIndex;
            accentCheck.Content=RhythmLibrary.HasGrouping(BeatsPerBar)?"分组重音":selected>0?"首拍强调":"首拍重音";
            patternDescription.Text=RhythmLibrary.Describe(selected,BeatsPerBar);
            RebuildDots();ConfigureAudio();
            if(wasPlaying)TogglePlayback();
            else statusText.Text="已选择："+RhythmLibrary.Names[selected]+" · 回车播放";
        }
        private void ChangeBar()
        {
            bool wasPlaying=engine.IsRunning;
            if(wasPlaying)StopPlayback();
            accentCheck.Content=RhythmLibrary.HasGrouping(BeatsPerBar)?"分组重音":patternCombo.SelectedIndex>0?"首拍强调":"首拍重音";
            patternDescription.Text=RhythmLibrary.Describe(patternCombo.SelectedIndex,BeatsPerBar);
            RebuildDots();ConfigureAudio();
            if(wasPlaying)TogglePlayback();
        }
        private void Tap() { ApplyTap(clock.Elapsed.TotalSeconds); }
        public void ApplyTap(double time)
        {
            TapOutcome outcome = estimator.Tap(time);
            if (outcome == TapOutcome.Ignored) return;
            flashUntil = clock.Elapsed.TotalSeconds + 0.085; tapButton.Background = LightMint;
            TempoResult result = estimator.Result;
            tapHint.Text = "已打 " + result.TotalTaps + " 拍 · 继续按空格键";
            statusText.Text = outcome == TapOutcome.Restarted ? "已开始新一轮打拍。" : "空格打拍  ·  回车播放 / 停止  ·  Esc 停止";
            UpdateEstimate();
            if (followCheck.IsChecked == true && result.HasTempo) FollowEstimate();
        }
        private void UpdateEstimate()
        {
            TempoResult r = estimator.Result;
            bpmText.Text = r.HasTempo ? r.Bpm.ToString("0.0", CultureInfo.InvariantCulture) : "—";
            bpmText.FontSize = r.Bpm >= 1000 ? 49 : 67;
            rangeText.Text = r.HasRange ? r.Low.ToString("0.0", CultureInfo.InvariantCulture) + " – " + r.High.ToString("0.0", CultureInfo.InvariantCulture) : "—  –  —";
            rangeText.FontSize = r.High >= 1000 ? 23 : 31;
            countText.Text = r.TotalTaps + " 次打拍  ·  " + r.UsedCount + " / " + r.WindowCount + " 个有效间隔";
            if (!r.HasTempo) qualityText.Text = r.TotalTaps == 0 ? "按空格键，开始第一次打拍" : "第一拍已记录，请继续";
            else if (r.UsedCount < 3) qualityText.Text = "初步估计 · 继续打到至少 4 拍";
            else if (r.UsedCount < 7) qualityText.Text = "区间已生成 · 建议打到 8 拍以上";
            else
            {
                double spread = (r.High - r.Low) / r.Bpm;
                qualityText.Text = spread < 0.04 ? "打拍稳定" : spread < 0.12 ? "有轻微波动 · 可继续打拍" : "波动较大 · 保持均匀打拍";
            }
            rangeNote.Text = r.HasRange ? "近期有效打拍的主要波动范围，已过滤明显异常" : "至少打 4 拍，显示实际打拍的波动范围";
        }
        private void FollowEstimate()
        {
            double value = estimator.Result.Bpm;
            if (value < 20 || value > 300)
            {
                modeText.Text = "测得速度超出 20–300 BPM";
                statusText.Text = "测得速度超出播放范围，节拍器保持当前速度。";
                return;
            }
            SetTempo(value, false);
            modeText.Text = "正在跟随打拍速度";
        }
        private void SetTempo(double value, bool manual)
        {
            playbackBpm = Math.Round(Math.Max(20, Math.Min(300, value)), 1, MidpointRounding.AwayFromZero);
            tempoInput.Text = playbackBpm.ToString("0.0", CultureInfo.InvariantCulture);
            if (manual)
            {
                updating = true; followCheck.IsChecked = false; updating = false;
                modeText.Text = "手动速度 · 支持 20–300 BPM";
            }
            ConfigureAudio();
        }
        private void AdjustTempo(double amount)
        {
            CommitTempo(); SetTempo(playbackBpm + amount, true);
        }
        private bool CommitTempo()
        {
            double value;
            string text = tempoInput.Text.Trim();
            bool valid = double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out value) || double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out value);
            if (!valid || double.IsNaN(value) || double.IsInfinity(value) || value < 20 || value > 300)
            {
                tempoInput.Text = playbackBpm.ToString("0.0", CultureInfo.InvariantCulture);
                statusText.Text = "请输入 20–300 之间的 BPM，例如 120 或 92.5。";
                return false;
            }
            if (Math.Abs(value - playbackBpm) > 0.0001) SetTempo(value, true);
            else tempoInput.Text = playbackBpm.ToString("0.0", CultureInfo.InvariantCulture);
            return true;
        }
        private void TogglePlayback()
        {
            if (engine.IsRunning) { StopPlayback(); return; }
            try
            {
                ConfigureAudio(); reportedAudioError = null; engine.Start(); lastBeatSerial = 0;
                playButton.Content = "■   停止节拍器"; playButton.Background = Gold;
                playbackState.Text = "播放中"; playbackState.Foreground = Mint;
                statusText.Text = "节拍器播放中 · Esc 可立即停止";
            }
            catch (Exception ex) { StopPlayback(); statusText.Text = ex.Message; }
        }
        public void StopPlayback()
        {
            engine.Stop(); playButton.Content = "▶   播放节拍器"; playButton.Background = Mint;
            playbackState.Text = "已停止"; playbackState.Foreground = Muted;
            statusText.Text = "已停止播放 · 空格打拍，回车再次播放";
            PaintDots(-1);
        }
        private void ResetTaps()
        {
            estimator.Reset(); UpdateEstimate();
            tapHint.Text = "点击这里，或按空格键";
            statusText.Text = "打拍统计已清空 · 节拍器设置保留";
            modeText.Text = followCheck.IsChecked == true ? "等待新一轮打拍" : "手动速度 · 支持 20–300 BPM";
        }
        private void OnKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Space && Keyboard.Modifiers == ModifierKeys.None)
            {
                e.Handled = true;
                if (!e.IsRepeat) Tap();
            }
            else if (e.Key == Key.Escape)
            {
                e.Handled = true; tempoInput.Text = playbackBpm.ToString("0.0", CultureInfo.InvariantCulture); StopPlayback();
            }
            else if (e.Key == Key.Enter && !e.IsRepeat)
            {
                e.Handled = true;
                if (tempoInput.IsKeyboardFocusWithin)
                {
                    if (CommitTempo()) { Window.Focus(); statusText.Text = "速度已确认 · 再按回车播放 / 停止"; }
                }
                else if (CommitTempo()) TogglePlayback();
            }
            else if (e.Key == Key.R && Keyboard.Modifiers == ModifierKeys.Control)
            {
                e.Handled = true; if (!e.IsRepeat) ResetTaps();
            }
        }
        private void RebuildDots()
        {
            beatDots.Children.Clear();
            for (int i = 0; i < BeatsPerBar; i++)
                beatDots.Children.Add(new Ellipse { Width = 10, Height = 10, Margin = new Thickness(i>0 && RhythmLibrary.IsGroupStart(i,BeatsPerBar)?12:4, 0, 4, 0), Fill = Dim });
        }
        private void PaintDots(int active)
        {
            for (int i = 0; i < beatDots.Children.Count; i++)
                ((Ellipse)beatDots.Children[i]).Fill = i == active ? (accentCheck.IsChecked == true ? (i==0?Gold:RhythmLibrary.IsGroupStart(i,BeatsPerBar)?LightMint:Mint) : Mint) : Dim;
        }
        private void OnTimer(object sender, EventArgs e)
        {
            double now = clock.Elapsed.TotalSeconds;
            if (now > flashUntil) tapButton.Background = Mint;
            if (engine.IsRunning)
            {
                try { engine.SyncVisualBeat(); }
                catch (Exception ex) { StopPlayback(); statusText.Text = ex.Message; }
            }
            if (engine.IsRunning && lastBeatSerial != engine.VisibleBeatSerial)
            {
                lastBeatSerial = engine.VisibleBeatSerial; beatUntil = now + 0.1; PaintDots(engine.CurrentBeat);
            }
            else if (now > beatUntil) PaintDots(-1);
            if (engine.LastError != null && reportedAudioError != engine.LastError)
            {
                reportedAudioError = engine.LastError; StopPlayback(); statusText.Text = reportedAudioError;
            }
        }
        public void RenderPreview(string path, double width, double height)
        {
            FrameworkElement content = (FrameworkElement)Window.Content;
            Window.Content = null; Window.ApplyTemplate(); Window.UpdateLayout();
            content.Resources = Window.Resources;
            TextElement.SetForeground(content, Window.Foreground);
            TextElement.SetFontFamily(content, Window.FontFamily);
            TextElement.SetFontSize(content, Window.FontSize);
            content.InvalidateMeasure();
            content.Measure(new Size(width, height)); content.Arrange(new Rect(0, 0, width, height)); content.UpdateLayout();
            File.WriteAllText(System.IO.Path.ChangeExtension(path, ".layout.txt"), "width=" + width + " actual=" + content.ActualWidth + " height=" + height + " actual=" + content.ActualHeight + " desired=" + content.DesiredSize + " parent=" + VisualTreeHelper.GetParent(content));
            DrawingVisual drawing = new DrawingVisual();
            using (DrawingContext context = drawing.RenderOpen())
            {
                context.DrawRectangle(Window.Background, null, new Rect(0, 0, width, height));
                context.DrawRectangle(new VisualBrush(content), null, new Rect(content.Margin.Left, content.Margin.Top, content.ActualWidth, content.ActualHeight));
            }
            RenderTargetBitmap bitmap = new RenderTargetBitmap((int)width, (int)height, 96, 96, PixelFormats.Pbgra32);
            bitmap.Render(drawing); PngBitmapEncoder encoder = new PngBitmapEncoder(); encoder.Frames.Add(BitmapFrame.Create(bitmap));
            using (FileStream file = File.Create(path)) encoder.Save(file);
            Window.Content = content;
        }
        public void Dispose()
        {
            if (disposed) return; disposed = true; timer.Stop(); engine.Dispose();
        }
    }
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            if (args.Length >= 2 && args[0] == "--self-test") return SelfTest.Run(args[1]);
            Application app = new Application();
            app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
            {
                MessageBox.Show(e.Exception.Message, "拍速节拍器", MessageBoxButton.OK, MessageBoxImage.Error); e.Handled = true;
            };
            using (MainController controller = new MainController(true)) return app.Run(controller.Window);
        }
    }
}






