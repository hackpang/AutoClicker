using System;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace AutoClicker
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new ClickerForm());
        }
    }

    internal sealed class ClickerForm : Form
    {
        private readonly RadioButton fixedModeButton;
        private readonly RadioButton randomModeButton;
        private readonly TextBox minutesBox;
        private readonly TextBox secondsBox;
        private readonly TextBox randomMinimumBox;
        private readonly TextBox randomMaximumBox;
        private readonly Button startButton;
        private readonly Button stopButton;
        private readonly Button exitButton;
        private readonly Label statusLabel;
        private readonly Label countdownLabel;
        private readonly System.Windows.Forms.Timer timer;
        private readonly Stopwatch stopwatch;
        private readonly Random random;
        private enum ClickPhase
        {
            Waiting,
            MovedRight,
            ReturnedToOrigin
        }

        private TimeSpan interval;
        private TimeSpan nextClickAt;
        private TimeSpan nextPhaseAt;
        private int randomMinimumSeconds;
        private int randomMaximumSeconds;
        private NativePoint clickOrigin;
        private ClickPhase clickPhase;
        private bool isRunning;

        public ClickerForm()
        {
            Text = "定时鼠标点击器";
            ClientSize = new Size(520, 370);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Microsoft YaHei UI", 9F);

            Icon applicationIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (applicationIcon != null)
            {
                Icon = applicationIcon;
                FormClosed += delegate { applicationIcon.Dispose(); };
            }

            Label heading = new Label();
            heading.Text = "按设定间隔点击当前鼠标指针所在位置";
            heading.Location = new Point(24, 20);
            heading.Size = new Size(472, 28);
            heading.Font = new Font(Font, FontStyle.Bold);
            Controls.Add(heading);

            fixedModeButton = new RadioButton();
            fixedModeButton.Appearance = Appearance.Button;
            fixedModeButton.Text = "固定时间";
            fixedModeButton.TextAlign = ContentAlignment.MiddleCenter;
            fixedModeButton.Location = new Point(32, 54);
            fixedModeButton.Size = new Size(220, 34);
            fixedModeButton.Checked = true;
            fixedModeButton.CheckedChanged += ModeButton_CheckedChanged;
            Controls.Add(fixedModeButton);

            randomModeButton = new RadioButton();
            randomModeButton.Appearance = Appearance.Button;
            randomModeButton.Text = "随机时间";
            randomModeButton.TextAlign = ContentAlignment.MiddleCenter;
            randomModeButton.Location = new Point(268, 54);
            randomModeButton.Size = new Size(220, 34);
            randomModeButton.CheckedChanged += ModeButton_CheckedChanged;
            Controls.Add(randomModeButton);

            Label intervalLabel = new Label();
            intervalLabel.Text = "固定间隔：";
            intervalLabel.Location = new Point(32, 105);
            intervalLabel.Size = new Size(82, 24);
            intervalLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(intervalLabel);

            minutesBox = new TextBox();
            minutesBox.Text = "1";
            minutesBox.Location = new Point(120, 101);
            minutesBox.Size = new Size(75, 25);
            minutesBox.TextAlign = HorizontalAlignment.Right;
            Controls.Add(minutesBox);

            Label minutesUnitLabel = new Label();
            minutesUnitLabel.Text = "分";
            minutesUnitLabel.Location = new Point(199, 105);
            minutesUnitLabel.Size = new Size(24, 24);
            minutesUnitLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(minutesUnitLabel);

            secondsBox = new TextBox();
            secondsBox.Text = "0";
            secondsBox.Location = new Point(247, 101);
            secondsBox.Size = new Size(75, 25);
            secondsBox.TextAlign = HorizontalAlignment.Right;
            Controls.Add(secondsBox);

            Label secondsUnitLabel = new Label();
            secondsUnitLabel.Text = "秒";
            secondsUnitLabel.Location = new Point(326, 105);
            secondsUnitLabel.Size = new Size(24, 24);
            secondsUnitLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(secondsUnitLabel);

            Label randomRangeLabel = new Label();
            randomRangeLabel.Text = "随机范围（秒）：";
            randomRangeLabel.Location = new Point(32, 148);
            randomRangeLabel.Size = new Size(102, 24);
            randomRangeLabel.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(randomRangeLabel);

            randomMinimumBox = new TextBox();
            randomMinimumBox.Text = "0";
            randomMinimumBox.Location = new Point(140, 144);
            randomMinimumBox.Size = new Size(75, 25);
            randomMinimumBox.TextAlign = HorizontalAlignment.Right;
            Controls.Add(randomMinimumBox);

            Label rangeSeparatorLabel = new Label();
            rangeSeparatorLabel.Text = "至";
            rangeSeparatorLabel.Location = new Point(222, 148);
            rangeSeparatorLabel.Size = new Size(24, 24);
            rangeSeparatorLabel.TextAlign = ContentAlignment.MiddleCenter;
            Controls.Add(rangeSeparatorLabel);

            randomMaximumBox = new TextBox();
            randomMaximumBox.Text = "0";
            randomMaximumBox.Location = new Point(253, 144);
            randomMaximumBox.Size = new Size(75, 25);
            randomMaximumBox.TextAlign = HorizontalAlignment.Right;
            Controls.Add(randomMaximumBox);

            Label randomRangeHint = new Label();
            randomRangeHint.Text = "秒（1–1799）";
            randomRangeHint.Location = new Point(335, 148);
            randomRangeHint.Size = new Size(120, 24);
            randomRangeHint.TextAlign = ContentAlignment.MiddleLeft;
            Controls.Add(randomRangeHint);

            startButton = new Button();
            startButton.Text = "开始";
            startButton.Location = new Point(155, 190);
            startButton.Size = new Size(90, 30);
            startButton.Click += StartButton_Click;
            Controls.Add(startButton);

            stopButton = new Button();
            stopButton.Text = "停止";
            stopButton.Location = new Point(255, 190);
            stopButton.Size = new Size(90, 30);
            stopButton.Enabled = false;
            stopButton.Click += StopButton_Click;
            Controls.Add(stopButton);

            exitButton = new Button();
            exitButton.Text = "退出";
            exitButton.Location = new Point(355, 190);
            exitButton.Size = new Size(90, 30);
            exitButton.Click += ExitButton_Click;
            Controls.Add(exitButton);

            statusLabel = new Label();
            statusLabel.Text = "状态：已停止";
            statusLabel.Location = new Point(32, 240);
            statusLabel.Size = new Size(456, 24);
            statusLabel.ForeColor = Color.DimGray;
            Controls.Add(statusLabel);

            countdownLabel = new Label();
            countdownLabel.Text = "启动后等待完整间隔，不会立即点击。";
            countdownLabel.Location = new Point(32, 269);
            countdownLabel.Size = new Size(456, 24);
            Controls.Add(countdownLabel);

            Label warningLabel = new Label();
            warningLabel.Text = "每次先记录坐标，右移 500 像素，再回到原位左键点击。右侧空间不足 500 像素时会提示并停止。点击可能触发目标控件。";
            warningLabel.Location = new Point(32, 309);
            warningLabel.Size = new Size(456, 48);
            warningLabel.ForeColor = Color.DarkGoldenrod;
            Controls.Add(warningLabel);

            AcceptButton = startButton;
            CancelButton = exitButton;

            stopwatch = new Stopwatch();
            timer = new System.Windows.Forms.Timer();
            random = new Random();
            timer.Tick += Timer_Tick;
            FormClosing += ClickerForm_FormClosing;
            UpdateModeControls();
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            try
            {
                interval = SelectInitialInterval();
            }
            catch (ArgumentException ex)
            {
                MessageBox.Show(this, ex.Message, "间隔无效",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            stopwatch.Reset();
            stopwatch.Start();
            nextClickAt = interval;
            clickPhase = ClickPhase.Waiting;
            isRunning = true;
            startButton.Enabled = false;
            stopButton.Enabled = true;
            UpdateModeControls();
            timer.Interval = 25;
            timer.Start();

            statusLabel.Text = "状态：运行中";
            statusLabel.ForeColor = Color.ForestGreen;
            UpdateCountdown();
        }

        private TimeSpan SelectInitialInterval()
        {
            if (randomModeButton.Checked)
            {
                ReadRandomRange(out randomMinimumSeconds, out randomMaximumSeconds);
                return TimeSpan.FromSeconds(
                    SampleRandomSeconds(randomMinimumSeconds, randomMaximumSeconds, random));
            }

            decimal minutes;
            int seconds;
            NumberStyles styles = NumberStyles.AllowLeadingWhite |
                                  NumberStyles.AllowTrailingWhite |
                                  NumberStyles.AllowLeadingSign |
                                  NumberStyles.AllowDecimalPoint;

            if (!decimal.TryParse(minutesBox.Text, styles, CultureInfo.CurrentCulture, out minutes) ||
                !int.TryParse(secondsBox.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out seconds) ||
                minutes < 0m)
            {
                minutesBox.Focus();
                minutesBox.SelectAll();
                throw new ArgumentException("请输入非负分钟数和 0 到 59 的整数秒数。");
            }

            if (seconds < 0 || seconds > 59)
            {
                secondsBox.Focus();
                secondsBox.SelectAll();
                throw new ArgumentException("秒数必须是 0 到 59 之间的整数。");
            }

            if (minutes > (decimal)TimeSpan.MaxValue.TotalMinutes)
            {
                minutesBox.Focus();
                minutesBox.SelectAll();
                throw new ArgumentException("输入的分钟数过大，请输入较小的间隔。");
            }

            decimal totalMinutes = minutes + (seconds / 60m);
            if (totalMinutes <= 0m)
            {
                minutesBox.Focus();
                minutesBox.SelectAll();
                throw new ArgumentException("分钟和秒数不能同时为 0。");
            }

            if (totalMinutes < 0.01m)
            {
                minutesBox.Focus();
                minutesBox.SelectAll();
                throw new ArgumentException("间隔不能小于 0.01 分钟（0.6 秒）。");
            }

            try
            {
                return TimeSpan.FromMinutes((double)totalMinutes);
            }
            catch (OverflowException)
            {
                minutesBox.Focus();
                minutesBox.SelectAll();
                throw new ArgumentException("输入的分钟数过大，请输入较小的间隔。");
            }
        }

        private void ReadRandomRange(out int minimumSeconds, out int maximumSeconds)
        {
            if (!int.TryParse(randomMinimumBox.Text, NumberStyles.Integer,
                    CultureInfo.CurrentCulture, out minimumSeconds))
            {
                randomMinimumBox.Focus();
                randomMinimumBox.SelectAll();
                throw new ArgumentException("请输入有效的随机最小秒数。");
            }

            if (!int.TryParse(randomMaximumBox.Text, NumberStyles.Integer,
                    CultureInfo.CurrentCulture, out maximumSeconds))
            {
                randomMaximumBox.Focus();
                randomMaximumBox.SelectAll();
                throw new ArgumentException("请输入有效的随机最大秒数。");
            }

            if (minimumSeconds <= 0 || minimumSeconds >= 1800)
            {
                randomMinimumBox.Focus();
                randomMinimumBox.SelectAll();
                throw new ArgumentException("随机最小秒数必须大于 0 且小于 1800。");
            }

            if (maximumSeconds <= 0 || maximumSeconds >= 1800)
            {
                randomMaximumBox.Focus();
                randomMaximumBox.SelectAll();
                throw new ArgumentException("随机最大秒数必须大于 0 且小于 1800。");
            }

            if (minimumSeconds > maximumSeconds)
            {
                randomMinimumBox.Focus();
                randomMinimumBox.SelectAll();
                throw new ArgumentException("随机最小秒数不能大于最大秒数。");
            }
        }

        internal static int SampleRandomSeconds(int minimumSeconds, int maximumSeconds, Random generator)
        {
            if (minimumSeconds <= 0 || minimumSeconds >= 1800)
            {
                throw new ArgumentOutOfRangeException("minimumSeconds",
                    "Random interval endpoints must be greater than zero and less than 1800 seconds.");
            }
            if (maximumSeconds <= 0 || maximumSeconds >= 1800)
            {
                throw new ArgumentOutOfRangeException("maximumSeconds",
                    "Random interval endpoints must be greater than zero and less than 1800 seconds.");
            }
            if (minimumSeconds > maximumSeconds)
            {
                throw new ArgumentException("The minimum interval cannot exceed the maximum interval.");
            }
            if (generator == null)
            {
                throw new ArgumentNullException("generator");
            }

            return generator.Next(minimumSeconds, maximumSeconds + 1);
        }

        private TimeSpan SelectNextInterval()
        {
            if (fixedModeButton.Checked)
            {
                return interval;
            }

            return TimeSpan.FromSeconds(
                SampleRandomSeconds(randomMinimumSeconds, randomMaximumSeconds, random));
        }

        private void ScheduleNextClick()
        {
            interval = SelectNextInterval();
            nextClickAt = stopwatch.Elapsed + interval;
            statusLabel.Text = "状态：运行中";
            UpdateCountdown();
        }

        private void ModeButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!isRunning)
            {
                UpdateModeControls();
            }
        }

        private void UpdateModeControls()
        {
            bool canEdit = !isRunning;
            bool fixedMode = fixedModeButton.Checked;
            fixedModeButton.Enabled = canEdit;
            randomModeButton.Enabled = canEdit;
            minutesBox.Enabled = canEdit && fixedMode;
            secondsBox.Enabled = canEdit && fixedMode;
            randomMinimumBox.Enabled = canEdit && !fixedMode;
            randomMaximumBox.Enabled = canEdit && !fixedMode;
            startButton.Enabled = canEdit;
            stopButton.Enabled = isRunning;
        }

        private void StopButton_Click(object sender, EventArgs e)
        {
            InvalidOperationException restoreError = StopClicking();
            if (restoreError != null)
            {
                MessageBox.Show(this, "程序已停止，但鼠标未能恢复到记录位置。\r\n" + restoreError.Message,
                    "恢复鼠标位置失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ExitButton_Click(object sender, EventArgs e)
        {
            Close();
        }

        private void Timer_Tick(object sender, EventArgs e)
        {
            if (!isRunning)
            {
                return;
            }

            try
            {
                if (clickPhase == ClickPhase.Waiting)
                {
                    if (stopwatch.Elapsed < nextClickAt)
                    {
                        UpdateCountdown();
                        return;
                    }

                    BeginClickSequence();
                    return;
                }

                if (stopwatch.Elapsed < nextPhaseAt)
                {
                    return;
                }

                if (clickPhase == ClickPhase.MovedRight)
                {
                    SetCursorPosition(clickOrigin.X, clickOrigin.Y);
                    clickPhase = ClickPhase.ReturnedToOrigin;
                    nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(150);
                    statusLabel.Text = "状态：运行中（已返回记录位置）";
                    countdownLabel.Text = "动作顺序：记录坐标 → 右移 500 像素 → 返回原位 → 左键点击";
                    return;
                }

                if (clickPhase == ClickPhase.ReturnedToOrigin)
                {
                    mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
                    mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);
                    clickPhase = ClickPhase.Waiting;
                    ScheduleNextClick();
                    return;
                }

                throw new InvalidOperationException("鼠标操作状态无效。");
            }
            catch (InvalidOperationException ex)
            {
                InvalidOperationException restoreError = StopClicking();
                string message = "执行鼠标操作失败，程序已停止。\r\n" + ex.Message;
                if (restoreError != null)
                {
                    message += "\r\n恢复鼠标位置也失败：" + restoreError.Message;
                }
                MessageBox.Show(this, message,
                    "操作失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BeginClickSequence()
        {
            if (!GetCursorPos(out clickOrigin))
            {
                throw new InvalidOperationException("无法读取当前鼠标位置。");
            }

            Rectangle bounds = SystemInformation.VirtualScreen;
            long targetX = (long)clickOrigin.X + 500;
            if (targetX < bounds.Left || targetX >= bounds.Right)
            {
                throw new InvalidOperationException("当前指针右侧空间不足 500 像素。请将指针移到更靠左的位置后重新开始。");
            }

            clickPhase = ClickPhase.MovedRight;
            SetCursorPosition((int)targetX, clickOrigin.Y);

            NativePoint moved;
            if (!GetCursorPos(out moved) || moved.X != targetX || moved.Y != clickOrigin.Y)
            {
                throw new InvalidOperationException("鼠标未能准确向右移动 500 像素。");
            }

            nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(250);
            statusLabel.Text = "状态：运行中（已右移 500 像素）";
            countdownLabel.Text = "动作顺序：记录坐标 → 右移 500 像素 → 返回原位 → 左键点击";
        }

        private void UpdateCountdown()
        {
            TimeSpan remaining = nextClickAt - stopwatch.Elapsed;
            if (remaining < TimeSpan.Zero)
            {
                remaining = TimeSpan.Zero;
            }

            long totalSeconds = (long)Math.Ceiling(remaining.TotalSeconds);
            long hours = totalSeconds / 3600;
            long minutes = (totalSeconds / 60) % 60;
            long seconds = totalSeconds % 60;

            countdownLabel.Text = "距离下一次点击：" +
                                 hours.ToString("00") + ":" +
                                 minutes.ToString("00") + ":" +
                                 seconds.ToString("00") +
                                 (randomModeButton.Checked
                                     ? "（随机间隔 " + interval.TotalSeconds.ToString("0") + " 秒）"
                                     : string.Empty);
        }

        private InvalidOperationException StopClicking()
        {
            timer.Stop();
            InvalidOperationException restoreError = null;
            if (isRunning && clickPhase == ClickPhase.MovedRight)
            {
                try
                {
                    SetCursorPosition(clickOrigin.X, clickOrigin.Y);
                }
                catch (InvalidOperationException ex)
                {
                    restoreError = ex;
                }
            }

            clickPhase = ClickPhase.Waiting;
            stopwatch.Stop();
            isRunning = false;
            UpdateModeControls();
            statusLabel.Text = "状态：已停止";
            statusLabel.ForeColor = Color.DimGray;
            countdownLabel.Text = "启动后等待完整间隔，不会立即点击。";
            return restoreError;
        }

        private void ClickerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            InvalidOperationException restoreError = StopClicking();
            if (restoreError != null)
            {
                MessageBox.Show(this, "程序正在退出，但鼠标未能恢复到记录位置。\r\n" + restoreError.Message,
                    "恢复鼠标位置失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static void SetCursorPosition(int x, int y)
        {
            if (!SetCursorPos(x, y))
            {
                throw new InvalidOperationException("无法移动鼠标指针。");
            }
        }

        private const uint MouseEventLeftDown = 0x0002;
        private const uint MouseEventLeftUp = 0x0004;

        [StructLayout(LayoutKind.Sequential)]
        private struct NativePoint
        {
            public int X;
            public int Y;
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetCursorPos(out NativePoint point);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool SetCursorPos(int x, int y);

        [DllImport("user32.dll")]
        private static extern void mouse_event(uint flags, uint dx, uint dy, uint data, UIntPtr extraInfo);
    }
}
