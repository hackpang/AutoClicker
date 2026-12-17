using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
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
        private readonly TextBox circleRadiusBox;
        private readonly Panel fixedSettingsPanel;
        private readonly Panel randomSettingsPanel;
        private readonly Panel circleSettingsPanel;
        private readonly Label actionHintLabel;
        private readonly RadioButton rightShiftActionButton;
        private readonly RadioButton circleActionButton;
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
            CircleMoving,
            ReturnedToOrigin
        }

        private TimeSpan interval;
        private TimeSpan nextClickAt;
        private TimeSpan nextPhaseAt;
        private int randomMinimumSeconds;
        private int randomMaximumSeconds;
        private int requestedCircleRadius;
        private int actualCircleRadius;
        private int circleSegments;
        private int circleStep;
        private NativePoint clickOrigin;
        private ClickPhase clickPhase;
        private bool isRunning;

        public ClickerForm()
        {
            Text = "定时鼠标点击器";
            ClientSize = new Size(660, 650);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = false;
            MinimizeBox = true;
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(10, 17, 27);
            ForeColor = Color.FromArgb(231, 240, 248);
            Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Regular);
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer, true);
            UpdateStyles();

            Icon applicationIcon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            if (applicationIcon != null)
            {
                Icon = applicationIcon;
                FormClosed += delegate { applicationIcon.Dispose(); };
            }

            Label heading = CreateLabel("鼠标自动化控制台", new Point(28, 22), new Size(604, 34),
                20F, FontStyle.Bold, Color.FromArgb(241, 247, 252));
            Controls.Add(heading);
            Controls.Add(CreateLabel("按计划执行鼠标动作 · 可随时停止", new Point(30, 60),
                new Size(580, 22), 9F, FontStyle.Regular, Color.FromArgb(146, 169, 190)));

            Panel intervalCard = CreateCard(new Rectangle(24, 98, 612, 190));
            Controls.Add(intervalCard);
            intervalCard.Controls.Add(CreateLabel("点击间隔", new Point(20, 15), new Size(190, 24),
                11F, FontStyle.Bold, Color.FromArgb(231, 240, 248)));
            intervalCard.Controls.Add(CreateLabel("首次启动也会等待完整间隔", new Point(335, 17),
                new Size(250, 20), 8.5F, FontStyle.Regular, Color.FromArgb(141, 164, 185),
                ContentAlignment.MiddleRight));

            fixedModeButton = CreateChoiceButton("固定时间", new Point(20, 48), new Size(276, 36));
            fixedModeButton.Checked = true;
            fixedModeButton.CheckedChanged += ModeButton_CheckedChanged;
            intervalCard.Controls.Add(fixedModeButton);
            randomModeButton = CreateChoiceButton("随机时间", new Point(314, 48), new Size(276, 36));
            randomModeButton.CheckedChanged += ModeButton_CheckedChanged;
            intervalCard.Controls.Add(randomModeButton);

            fixedSettingsPanel = CreateSettingsPanel("fixedSettingsPanel", new Point(20, 96));
            intervalCard.Controls.Add(fixedSettingsPanel);
            fixedSettingsPanel.Controls.Add(CreateLabel("分钟", new Point(0, 3), new Size(64, 20),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            minutesBox = CreateInput("1", new Point(0, 27), new Size(112, 34));
            minutesBox.Name = "fixedMinutesBox";
            minutesBox.AccessibleName = "固定间隔分钟";
            fixedSettingsPanel.Controls.Add(minutesBox);
            fixedSettingsPanel.Controls.Add(CreateLabel("秒", new Point(143, 3), new Size(64, 20),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            secondsBox = CreateInput("0", new Point(143, 27), new Size(112, 34));
            secondsBox.Name = "fixedSecondsBox";
            secondsBox.AccessibleName = "固定间隔秒数";
            fixedSettingsPanel.Controls.Add(secondsBox);
            fixedSettingsPanel.Controls.Add(CreateLabel("秒数范围 0–59", new Point(286, 33),
                new Size(210, 22), 8.5F, FontStyle.Regular, Color.FromArgb(125, 151, 174)));

            randomSettingsPanel = CreateSettingsPanel("randomSettingsPanel", new Point(20, 96));
            randomSettingsPanel.Visible = false;
            intervalCard.Controls.Add(randomSettingsPanel);
            randomSettingsPanel.Controls.Add(CreateLabel("最短等待（秒）", new Point(0, 3), new Size(120, 20),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            randomMinimumBox = CreateInput("0", new Point(0, 27), new Size(112, 34));
            randomMinimumBox.Name = "randomMinimumBox";
            randomMinimumBox.AccessibleName = "随机间隔最小秒数";
            randomSettingsPanel.Controls.Add(randomMinimumBox);
            randomSettingsPanel.Controls.Add(CreateLabel("最长等待（秒）", new Point(143, 3), new Size(120, 20),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            randomMaximumBox = CreateInput("0", new Point(143, 27), new Size(112, 34));
            randomMaximumBox.Name = "randomMaximumBox";
            randomMaximumBox.AccessibleName = "随机间隔最大秒数";
            randomSettingsPanel.Controls.Add(randomMaximumBox);
            randomSettingsPanel.Controls.Add(CreateLabel("1–1799 秒，含端点", new Point(286, 33),
                new Size(220, 22), 8.5F, FontStyle.Regular, Color.FromArgb(125, 151, 174)));

            Panel actionCard = CreateCard(new Rectangle(24, 302, 612, 166));
            Controls.Add(actionCard);
            actionCard.Controls.Add(CreateLabel("鼠标动作", new Point(20, 15), new Size(190, 24),
                11F, FontStyle.Bold, Color.FromArgb(231, 240, 248)));
            actionCard.Controls.Add(CreateLabel("每个间隔周期选择一种动作", new Point(340, 17),
                new Size(245, 20), 8.5F, FontStyle.Regular, Color.FromArgb(141, 164, 185),
                ContentAlignment.MiddleRight));

            rightShiftActionButton = CreateChoiceButton("右移 500 像素", new Point(20, 48),
                new Size(276, 42));
            rightShiftActionButton.Checked = true;
            rightShiftActionButton.CheckedChanged += ActionButton_CheckedChanged;
            actionCard.Controls.Add(rightShiftActionButton);
            circleActionButton = CreateChoiceButton("画圈并点击", new Point(314, 48),
                new Size(276, 42));
            circleActionButton.CheckedChanged += ActionButton_CheckedChanged;
            actionCard.Controls.Add(circleActionButton);

            actionHintLabel = CreateLabel("空间不足 500 像素时，将在原点直接点击。",
                new Point(20, 112), new Size(570, 26), 8.5F, FontStyle.Regular,
                Color.FromArgb(154, 179, 197));
            actionCard.Controls.Add(actionHintLabel);

            circleSettingsPanel = CreateSettingsPanel("circleSettingsPanel", new Point(20, 103));
            circleSettingsPanel.Size = new Size(570, 48);
            actionCard.Controls.Add(circleSettingsPanel);
            circleSettingsPanel.Controls.Add(CreateLabel("圆圈半径", new Point(0, 9), new Size(85, 24),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            circleRadiusBox = CreateInput("100", new Point(91, 4), new Size(112, 34));
            circleRadiusBox.Name = "circleRadiusBox";
            circleRadiusBox.AccessibleName = "圆圈半径像素";
            circleSettingsPanel.Controls.Add(circleRadiusBox);
            circleSettingsPanel.Controls.Add(CreateLabel("像素", new Point(211, 9), new Size(45, 24),
                8.5F, FontStyle.Regular, Color.FromArgb(150, 172, 192)));
            circleSettingsPanel.Controls.Add(CreateLabel("贴近屏幕边缘时自动缩小半径", new Point(286, 9),
                new Size(270, 24), 8.5F, FontStyle.Regular, Color.FromArgb(125, 151, 174)));

            Panel statusCard = CreateCard(new Rectangle(24, 482, 612, 114));
            Controls.Add(statusCard);
            statusCard.Controls.Add(CreateLabel("运行状态", new Point(20, 15), new Size(160, 22),
                9.5F, FontStyle.Bold, Color.FromArgb(177, 198, 215)));
            statusLabel = CreateLabel("●  已停止", new Point(20, 43), new Size(270, 23),
                10F, FontStyle.Bold, Color.FromArgb(137, 161, 181));
            statusCard.Controls.Add(statusLabel);
            countdownLabel = CreateLabel("准备就绪 · 启动后等待完整间隔", new Point(20, 70),
                new Size(292, 22), 8.5F, FontStyle.Regular, Color.FromArgb(153, 175, 194));
            statusCard.Controls.Add(countdownLabel);

            startButton = CreateActionButton("开始运行", new Point(328, 39), new Size(92, 42),
                Color.FromArgb(15, 126, 139), Color.FromArgb(21, 156, 169));
            startButton.Click += StartButton_Click;
            statusCard.Controls.Add(startButton);
            stopButton = CreateActionButton("停止", new Point(428, 39), new Size(78, 42),
                Color.FromArgb(38, 53, 70), Color.FromArgb(54, 72, 92));
            stopButton.Enabled = false;
            stopButton.Click += StopButton_Click;
            statusCard.Controls.Add(stopButton);
            exitButton = CreateActionButton("退出", new Point(514, 39), new Size(78, 42),
                Color.FromArgb(22, 33, 47), Color.FromArgb(38, 53, 70));
            exitButton.Click += ExitButton_Click;
            statusCard.Controls.Add(exitButton);

            Controls.Add(CreateLabel("提示：鼠标所在位置下方的窗口或控件可能被点击触发。",
                new Point(28, 610), new Size(604, 22), 8F, FontStyle.Regular,
                Color.FromArgb(151, 166, 178)));

            AcceptButton = startButton;
            CancelButton = exitButton;

            stopwatch = new Stopwatch();
            timer = new System.Windows.Forms.Timer();
            random = new Random();
            timer.Tick += Timer_Tick;
            FormClosing += ClickerForm_FormClosing;
            UpdateModeControls();
            RefreshChoiceButtons();
        }

        private Panel CreateCard(Rectangle bounds)
        {
            SurfaceCard card = new SurfaceCard();
            card.Location = bounds.Location;
            card.Size = bounds.Size;
            card.BackColor = Color.FromArgb(18, 28, 41);
            card.ForeColor = ForeColor;
            card.Font = Font;
            return card;
        }

        private Panel CreateSettingsPanel(string name, Point location)
        {
            Panel panel = new Panel();
            panel.Name = name;
            panel.BackColor = Color.Transparent;
            panel.Location = location;
            panel.Size = new Size(570, 72);
            panel.Font = Font;
            return panel;
        }

        private Label CreateLabel(string text, Point location, Size size, float fontSize,
            FontStyle fontStyle, Color color)
        {
            return CreateLabel(text, location, size, fontSize, fontStyle, color,
                ContentAlignment.MiddleLeft);
        }

        private Label CreateLabel(string text, Point location, Size size, float fontSize,
            FontStyle fontStyle, Color color, ContentAlignment alignment)
        {
            Label label = new Label();
            label.Text = text;
            label.Location = location;
            label.Size = size;
            label.Font = new Font(Font.FontFamily, fontSize, fontStyle);
            label.ForeColor = color;
            label.BackColor = Color.Transparent;
            label.TextAlign = alignment;
            label.UseMnemonic = false;
            return label;
        }

        private TextBox CreateInput(string text, Point location, Size size)
        {
            TextBox input = new TextBox();
            input.Text = text;
            input.Location = location;
            input.Size = size;
            input.Font = new Font(Font.FontFamily, 11F, FontStyle.Regular);
            input.TextAlign = HorizontalAlignment.Left;
            input.BorderStyle = BorderStyle.FixedSingle;
            input.BackColor = Color.FromArgb(10, 18, 29);
            input.ForeColor = Color.FromArgb(236, 244, 250);
            return input;
        }

        private RadioButton CreateChoiceButton(string text, Point location, Size size)
        {
            RadioButton button = new RadioButton();
            button.Text = text;
            button.Location = location;
            button.Size = size;
            button.Appearance = Appearance.Button;
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.MouseOverBackColor = Color.FromArgb(28, 47, 64);
            button.FlatAppearance.MouseDownBackColor = Color.FromArgb(26, 70, 83);
            button.FlatAppearance.CheckedBackColor = Color.FromArgb(25, 55, 69);
            button.TextAlign = ContentAlignment.MiddleCenter;
            button.Font = new Font(Font.FontFamily, 9.5F, FontStyle.Bold);
            button.BackColor = Color.FromArgb(21, 33, 47);
            button.ForeColor = Color.FromArgb(171, 191, 208);
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private Button CreateActionButton(string text, Point location, Size size,
            Color backColor, Color hoverColor)
        {
            Button button = new Button();
            button.Text = text;
            button.Location = location;
            button.Size = size;
            button.Font = new Font(Font.FontFamily, 9F, FontStyle.Bold);
            button.FlatStyle = FlatStyle.Flat;
            button.FlatAppearance.BorderSize = 1;
            button.FlatAppearance.BorderColor = Color.FromArgb(59, 82, 103);
            button.FlatAppearance.MouseOverBackColor = hoverColor;
            button.BackColor = backColor;
            button.ForeColor = Color.FromArgb(242, 248, 252);
            button.UseVisualStyleBackColor = false;
            return button;
        }

        private void RefreshChoiceButtons()
        {
            StyleChoiceButton(fixedModeButton);
            StyleChoiceButton(randomModeButton);
            StyleChoiceButton(rightShiftActionButton);
            StyleChoiceButton(circleActionButton);
        }

        private static void StyleChoiceButton(RadioButton button)
        {
            if (button == null)
            {
                return;
            }

            if (button.Checked)
            {
                button.BackColor = Color.FromArgb(25, 55, 69);
                button.ForeColor = Color.FromArgb(109, 232, 224);
                button.FlatAppearance.BorderColor = Color.FromArgb(58, 181, 190);
            }
            else
            {
                button.BackColor = Color.FromArgb(21, 33, 47);
                button.ForeColor = Color.FromArgb(171, 191, 208);
                button.FlatAppearance.BorderColor = Color.FromArgb(45, 63, 81);
            }
        }

        private void StartButton_Click(object sender, EventArgs e)
        {
            try
            {
                interval = SelectInitialInterval();
                if (circleActionButton.Checked)
                {
                    try
                    {
                        requestedCircleRadius = ParseCircleRadius(circleRadiusBox.Text);
                    }
                    catch (ArgumentException)
                    {
                        circleRadiusBox.Focus();
                        circleRadiusBox.SelectAll();
                        throw;
                    }
                }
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
            actualCircleRadius = 0;
            isRunning = true;
            UpdateModeControls();
            timer.Interval = 10;
            timer.Start();

            statusLabel.Text = "●  运行中 · 正在等待";
            statusLabel.ForeColor = Color.FromArgb(98, 222, 206);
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
            statusLabel.Text = "●  运行中 · 等待下一周期";
            UpdateCountdown();
        }

        private void ModeButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!isRunning)
            {
                UpdateModeControls();
                RefreshChoiceButtons();
            }
        }

        private void ActionButton_CheckedChanged(object sender, EventArgs e)
        {
            if (!isRunning)
            {
                UpdateModeControls();
                RefreshChoiceButtons();
            }
        }

        private void UpdateModeControls()
        {
            bool canEdit = !isRunning;
            bool fixedMode = fixedModeButton.Checked;
            bool circleMode = circleActionButton.Checked;
            fixedModeButton.Enabled = canEdit;
            randomModeButton.Enabled = canEdit;
            fixedSettingsPanel.Visible = fixedMode;
            randomSettingsPanel.Visible = !fixedMode;
            minutesBox.Enabled = canEdit;
            secondsBox.Enabled = canEdit;
            randomMinimumBox.Enabled = canEdit;
            randomMaximumBox.Enabled = canEdit;
            rightShiftActionButton.Enabled = canEdit;
            circleActionButton.Enabled = canEdit;
            circleSettingsPanel.Visible = circleMode;
            actionHintLabel.Visible = !circleMode;
            circleRadiusBox.Enabled = canEdit && circleMode;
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

                if (clickPhase == ClickPhase.CircleMoving)
                {
                    if (circleStep < circleSegments)
                    {
                        circleStep++;
                        MoveToCirclePoint(circleStep);
                        nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(5);
                        return;
                    }

                    SetCursorPosition(clickOrigin.X, clickOrigin.Y);
                    clickPhase = ClickPhase.ReturnedToOrigin;
                    nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(100);
                    statusLabel.Text = "●  运行中 · 已返回圆心，准备点击";
                    return;
                }

                if (clickPhase == ClickPhase.MovedRight)
                {
                    SetCursorPosition(clickOrigin.X, clickOrigin.Y);
                    clickPhase = ClickPhase.ReturnedToOrigin;
                    nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(150);
                    statusLabel.Text = "●  运行中 · 已返回原点，准备点击";
                    return;
                }

                if (clickPhase == ClickPhase.ReturnedToOrigin)
                {
                    PerformLeftClick();
                    CompleteCycle();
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

            if (circleActionButton.Checked)
            {
                BeginCircleSequence();
                return;
            }

            Point rightShiftTarget;
            if (!TryGetRightShiftTarget(clickOrigin.X, clickOrigin.Y,
                    SystemInformation.VirtualScreen, out rightShiftTarget))
            {
                PerformLeftClick();
                CompleteCycle();
                statusLabel.Text = "●  运行中 · 右侧空间不足，已原地点击";
                return;
            }

            clickPhase = ClickPhase.MovedRight;
            SetCursorPosition(rightShiftTarget.X, rightShiftTarget.Y);

            NativePoint moved;
            if (!GetCursorPos(out moved) ||
                moved.X != rightShiftTarget.X || moved.Y != rightShiftTarget.Y)
            {
                throw new InvalidOperationException("鼠标未能准确向右移动 500 像素。");
            }

            nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(250);
            statusLabel.Text = "●  运行中 · 已右移 500 px";
        }

        private void BeginCircleSequence()
        {
            actualCircleRadius = FitCircleRadius(requestedCircleRadius,
                clickOrigin.X, clickOrigin.Y, SystemInformation.VirtualScreen);

            if (actualCircleRadius == 0)
            {
                PerformLeftClick();
                CompleteCycle();
                statusLabel.Text = "●  运行中 · 无可用圆周空间，已原地点击";
                return;
            }

            circleSegments = Math.Max(48, Math.Min(2048,
                (int)Math.Ceiling((2.0 * Math.PI * actualCircleRadius) / 8.0)));
            circleStep = 0;
            clickPhase = ClickPhase.CircleMoving;
            MoveToCirclePoint(0);
            nextPhaseAt = stopwatch.Elapsed + TimeSpan.FromMilliseconds(5);
            statusLabel.Text = actualCircleRadius < requestedCircleRadius
                ? "●  运行中 · 画圈半径已适配至 " + actualCircleRadius + " px"
                : "●  运行中 · 正在画圈 " + actualCircleRadius + " px";
        }

        internal static bool TryGetRightShiftTarget(int x, int y, Rectangle bounds, out Point target)
        {
            if (bounds.Width <= 0 || bounds.Height <= 0 || !bounds.Contains(x, y))
            {
                throw new ArgumentOutOfRangeException("bounds",
                    "The pointer origin must be inside the virtual screen.");
            }

            long targetX = (long)x + 500;
            if (targetX >= bounds.Right)
            {
                target = new Point(x, y);
                return false;
            }

            target = new Point((int)targetX, y);
            return true;
        }

        internal static int FitCircleRadius(int requestedRadius, int x, int y, Rectangle bounds)
        {
            if (requestedRadius <= 0)
            {
                throw new ArgumentOutOfRangeException("requestedRadius",
                    "Circle radius must be greater than zero.");
            }
            if (bounds.Width <= 0 || bounds.Height <= 0 || !bounds.Contains(x, y))
            {
                throw new ArgumentOutOfRangeException("bounds",
                    "The pointer origin must be inside the virtual screen.");
            }

            int availableRadius = Math.Min(
                Math.Min(x - bounds.Left, bounds.Right - 1 - x),
                Math.Min(y - bounds.Top, bounds.Bottom - 1 - y));
            return Math.Min(requestedRadius, Math.Max(0, availableRadius));
        }

        internal static int ParseCircleRadius(string value)
        {
            int radius;
            if (!int.TryParse(value, NumberStyles.Integer, CultureInfo.CurrentCulture, out radius) ||
                radius <= 0)
            {
                throw new ArgumentException("画圈半径必须是大于 0 的整数像素。");
            }

            return radius;
        }

        internal static Point CalculateCirclePoint(int originX, int originY, int radius,
            int step, int segments)
        {
            if (radius <= 0)
            {
                throw new ArgumentOutOfRangeException("radius");
            }
            if (segments <= 0 || step < 0 || step > segments)
            {
                throw new ArgumentOutOfRangeException("step");
            }

            double angle = (2.0 * Math.PI * step) / segments;
            return new Point(
                originX + (int)Math.Round(radius * Math.Cos(angle)),
                originY + (int)Math.Round(radius * Math.Sin(angle)));
        }

        private void MoveToCirclePoint(int step)
        {
            Point point = CalculateCirclePoint(clickOrigin.X, clickOrigin.Y,
                actualCircleRadius, step, circleSegments);
            SetCursorPosition(point.X, point.Y);
        }

        private void PerformLeftClick()
        {
            mouse_event(MouseEventLeftDown, 0, 0, 0, UIntPtr.Zero);
            mouse_event(MouseEventLeftUp, 0, 0, 0, UIntPtr.Zero);
        }

        private void CompleteCycle()
        {
            clickPhase = ClickPhase.Waiting;
            ScheduleNextClick();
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

            string intervalDescription = randomModeButton.Checked
                ? " · 随机 " + interval.TotalSeconds.ToString("0") + "s"
                : string.Empty;
            string circleDescription = circleActionButton.Checked && actualCircleRadius > 0
                ? " · 圈 " + actualCircleRadius + "px"
                : string.Empty;
            countdownLabel.Text = "下次 " +
                                  hours.ToString("00") + ":" +
                                  minutes.ToString("00") + ":" +
                                  seconds.ToString("00") +
                                  intervalDescription + circleDescription;
        }

        private InvalidOperationException StopClicking()
        {
            timer.Stop();
            InvalidOperationException restoreError = null;
            if (isRunning && (clickPhase == ClickPhase.MovedRight ||
                              clickPhase == ClickPhase.CircleMoving))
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
            statusLabel.Text = "●  已停止";
            statusLabel.ForeColor = Color.FromArgb(137, 161, 181);
            countdownLabel.Text = "准备就绪 · 启动后等待完整间隔";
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

        private sealed class SurfaceCard : Panel
        {
            public SurfaceCard()
            {
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                         ControlStyles.OptimizedDoubleBuffer, true);
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                base.OnPaint(e);
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                Rectangle border = new Rectangle(0, 0, Width - 1, Height - 1);
                using (Pen pen = new Pen(Color.FromArgb(42, 59, 77), 1F))
                using (GraphicsPath path = CreateRoundedRectangle(border, 12))
                {
                    e.Graphics.DrawPath(pen, path);
                }
            }

            private static GraphicsPath CreateRoundedRectangle(Rectangle rectangle, int radius)
            {
                int diameter = radius * 2;
                GraphicsPath path = new GraphicsPath();
                path.AddArc(rectangle.X, rectangle.Y, diameter, diameter, 180, 90);
                path.AddArc(rectangle.Right - diameter, rectangle.Y, diameter, diameter, 270, 90);
                path.AddArc(rectangle.Right - diameter, rectangle.Bottom - diameter,
                    diameter, diameter, 0, 90);
                path.AddArc(rectangle.X, rectangle.Bottom - diameter, diameter, diameter, 90, 90);
                path.CloseFigure();
                return path;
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
