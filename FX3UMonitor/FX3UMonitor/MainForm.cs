using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Threading;
using System.Windows.Forms;
using FX3UMonitor.Communication;

namespace FX3UMonitor
{
    public partial class MainForm : Form
    {
        private readonly Fx3uSerialClient _plcClient;
        private readonly bool[] _currentYStates = new bool[Fx3uSerialClient.PointCount];
        private readonly bool[] _currentXStates = new bool[Fx3uSerialClient.PointCount];

        private readonly Panel[] _yLeds = new Panel[Fx3uSerialClient.PointCount];
        private readonly Button[] _yButtons = new Button[Fx3uSerialClient.PointCount];
        private readonly Panel[] _xLeds = new Panel[Fx3uSerialClient.PointCount];
        private readonly Label[] _xStateLabels = new Label[Fx3uSerialClient.PointCount];

        private volatile bool _isPollingBusy;
        private volatile bool _isForceExecuting;
        private volatile bool _isClosing;

        private static readonly Color LedOnColor = Color.LimeGreen;
        private static readonly Color LedOffColor = Color.FromArgb(64, 64, 64);

        public MainForm()
        {
            InitializeComponent();
            _plcClient = new Fx3uSerialClient();
            _plcClient.PacketLogged += OnPlcPacketLogged;
            BuildIoControls();
        }

        private void BuildIoControls()
        {
            // 建立 16 組 Y 點位燈號與強制按鈕 (左欄 Y0~Y7，右欄 Y10~Y17)
            for (int i = 0; i < Fx3uSerialClient.PointCount; i++)
            {
                int col = i / 8;
                int row = i % 8;
                int xBase = 16 + col * 246;
                int yBase = 30 + row * 37;

                Panel led = CreateLedPanel(xBase, yBase + 4, false);
                grpOutputs.Controls.Add(led);
                _yLeds[i] = led;

                string pointName = Fx3uSerialClient.FormatPointName("Y", i);
                Label lblName = new Label
                {
                    Location = new Point(xBase + 30, yBase + 6),
                    Size = new Size(42, 20),
                    Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Bold),
                    Text = pointName
                };
                grpOutputs.Controls.Add(lblName);

                Button btnForce = new Button
                {
                    Location = new Point(xBase + 76, yBase),
                    Size = new Size(146, 30),
                    Tag = i,
                    Enabled = false,
                    Text = pointName + " : OFF (點按 ON)",
                    BackColor = SystemColors.Control,
                    UseVisualStyleBackColor = true
                };
                btnForce.Click += BtnForceY_Click;
                grpOutputs.Controls.Add(btnForce);
                _yButtons[i] = btnForce;
            }

            // 建立 16 組 X 點位燈號 (左欄 X0~X7，右欄 X10~X17)
            for (int i = 0; i < Fx3uSerialClient.PointCount; i++)
            {
                int col = i / 8;
                int row = i % 8;
                int xBase = 18 + col * 190;
                int yBase = 30 + row * 37;

                Panel led = CreateLedPanel(xBase, yBase + 4, false);
                grpInputs.Controls.Add(led);
                _xLeds[i] = led;

                string pointName = Fx3uSerialClient.FormatPointName("X", i);
                Label lblName = new Label
                {
                    Location = new Point(xBase + 32, yBase + 6),
                    Size = new Size(46, 20),
                    Font = new Font("Microsoft JhengHei UI", 9.5F, FontStyle.Bold),
                    Text = pointName
                };
                grpInputs.Controls.Add(lblName);

                Label lblState = new Label
                {
                    Location = new Point(xBase + 84, yBase + 6),
                    Size = new Size(64, 20),
                    ForeColor = Color.DimGray,
                    Text = "OFF"
                };
                grpInputs.Controls.Add(lblState);
                _xStateLabels[i] = lblState;
            }
        }

        private Panel CreateLedPanel(int x, int y, bool initialOn)
        {
            Panel led = new Panel
            {
                Location = new Point(x, y),
                Size = new Size(22, 22),
                Tag = initialOn
            };
            led.Paint += LedPanel_Paint;
            return led;
        }

        private void LedPanel_Paint(object sender, PaintEventArgs e)
        {
            Panel led = sender as Panel;
            if (led == null)
            {
                return;
            }

            bool isOn = led.Tag is bool && (bool)led.Tag;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

            Rectangle rect = new Rectangle(1, 1, led.Width - 3, led.Height - 3);
            using (SolidBrush fillBrush = new SolidBrush(isOn ? LedOnColor : LedOffColor))
            {
                e.Graphics.FillEllipse(fillBrush, rect);
            }

            using (Pen borderPen = new Pen(isOn ? Color.DarkGreen : Color.Black, 1.5F))
            {
                e.Graphics.DrawEllipse(borderPen, rect);
            }
        }

        private void pnlConnLed_Paint(object sender, PaintEventArgs e)
        {
            bool connected = _plcClient.IsConnected;
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            Rectangle rect = new Rectangle(1, 1, pnlConnLed.Width - 3, pnlConnLed.Height - 3);
            using (SolidBrush brush = new SolidBrush(connected ? LedOnColor : LedOffColor))
            {
                e.Graphics.FillEllipse(brush, rect);
            }
            using (Pen pen = new Pen(Color.Black, 1.2F))
            {
                e.Graphics.DrawEllipse(pen, rect);
            }
        }

        private void MainForm_Load(object sender, EventArgs e)
        {
            RefreshPortList();
            UpdateConnectionUi(false);
        }

        private void MainForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            _isClosing = true;
            tmrPoll.Stop();
            _plcClient.PacketLogged -= OnPlcPacketLogged;
            _plcClient.Dispose();
        }

        private void RefreshPortList()
        {
            string previousSelection = cboPorts.SelectedItem as string;
            cboPorts.Items.Clear();
            string[] ports = Fx3uSerialClient.GetAvailablePorts();
            Array.Sort(ports, StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < ports.Length; i++)
            {
                cboPorts.Items.Add(ports[i]);
            }

            if (cboPorts.Items.Count > 0)
            {
                int idx = -1;
                if (!string.IsNullOrEmpty(previousSelection))
                {
                    idx = cboPorts.Items.IndexOf(previousSelection);
                }
                cboPorts.SelectedIndex = idx >= 0 ? idx : 0;
            }
        }

        private void btnRefreshPorts_Click(object sender, EventArgs e)
        {
            RefreshPortList();
            AppendLog("已重新掃描可用 COM Port。");
        }

        private void btnConnect_Click(object sender, EventArgs e)
        {
            if (_plcClient.IsConnected)
            {
                DisconnectPlc();
            }
            else
            {
                ConnectPlc();
            }
        }

        private void ConnectPlc()
        {
            string portName = cboPorts.SelectedItem as string;
            if (string.IsNullOrEmpty(portName))
            {
                MessageBox.Show(this, "找不到或未選擇 COM Port，請確認 USB/RS-422 連線後再試。",
                    "連線提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            try
            {
                _plcClient.Connect(portName);
                UpdateConnectionUi(true);
                AppendLog(string.Format("已連線至 {0} (9600, 7, Even, 1)。", portName));
                TriggerPollAsync();

                if (chkAutoPoll.Checked)
                {
                    tmrPoll.Interval = (int)numPollInterval.Value;
                    tmrPoll.Start();
                }
            }
            catch (Exception ex)
            {
                UpdateConnectionUi(false);
                AppendLog("連線失敗: " + ex.Message);
                MessageBox.Show(this, "無法開啟 " + portName + ":\r\n" + ex.Message,
                    "連線錯誤", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void DisconnectPlc()
        {
            tmrPoll.Stop();
            _plcClient.Disconnect();
            ResetIoIndicators();
            UpdateConnectionUi(false);
            AppendLog("已中斷 PLC 連線。");
        }

        private void UpdateConnectionUi(bool connected)
        {
            btnConnect.Text = connected ? "斷線" : "連線";
            cboPorts.Enabled = !connected;
            btnRefreshPorts.Enabled = !connected;
            btnReadOnce.Enabled = connected;
            lblConnStatus.Text = connected ? ("已連線 (" + _plcClient.PortName + ")") : "未連線";
            lblConnStatus.ForeColor = connected ? Color.DarkGreen : Color.DimGray;
            pnlConnLed.Invalidate();

            for (int i = 0; i < Fx3uSerialClient.PointCount; i++)
            {
                _yButtons[i].Enabled = connected;
            }

            tsslStatus.Text = connected
                ? string.Format("連線中: {0} | 9600, 7, Even, 1", _plcClient.PortName)
                : "就緒，請選擇 COM Port 連線。";
        }

        private void ResetIoIndicators()
        {
            for (int i = 0; i < Fx3uSerialClient.PointCount; i++)
            {
                _currentYStates[i] = false;
                _currentXStates[i] = false;
            }
            ApplyIoStatesToUi(_currentYStates, _currentXStates);
        }

        private void chkAutoPoll_CheckedChanged(object sender, EventArgs e)
        {
            if (_plcClient.IsConnected)
            {
                if (chkAutoPoll.Checked)
                {
                    tmrPoll.Interval = (int)numPollInterval.Value;
                    tmrPoll.Start();
                }
                else
                {
                    tmrPoll.Stop();
                }
            }
        }

        private void numPollInterval_ValueChanged(object sender, EventArgs e)
        {
            tmrPoll.Interval = (int)numPollInterval.Value;
        }

        private void btnReadOnce_Click(object sender, EventArgs e)
        {
            TriggerPollAsync();
        }

        private void tmrPoll_Tick(object sender, EventArgs e)
        {
            TriggerPollAsync();
        }

        private void TriggerPollAsync()
        {
            if (!_plcClient.IsConnected || _isPollingBusy || _isForceExecuting || _isClosing)
            {
                return;
            }

            _isPollingBusy = true;
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    bool[] yStates = _plcClient.ReadY0ToY17();
                    bool[] xStates = _plcClient.ReadX0ToX17();

                    SafeUiInvoke(delegate
                    {
                        if (!_plcClient.IsConnected || _isClosing)
                        {
                            return;
                        }
                        Array.Copy(yStates, _currentYStates, Fx3uSerialClient.PointCount);
                        Array.Copy(xStates, _currentXStates, Fx3uSerialClient.PointCount);
                        ApplyIoStatesToUi(_currentYStates, _currentXStates);
                        tsslStatus.Text = string.Format("連線中: {0} | 最後讀取: {1:HH:mm:ss.fff}",
                            _plcClient.PortName, DateTime.Now);
                    });
                }
                catch (Exception ex)
                {
                    SafeUiInvoke(delegate
                    {
                        if (_isClosing)
                        {
                            return;
                        }
                        AppendLog("讀取錯誤: " + ex.Message);
                        tsslStatus.Text = "讀取失敗: " + ex.Message;
                    });
                }
                finally
                {
                    _isPollingBusy = false;
                }
            });
        }

        private void BtnForceY_Click(object sender, EventArgs e)
        {
            Button btn = sender as Button;
            if (btn == null || !(btn.Tag is int) || !_plcClient.IsConnected || _isForceExecuting)
            {
                return;
            }

            int yIndex = (int)btn.Tag;
            // 依據畫面上目前記錄到的 Y 狀態決定送出 ON 或 OFF
            bool currentIsOn = _currentYStates[yIndex];
            bool targetState = !currentIsOn;
            string pointName = Fx3uSerialClient.FormatPointName("Y", yIndex);

            _isForceExecuting = true;
            btn.Enabled = false;

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    _plcClient.ToggleY(yIndex, currentIsOn);
                    bool[] yStates = _plcClient.ReadY0ToY17();
                    bool[] xStates = _plcClient.ReadX0ToX17();

                    SafeUiInvoke(delegate
                    {
                        if (_isClosing)
                        {
                            return;
                        }
                        Array.Copy(yStates, _currentYStates, Fx3uSerialClient.PointCount);
                        Array.Copy(xStates, _currentXStates, Fx3uSerialClient.PointCount);
                        ApplyIoStatesToUi(_currentYStates, _currentXStates);
                        AppendLog(string.Format("強制輸出: {0} -> {1} 成功", pointName, targetState ? "ON" : "OFF"));
                    });
                }
                catch (Exception ex)
                {
                    SafeUiInvoke(delegate
                    {
                        if (_isClosing)
                        {
                            return;
                        }
                        AppendLog(string.Format("強制輸出 {0} 失敗: {1}", pointName, ex.Message));
                        MessageBox.Show(this, string.Format("強制 {0} {1} 失敗:\r\n{2}",
                            pointName, targetState ? "ON" : "OFF", ex.Message),
                            "指令失敗", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    });
                }
                finally
                {
                    _isForceExecuting = false;
                    SafeUiInvoke(delegate
                    {
                        if (!_isClosing && _plcClient.IsConnected)
                        {
                            btn.Enabled = true;
                        }
                    });
                }
            });
        }

        private void ApplyIoStatesToUi(bool[] yStates, bool[] xStates)
        {
            for (int i = 0; i < Fx3uSerialClient.PointCount; i++)
            {
                bool yOn = yStates[i];
                _yLeds[i].Tag = yOn;
                _yLeds[i].Invalidate();

                string yName = Fx3uSerialClient.FormatPointName("Y", i);
                _yButtons[i].Text = yOn
                    ? (yName + " : ON (點按 OFF)")
                    : (yName + " : OFF (點按 ON)");
                _yButtons[i].BackColor = yOn ? Color.FromArgb(210, 248, 210) : SystemColors.Control;

                bool xOn = xStates[i];
                _xLeds[i].Tag = xOn;
                _xLeds[i].Invalidate();
                _xStateLabels[i].Text = xOn ? "ON" : "OFF";
                _xStateLabels[i].ForeColor = xOn ? Color.DarkGreen : Color.DimGray;
            }
        }

        private void OnPlcPacketLogged(string direction, byte[] data)
        {
            if (_isClosing)
            {
                return;
            }

            bool isForcePacket = _isForceExecuting;
            SafeUiInvoke(delegate
            {
                if (!chkLogPolling.Checked && !isForcePacket)
                {
                    return;
                }
                AppendLog(string.Format("[{0}] {1}", direction, Fx3uSerialClient.BytesToHex(data)));
            });
        }

        private void btnClearLog_Click(object sender, EventArgs e)
        {
            txtLog.Clear();
        }

        private void AppendLog(string message)
        {
            if (_isClosing || txtLog.IsDisposed)
            {
                return;
            }

            if (txtLog.Lines.Length > 300)
            {
                txtLog.Clear();
            }

            string line = string.Format("{0:HH:mm:ss.fff} {1}", DateTime.Now, message);
            txtLog.AppendText(line + Environment.NewLine);
        }

        private void SafeUiInvoke(MethodInvoker action)
        {
            if (_isClosing || IsDisposed || !IsHandleCreated)
            {
                return;
            }

            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(action);
                }
                else
                {
                    action();
                }
            }
            catch (ObjectDisposedException)
            {
            }
            catch (InvalidOperationException)
            {
            }
        }
    }
}
