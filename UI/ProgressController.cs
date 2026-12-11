using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KenshiCore.UI
{
    public sealed class ProgressController
    {
        private static ProgressController? _instance;
        public static ProgressController Instance => _instance ??= new ProgressController();
        private readonly object _lock = new();
        private int _value;
        private int _max=1;
        private string _label = "";

        //Winforms
        private ProgressBar? _bar;
        private Label? _labelCtrl;
        private System.Windows.Forms.Timer? _timer;

        // Console
        private bool _consoleMode;
        private int _lastPercent = -1;
        private int _lastStep = -1;
        private int _lastLineLength;
        private const int BarWidth = 30;

        private ProgressController() { }

        public void Build(Control? parent=null)
        {
            if(parent == null)
            {
                _consoleMode = true;
                return;
            }
            _bar = new ProgressBar
            {
                Dock = DockStyle.Fill,
                Minimum = 0,
                Maximum = 1
            };

            _labelCtrl = new Label
            {
                Dock = DockStyle.Fill,
                Text = "Ready"
            };

            parent.Controls.Add(_bar);
            parent.Controls.Add(_labelCtrl);

            _timer = new System.Windows.Forms.Timer();
            _timer.Interval = 33; // ~30fps
            _timer.Tick += (_, _) => UpdateUI();
            _timer.Start();
        }

        public static IEnumerable<int> Range(int start, int end, string? text = null)
        {
            int count = Math.Max(0, end - start);
            if (count == 0)
                yield break;

            Instance.Initialize(count);
            try
            {
                for (int i = start; i < end; i++)
                {
                    yield return i;
                    Instance.Report(i - start + 1, text);
                }
            }
            finally
            {
                Instance.Finish(text);
            }
        }
        public static void For( int start,int end,Action<int> action, string? text = null)
        {
            foreach (int i in Range(start, end, text))
                action(i);
        }
        public static IEnumerable<T> Track<T>(IEnumerable<T> items, string? text = null)
        {
            var list = items as IReadOnlyList<T> ?? items.ToList();
            foreach (int i in Range(0, list.Count, text))
                yield return list[i];
        }
        public static void ForEach<T>(IEnumerable<T> items,Action<T> action,string? text = null)
        {
            foreach (var item in Track(items, text))
                action(item);
        }
        private void Initialize(int max)
        {
            lock (_lock)
            {
                _max = Math.Max(1, max);
                _value = 0;
                _lastPercent = _lastStep = -1;
                _lastLineLength = 0;
            }
            //_max = Math.Max(1, max);
            //_value = 0;
        }
        private void Report(int value, string? text = null)
        {
            lock (_lock)
            {
                _value = value;
                if (text != null) _label = text;
                if (_consoleMode) RenderConsole(final: false);
            }
           // _value = value;
            //if (text != null)
            //    _label = text;
        }
        private void RenderConsole(bool final)
        {
            //int percent = (int)(100L * _value / _max);
            int percent = (int)Math.Clamp(100L * _value / _max, 0, 100);
            if (!final && percent == _lastPercent) return;   // nothing visible changed
            _lastPercent = percent;

            // Output redirected to a file or pipe: \r doesn't work there, so print a plain line every 10%
            if (Console.IsOutputRedirected)
            {
                int step = percent / 10;
                if (final || step != _lastStep)
                    Console.WriteLine($"{_label} {percent}% ({_value}/{_max})");
                _lastStep = step;
                return;
            }

            //int filled = percent * BarWidth / 100;
            int filled = Math.Clamp(percent * BarWidth / 100, 0, BarWidth);
            string line = $"[{new string('#', filled)}{new string('-', BarWidth - filled)}] {percent,3}% {_label}";

            int width = GetConsoleWidth();
            if (line.Length >= width) line = line[..(width - 1)];   // a wrapped line can't be overwritten with \r

            // pad so a shorter line fully erases a longer previous one
            Console.Write("\r" + line.PadRight(Math.Max(_lastLineLength, line.Length)));
            _lastLineLength = line.Length;

            if (final)
            {
                Console.WriteLine();
                _lastLineLength = 0;
            }
        }
        private void Finish(string? text = null)
        {
            //_value = _max;
            //_label = text ?? "Ready";
            lock (_lock)
            {
                _value = _max;
                if (_consoleMode)
                {
                    if (text != null) _label = text;    // keep the last label instead of "Ready"
                    RenderConsole(final: true);
                }
                else
                    _label = text ?? "Ready";
            }
        }

        private static int GetConsoleWidth()
        {
            try { return Math.Max(20, Console.WindowWidth); }
            catch { return 80; }
        }
        private void UpdateUI()
        {
            if (_bar == null || _labelCtrl == null) return;

            int value, max; string label;
            lock (_lock) { value = _value; max = _max; label = _label; }

            int min = _bar.Minimum;
            max = Math.Max(min, max);
            _bar.Maximum = max;
            _bar.Value = Math.Clamp(value, min, max);
            _labelCtrl.Text = label;
            /*
            if (_bar == null || _labelCtrl == null)
                return;

            int min = _bar.Minimum;
            int max = Math.Max(min, _max);

            _bar.Maximum = max;

            int value = Math.Clamp(_value, min, max);

            _bar.Value = value;

            _labelCtrl.Text = _label;*/
        }
    }

}
