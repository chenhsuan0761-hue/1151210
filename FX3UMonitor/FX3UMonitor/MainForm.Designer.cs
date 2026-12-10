using System;
using System.Drawing;
using System.Windows.Forms;

namespace FX3UMonitor
{
    partial class MainForm
    {
        private System.ComponentModel.IContainer components = null;

        private GroupBox grpConnection;
        private Label lblPort;
        private ComboBox cboPorts;
        private Button btnRefreshPorts;
        private Label lblSerialParams;
        private Button btnConnect;
        private Panel pnlConnLed;
        private Label lblConnStatus;
        private CheckBox chkAutoPoll;
        private Label lblInterval;
        private NumericUpDown numPollInterval;
        private Button btnReadOnce;

        private GroupBox grpOutputs;
        private GroupBox grpInputs;
        private GroupBox grpLog;
        private TextBox txtLog;
        private CheckBox chkLogPolling;
        private Button btnClearLog;
        private StatusStrip statusStrip;
        private ToolStripStatusLabel tsslStatus;
        private Timer tmrPoll;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this.grpConnection = new GroupBox();
            this.lblPort = new Label();
            this.cboPorts = new ComboBox();
            this.btnRefreshPorts = new Button();
            this.lblSerialParams = new Label();
            this.btnConnect = new Button();
            this.pnlConnLed = new Panel();
            this.lblConnStatus = new Label();
            this.chkAutoPoll = new CheckBox();
            this.lblInterval = new Label();
            this.numPollInterval = new NumericUpDown();
            this.btnReadOnce = new Button();

            this.grpOutputs = new GroupBox();
            this.grpInputs = new GroupBox();
            this.grpLog = new GroupBox();
            this.txtLog = new TextBox();
            this.chkLogPolling = new CheckBox();
            this.btnClearLog = new Button();
            this.statusStrip = new StatusStrip();
            this.tsslStatus = new ToolStripStatusLabel();
            this.tmrPoll = new Timer(this.components);

            this.grpConnection.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPollInterval)).BeginInit();
            this.grpLog.SuspendLayout();
            this.statusStrip.SuspendLayout();
            this.SuspendLayout();

            // 
            // grpConnection
            // 
            this.grpConnection.Controls.Add(this.lblPort);
            this.grpConnection.Controls.Add(this.cboPorts);
            this.grpConnection.Controls.Add(this.btnRefreshPorts);
            this.grpConnection.Controls.Add(this.lblSerialParams);
            this.grpConnection.Controls.Add(this.btnConnect);
            this.grpConnection.Controls.Add(this.pnlConnLed);
            this.grpConnection.Controls.Add(this.lblConnStatus);
            this.grpConnection.Controls.Add(this.chkAutoPoll);
            this.grpConnection.Controls.Add(this.lblInterval);
            this.grpConnection.Controls.Add(this.numPollInterval);
            this.grpConnection.Controls.Add(this.btnReadOnce);
            this.grpConnection.Location = new Point(12, 12);
            this.grpConnection.Name = "grpConnection";
            this.grpConnection.Size = new Size(920, 82);
            this.grpConnection.TabIndex = 0;
            this.grpConnection.TabStop = false;
            this.grpConnection.Text = "PLC 連線設定 (三菱 FX3U)";

            // lblPort
            this.lblPort.AutoSize = true;
            this.lblPort.Location = new Point(14, 28);
            this.lblPort.Name = "lblPort";
            this.lblPort.Size = new Size(65, 15);
            this.lblPort.Text = "COM Port:";

            // cboPorts
            this.cboPorts.DropDownStyle = ComboBoxStyle.DropDownList;
            this.cboPorts.Location = new Point(85, 24);
            this.cboPorts.Name = "cboPorts";
            this.cboPorts.Size = new Size(105, 23);
            this.cboPorts.TabIndex = 1;

            // btnRefreshPorts
            this.btnRefreshPorts.Location = new Point(196, 23);
            this.btnRefreshPorts.Name = "btnRefreshPorts";
            this.btnRefreshPorts.Size = new Size(76, 25);
            this.btnRefreshPorts.TabIndex = 2;
            this.btnRefreshPorts.Text = "重新掃描";
            this.btnRefreshPorts.UseVisualStyleBackColor = true;
            this.btnRefreshPorts.Click += new EventHandler(this.btnRefreshPorts_Click);

            // lblSerialParams
            this.lblSerialParams.AutoSize = true;
            this.lblSerialParams.ForeColor = Color.DimGray;
            this.lblSerialParams.Location = new Point(14, 55);
            this.lblSerialParams.Name = "lblSerialParams";
            this.lblSerialParams.Size = new Size(255, 15);
            this.lblSerialParams.Text = "通訊參數: Baud 9600 / Data 7 / Parity Even / Stop 1";

            // btnConnect
            this.btnConnect.Location = new Point(284, 22);
            this.btnConnect.Name = "btnConnect";
            this.btnConnect.Size = new Size(90, 28);
            this.btnConnect.TabIndex = 3;
            this.btnConnect.Text = "連線";
            this.btnConnect.UseVisualStyleBackColor = true;
            this.btnConnect.Click += new EventHandler(this.btnConnect_Click);

            // pnlConnLed
            this.pnlConnLed.Location = new Point(386, 27);
            this.pnlConnLed.Name = "pnlConnLed";
            this.pnlConnLed.Size = new Size(18, 18);
            this.pnlConnLed.Paint += new PaintEventHandler(this.pnlConnLed_Paint);

            // lblConnStatus
            this.lblConnStatus.AutoSize = true;
            this.lblConnStatus.Font = new Font("Microsoft JhengHei UI", 9F, FontStyle.Bold);
            this.lblConnStatus.Location = new Point(410, 28);
            this.lblConnStatus.Name = "lblConnStatus";
            this.lblConnStatus.Size = new Size(47, 16);
            this.lblConnStatus.Text = "未連線";

            // chkAutoPoll
            this.chkAutoPoll.AutoSize = true;
            this.chkAutoPoll.Checked = true;
            this.chkAutoPoll.CheckState = CheckState.Checked;
            this.chkAutoPoll.Location = new Point(540, 27);
            this.chkAutoPoll.Name = "chkAutoPoll";
            this.chkAutoPoll.Size = new Size(84, 19);
            this.chkAutoPoll.TabIndex = 4;
            this.chkAutoPoll.Text = "自動讀取";
            this.chkAutoPoll.UseVisualStyleBackColor = true;
            this.chkAutoPoll.CheckedChanged += new EventHandler(this.chkAutoPoll_CheckedChanged);

            // lblInterval
            this.lblInterval.AutoSize = true;
            this.lblInterval.Location = new Point(632, 28);
            this.lblInterval.Name = "lblInterval";
            this.lblInterval.Size = new Size(65, 15);
            this.lblInterval.Text = "週期(ms):";

            // numPollInterval
            this.numPollInterval.Increment = new decimal(new int[] { 50, 0, 0, 0 });
            this.numPollInterval.Location = new Point(702, 24);
            this.numPollInterval.Maximum = new decimal(new int[] { 5000, 0, 0, 0 });
            this.numPollInterval.Minimum = new decimal(new int[] { 50, 0, 0, 0 });
            this.numPollInterval.Name = "numPollInterval";
            this.numPollInterval.Size = new Size(70, 23);
            this.numPollInterval.TabIndex = 5;
            this.numPollInterval.Value = new decimal(new int[] { 200, 0, 0, 0 });
            this.numPollInterval.ValueChanged += new EventHandler(this.numPollInterval_ValueChanged);

            // btnReadOnce
            this.btnReadOnce.Enabled = false;
            this.btnReadOnce.Location = new Point(788, 22);
            this.btnReadOnce.Name = "btnReadOnce";
            this.btnReadOnce.Size = new Size(116, 28);
            this.btnReadOnce.TabIndex = 6;
            this.btnReadOnce.Text = "單次讀取 X / Y";
            this.btnReadOnce.UseVisualStyleBackColor = true;
            this.btnReadOnce.Click += new EventHandler(this.btnReadOnce_Click);

            // 
            // grpOutputs
            // 
            this.grpOutputs.Location = new Point(12, 102);
            this.grpOutputs.Name = "grpOutputs";
            this.grpOutputs.Size = new Size(512, 342);
            this.grpOutputs.TabIndex = 1;
            this.grpOutputs.TabStop = false;
            this.grpOutputs.Text = "輸出監控與強制控制 (Y0~Y7, Y10~Y17) - 按鈕依目前讀取狀態切換 ON/OFF";

            // 
            // grpInputs
            // 
            this.grpInputs.Location = new Point(536, 102);
            this.grpInputs.Name = "grpInputs";
            this.grpInputs.Size = new Size(396, 342);
            this.grpInputs.TabIndex = 2;
            this.grpInputs.TabStop = false;
            this.grpInputs.Text = "輸入狀態監控 (X0~X7, X10~X17)";

            // 
            // grpLog
            // 
            this.grpLog.Controls.Add(this.txtLog);
            this.grpLog.Controls.Add(this.chkLogPolling);
            this.grpLog.Controls.Add(this.btnClearLog);
            this.grpLog.Location = new Point(12, 452);
            this.grpLog.Name = "grpLog";
            this.grpLog.Size = new Size(920, 170);
            this.grpLog.TabIndex = 3;
            this.grpLog.TabStop = false;
            this.grpLog.Text = "通訊封包與事件紀錄";

            // txtLog
            this.txtLog.BackColor = Color.FromArgb(24, 24, 24);
            this.txtLog.Font = new Font("Consolas", 9F);
            this.txtLog.ForeColor = Color.Gainsboro;
            this.txtLog.Location = new Point(12, 24);
            this.txtLog.Multiline = true;
            this.txtLog.Name = "txtLog";
            this.txtLog.ReadOnly = true;
            this.txtLog.ScrollBars = ScrollBars.Vertical;
            this.txtLog.Size = new Size(786, 134);
            this.txtLog.TabIndex = 0;

            // chkLogPolling
            this.chkLogPolling.AutoSize = true;
            this.chkLogPolling.Location = new Point(806, 26);
            this.chkLogPolling.Name = "chkLogPolling";
            this.chkLogPolling.Size = new Size(106, 19);
            this.chkLogPolling.TabIndex = 1;
            this.chkLogPolling.Text = "顯示輪詢封包";
            this.chkLogPolling.UseVisualStyleBackColor = true;

            // btnClearLog
            this.btnClearLog.Location = new Point(806, 54);
            this.btnClearLog.Name = "btnClearLog";
            this.btnClearLog.Size = new Size(102, 28);
            this.btnClearLog.TabIndex = 2;
            this.btnClearLog.Text = "清除紀錄";
            this.btnClearLog.UseVisualStyleBackColor = true;
            this.btnClearLog.Click += new EventHandler(this.btnClearLog_Click);

            // 
            // statusStrip
            // 
            this.statusStrip.Items.AddRange(new ToolStripItem[] { this.tsslStatus });
            this.statusStrip.Location = new Point(0, 631);
            this.statusStrip.Name = "statusStrip";
            this.statusStrip.Size = new Size(944, 22);
            this.statusStrip.TabIndex = 4;
            this.statusStrip.Text = "statusStrip";

            // tsslStatus
            this.tsslStatus.Name = "tsslStatus";
            this.tsslStatus.Size = new Size(131, 17);
            this.tsslStatus.Text = "就緒，請選擇 COM Port 連線。";

            // tmrPoll
            this.tmrPoll.Interval = 200;
            this.tmrPoll.Tick += new EventHandler(this.tmrPoll_Tick);

            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new SizeF(7F, 15F);
            this.AutoScaleMode = AutoScaleMode.Font;
            this.ClientSize = new Size(944, 653);
            this.Controls.Add(this.grpConnection);
            this.Controls.Add(this.grpOutputs);
            this.Controls.Add(this.grpInputs);
            this.Controls.Add(this.grpLog);
            this.Controls.Add(this.statusStrip);
            this.Font = new Font("Microsoft JhengHei UI", 9F);
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.StartPosition = FormStartPosition.CenterScreen;
            this.Text = "機丙機台監控 - 三菱 PLC FX3U (Serial Port)";
            this.Load += new EventHandler(this.MainForm_Load);
            this.FormClosing += new FormClosingEventHandler(this.MainForm_FormClosing);

            this.grpConnection.ResumeLayout(false);
            this.grpConnection.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numPollInterval)).EndInit();
            this.grpLog.ResumeLayout(false);
            this.grpLog.PerformLayout();
            this.statusStrip.ResumeLayout(false);
            this.statusStrip.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
