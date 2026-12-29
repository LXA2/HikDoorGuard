// HikDoorGuard.cs - 海康门禁与录像机综合控制台 (单文件 WinForms C# 程序)
// 兼容 .NET 8 Windows (WinForms, x64, 零可为 null 警告) 与 .NET Framework 4.x
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace HikDoorGuard
{
    #region 海康 HCNetSDK P/Invoke 封装
    public static class HCNetSDK
    {
        [UnmanagedFunctionPointer(CallingConvention.StdCall)]
        public delegate void RealDataCallback(int handle, uint type, IntPtr buffer, uint size, IntPtr user);
        private const string DllName = "HCNetSDK.dll";

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        public static extern bool SetDllDirectory(string lpPathName);

        [DllImport(DllName)]
        public static extern bool NET_DVR_Init();

        [DllImport(DllName)]
        public static extern bool NET_DVR_Cleanup();

        [DllImport(DllName)]
        public static extern bool NET_DVR_SetConnectTime(uint dwWaitTime, uint dwTryTimes);

        [DllImport(DllName)]
        public static extern bool NET_DVR_SetReconnect(uint dwInterval, bool bEnableRecon);

        [DllImport(DllName)]
        public static extern uint NET_DVR_GetLastError();

        [DllImport(DllName)]
        public static extern int NET_DVR_Login_V40(ref NET_DVR_USER_LOGIN_INFO pLoginInfo, ref NET_DVR_DEVICEINFO_V40 lpDeviceInfo);

        [DllImport(DllName)]
        public static extern bool NET_DVR_Logout(int lUserID);

        [DllImport(DllName)]
        public static extern bool NET_DVR_ControlGateway(int lUserID, int lGatewayIndex, uint dwStaic);

        [DllImport(DllName)]
        public static extern bool NET_DVR_GetDVRConfig(int lUserID, uint dwCommand, int lChannel, IntPtr lpOutBuffer, uint dwOutBufferSize, ref uint lpBytesReturned);

        [DllImport(DllName)]
        public static extern int NET_DVR_RealPlay_V40(int lUserID, ref NET_DVR_PREVIEWINFO lpPreviewInfo, IntPtr fRealDataCallBack, IntPtr pUser);

        [DllImport(DllName, EntryPoint = "NET_DVR_RealPlay_V40")]
        public static extern int RealPlayWithCallback(int user, ref NET_DVR_PREVIEWINFO preview, RealDataCallback callback, IntPtr userData);

        [DllImport(DllName)]
        public static extern bool NET_DVR_StopRealPlay(int lRealHandle);

        [DllImport(DllName)]
        public static extern bool NET_DVR_SetAudioMode(uint dwMode);

        [DllImport(DllName)]
        public static extern bool NET_DVR_OpenSoundShare(int lRealHandle);

        [DllImport(DllName)]
        public static extern bool NET_DVR_CloseSoundShare(int lRealHandle);

        [DllImport(DllName)]
        public static extern bool NET_DVR_Volume(int lRealHandle, ushort wVolume);

        [DllImport(DllName)]
        public static extern int NET_DVR_StartVoiceCom_V30(int lUserID, uint dwVoiceChan, bool bNeedCBNoEncData, IntPtr cbVoiceDataCallBack, IntPtr pUser);

        [DllImport(DllName)]
        public static extern bool NET_DVR_StopVoiceCom(int lVoiceComHandle);

        [DllImport(DllName)]
        public static extern bool NET_DVR_SetVoiceComClientVolume(int lVoiceComHandle, ushort wVolume);

        public const uint NET_DVR_GET_ACS_WORK_STATUS_V50 = 2180;

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        public struct NET_DVR_USER_LOGIN_INFO
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 129)]
            public byte[] sDeviceAddress;
            public byte byUseTransport;
            public ushort wPort;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] sUserName;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] sPassword;
            public IntPtr cbLoginResult;
            public IntPtr pUser;
            public int bUseAsynLogin;
            public byte byProxyType;
            public byte byUseUTCTime;
            public byte byLoginMode;
            public byte byHttps;
            public int iProxyID;
            public byte byVerifyMode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 119)]
            public byte[] byRes3;

            public static NET_DVR_USER_LOGIN_INFO Create(string ip, int port, string user, string pass)
            {
                var info = new NET_DVR_USER_LOGIN_INFO
                {
                    sDeviceAddress = new byte[129],
                    sUserName = new byte[64],
                    sPassword = new byte[64],
                    byRes3 = new byte[119],
                    wPort = (ushort)port,
                    bUseAsynLogin = 0,
                    byLoginMode = 0
                };
                CopyAscii(ip, info.sDeviceAddress);
                CopyAscii(user, info.sUserName);
                CopyAscii(pass, info.sPassword);
                return info;
            }

            private static void CopyAscii(string src, byte[] dst)
            {
                if (string.IsNullOrEmpty(src)) return;
                var bytes = Encoding.ASCII.GetBytes(src);
                Array.Copy(bytes, 0, dst, 0, Math.Min(bytes.Length, dst.Length - 1));
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NET_DVR_DEVICEINFO_V30
        {
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48)]
            public byte[] sSerialNumber;
            public byte byAlarmInPortNum;
            public byte byAlarmOutPortNum;
            public byte byDiskNum;
            public byte byDVRType;
            public byte byChanNum;
            public byte byStartChan;
            public byte byAudioChanNum;
            public byte byIPChanNum;
            public byte byZeroChanNum;
            public byte byMainProto;
            public byte bySubProto;
            public byte bySupport;
            public byte bySupport1;
            public byte bySupport2;
            public ushort wDevType;
            public byte bySupport3;
            public byte byMultiStreamProto;
            public byte byStartDChan;
            public byte byStartDTalkChan;
            public byte byHighDChanNum;
            public byte bySupport4;
            public byte byLanguageType;
            public byte byVoiceInChanNum;
            public byte byStartVoiceInChanNo;
            public byte bySupport5;
            public byte bySupport6;
            public byte byMirrorChanNum;
            public ushort wStartMirrorChanNo;
            public byte bySupport7;
            public byte byRes2;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NET_DVR_DEVICEINFO_V40
        {
            public NET_DVR_DEVICEINFO_V30 struDeviceV30;
            public byte bySupportLock;
            public byte byRetryLoginTime;
            public byte byPasswordLevel;
            public byte byProxyType;
            public uint dwSurplusLockTime;
            public byte byCharEncodeType;
            public byte bySupportDev5;
            public byte bySupport;
            public byte byLoginMode;
            public uint dwOEMCode;
            public int iResidualValidity;
            public byte byResidualValidity;
            public byte bySingleStartDTalkChan;
            public byte bySingleDTalkChanNums;
            public byte byPassWordResetLevel;
            public byte bySupportStreamEncrypt;
            public byte byMarketType;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 238)]
            public byte[] byRes2;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NET_DVR_PREVIEWINFO
        {
            public int lChannel;
            public uint dwStreamType;   // 0-主码流, 1-子码流
            public uint dwLinkMode;     // 0-TCP
            public IntPtr hPlayWnd;
            public uint bBlocked;       // 0-非阻塞, 1-阻塞
            public uint bPassbackRecord;
            public byte byPreviewMode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] byStreamID;
            public byte byProtoType;
            public byte byRes1;
            public byte byVideoCodingType;
            public uint dwDisplayBufNum;
            public byte byNPQMode;
            public byte byRecvMetaData;
            public byte byDataType;
            public byte byReconnect;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 212)]
            public byte[] byRes;
        }

        [StructLayout(LayoutKind.Sequential)]
        public struct NET_DVR_ACS_WORK_STATUS_V50
        {
            public uint dwSize;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] byDoorLockStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] byDoorStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] byMagneticStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)]
            public byte[] byCaseStatus;
            public ushort wBatteryVoltage;
            public byte byBatteryLowVoltage;
            public byte byPowerSupplyStatus;
            public byte byMultiDoorInterlockStatus;
            public byte byAntiSneakStatus;
            public byte byHostAntiDismantleStatus;
            public byte byIndicatorLightStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] byCardReaderOnlineStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] byCardReaderAntiDismantleStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] byCardReaderVerifyMode;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 8)]
            public byte[] bySetupAlarmStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] byAlarmInStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64)]
            public byte[] byAlarmOutStatus;
            public uint dwCardNum;
            public byte byFireAlarmStatus;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 123)]
            public byte[] byRes2;
        }
    }
    #endregion

    #region 配置与设备模型
    public enum DeviceKind
    {
        AccessControl,
        NVR
    }

    public class DeviceInfo
    {
        public string Id { get; set; } = Guid.NewGuid().ToString("N");
        public string Name { get; set; } = "";
        public string Ip { get; set; } = "";
        public int Port { get; set; } = 8000;
        public string SerialNumber { get; set; } = "";
        public string Username { get; set; } = "admin";
        public string Password { get; set; } = "";
        public int Channel { get; set; } = 1;
        public int ChannelCount { get; set; } = 4; // 录像机默认 4 路
        public DeviceKind Kind { get; set; } = DeviceKind.AccessControl;

        // 运行时状态（不序列化）
        [System.Text.Json.Serialization.JsonIgnore]
        public int UserId { get; set; } = -1;
        [System.Text.Json.Serialization.JsonIgnore]
        public int DigitalStartChannel { get; set; } = 1;
        [System.Text.Json.Serialization.JsonIgnore]
        public int BackgroundStreamHandle { get; set; } = -1;
        [System.Text.Json.Serialization.JsonIgnore]
        public int RealHandle { get; set; } = -1;
        [System.Text.Json.Serialization.JsonIgnore]
        public int[] ChannelHandles { get; set; } = new int[] { -1, -1, -1, -1 };
        [System.Text.Json.Serialization.JsonIgnore]
        public int ActiveAudioChannelIndex { get; set; } = -1;
        [System.Text.Json.Serialization.JsonIgnore]
        public bool Connected { get; set; } = false;
        [System.Text.Json.Serialization.JsonIgnore]
        public bool SoundOn { get; set; } = false;
        [System.Text.Json.Serialization.JsonIgnore]
        public string LastError { get; set; } = "";
        [System.Text.Json.Serialization.JsonIgnore]
        public byte LockStatus { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public byte DoorStatus { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public byte MagneticStatus { get; set; }
        [System.Text.Json.Serialization.JsonIgnore]
        public bool StatusValid { get; set; } = false;
        [System.Text.Json.Serialization.JsonIgnore]
        public DateTime LastConnectAttempt { get; set; } = DateTime.MinValue;
    }

    public class AppConfig
    {
        public int WindowWidth { get; set; } = 1220;
        public int WindowHeight { get; set; } = 740;
        public bool KeepAccessStream { get; set; }
        public string SdkLibPath { get; set; } = "";
        public int ReconnectIntervalSec { get; set; } = 15;
        public int IdleTimeoutSec { get; set; } = 60;
        public int WarningBeforeHideSec { get; set; } = 15;
        public bool AutoStart { get; set; } = false;
        public uint HotkeyModifiers { get; set; } = 0x0002 | 0x0001; // Ctrl + Alt
        public uint HotkeyKey { get; set; } = (uint)Keys.D;           // D
        public List<DeviceInfo> Devices { get; set; } = new List<DeviceInfo>();
    }
    #endregion

    #region 门禁卡片控件
    public class AccessCard : Panel
    {
        public DeviceInfo Device { get; private set; }
        private readonly Label lblTitle;
        private readonly Label lblConn;
        private readonly Label lblStatus;
        public Panel VideoPanel { get; private set; }
        private readonly Button btnPlay;
        private readonly Button btnMute;
        private readonly Button btnTalk;

        public event Action<DeviceInfo, uint, string>? ControlRequested;
        public event Action<DeviceInfo, IntPtr>? ToggleVideoRequested;
        public event Action<DeviceInfo>? ToggleMuteRequested;
        public event Action<DeviceInfo>? TalkRequested;

        public AccessCard(DeviceInfo device)
        {
            Device = device;
            Width = 365;
            Height = 430;
            Margin = new Padding(8);
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;

            lblTitle = new Label
            {
                Text = $"{device.Name}  ({device.Ip}:{device.Port})",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Location = new Point(10, 8),
                Size = new Size(275, 24),
                ForeColor = Color.FromArgb(24, 34, 48)
            };

            lblConn = new Label
            {
                Text = "○ 未连接",
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Location = new Point(280, 8),
                Size = new Size(76, 24),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.Gray
            };

            lblStatus = new Label
            {
                Text = "电磁铁/门锁: 未知 | 门: 未知 | 门磁: 未知",
                Font = new Font("Microsoft YaHei UI", 8.5F),
                Location = new Point(10, 34),
                Size = new Size(345, 22),
                ForeColor = Color.FromArgb(75, 90, 110)
            };

            VideoPanel = new Panel
            {
                Location = new Point(10, 60),
                Size = new Size(344, 195),
                BackColor = Color.FromArgb(20, 24, 30)
            };
            var lblHint = new Label
            {
                Text = "未拉流（点击播放或按快捷键唤醒）",
                ForeColor = Color.FromArgb(160, 170, 185),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Microsoft YaHei UI", 9F)
            };
            VideoPanel.Controls.Add(lblHint);
            var full = new VideoFullButton { Text = "⛶ 全屏", Size = new Size(75, 27), Visible = false };
            full.Location = new Point(VideoPanel.Width - 81, 6);
            VideoPanel.Resize += (_, _) => full.Left = Math.Max(0, VideoPanel.ClientSize.Width - full.Width - 6);
            VideoPanel.MouseLeave += (_, _) => { if (!VideoPanel.ClientRectangle.Contains(VideoPanel.PointToClient(Cursor.Position))) full.Visible = false; };
            full.MouseLeave += (_, _) => { if (!VideoPanel.ClientRectangle.Contains(VideoPanel.PointToClient(Cursor.Position))) full.Visible = false; };
            full.Click += (_, _) => ShowFullscreen();
            full.FlatAppearance.BorderSize = 0;
            VideoPanel.Controls.Add(full);
            HoverVisibility.Attach(VideoPanel, full);

            btnPlay = MakeBtn("▶ 播放", 10, 263, 98, 32, Color.FromArgb(23, 105, 210), Color.White);
            btnPlay.Click += (s, e) => ToggleVideoRequested?.Invoke(Device, VideoPanel.Handle);

            btnMute = MakeBtn("🔇 静音中", 115, 263, 108, 32, Color.FromArgb(240, 244, 248), Color.FromArgb(30, 40, 55));
            btnMute.Click += (s, e) => ToggleMuteRequested?.Invoke(Device);

            btnTalk = MakeBtn("🎙 双向通话", 230, 263, 124, 32, Color.FromArgb(24, 134, 75), Color.White);
            btnTalk.Click += (s, e) => TalkRequested?.Invoke(Device);

            Controls.AddRange(new Control[] { lblTitle, lblConn, lblStatus, VideoPanel, btnPlay, btnMute, btnTalk });

            var btnOpen = MakeBtn("开门", 10, 308, 110, 38, Color.FromArgb(23, 105, 210), Color.White);
            btnOpen.Click += (s, e) => ControlRequested?.Invoke(Device, 1, "远程开门");

            var btnClose = MakeBtn("关门", 127, 308, 110, 38, Color.FromArgb(70, 88, 110), Color.White);
            btnClose.Click += (s, e) => ControlRequested?.Invoke(Device, 0, "关闭门锁/受控");

            var btnRestore = MakeBtn("受控", 244, 308, 110, 38, Color.FromArgb(40, 120, 90), Color.White);
            btnRestore.Click += (s, e) => ControlRequested?.Invoke(Device, 0, "恢复受控");

            var btnAlwaysOpen = MakeBtn("常开", 10, 355, 168, 36, Color.FromArgb(217, 119, 6), Color.White);
            btnAlwaysOpen.Click += (s, e) =>
            {
                if (MessageBox.Show($"确认将【{Device.Name}】设为【常开】模式吗？\n门锁将持续保持解锁状态！", "确认常开", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    ControlRequested?.Invoke(Device, 2, "常开");
            };

            var btnAlwaysClosed = MakeBtn("常闭", 186, 355, 168, 36, Color.FromArgb(185, 28, 28), Color.White);
            btnAlwaysClosed.Click += (s, e) =>
            {
                if (MessageBox.Show($"确认将【{Device.Name}】设为【常闭】模式吗？\n门锁将强制锁闭！", "确认常闭", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    ControlRequested?.Invoke(Device, 3, "常闭");
            };

            Controls.AddRange(new Control[] { btnOpen, btnClose, btnRestore, btnAlwaysOpen, btnAlwaysClosed });
        }

        private void ShowFullscreen()
        {
            if (!Device.Connected || Device.UserId < 0) return;
            using var window = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
                Bounds = Screen.FromControl(this).Bounds, BackColor = Color.Black, KeyPreview = true };
            var surface = new Panel { Dock = DockStyle.Fill, BackColor = Color.Black };
            window.Controls.Add(surface);
            window.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) window.Close(); };
            surface.DoubleClick += (_, _) => window.Close();
            var exit = new Button { Text = "退出全屏  Esc", Dock = DockStyle.Right, Width = 130, FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(45, 55, 70), ForeColor = Color.White };
            exit.FlatAppearance.BorderSize = 0;
            exit.Click += (_, _) => window.Close();
            var toolbar = new Panel { Dock = DockStyle.Top, Height = 34, BackColor = Color.FromArgb(35, 45, 60) };
            toolbar.Controls.Add(exit);
            window.Controls.Add(toolbar);
            toolbar.BringToFront();
            FullscreenToolbar.AutoHide(window, toolbar);
            int handle = -1;
            window.Shown += (_, _) =>
            {
                var preview = new HCNetSDK.NET_DVR_PREVIEWINFO { lChannel = Device.Channel, dwStreamType = 1,
                    hPlayWnd = surface.Handle, byStreamID = new byte[32], byRes = new byte[212] };
                handle = StreamTraffic.Start(Device.UserId, ref preview);
                if (handle < 0) window.Close();
            };
            window.FormClosed += (_, _) => { if (handle >= 0) HCNetSDK.NET_DVR_StopRealPlay(handle); };
            window.ShowDialog(this);
        }

        private static Button MakeBtn(string text, int x, int y, int w, int h, Color bg, Color fg)
        {
            bool danger = text == "常闭";
            bg = danger ? Color.FromArgb(115, 55, 62) : Color.FromArgb(52, 70, 92);
            fg = Color.White;
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public void RefreshView()
        {
            lblTitle.Text = $"{Device.Name}  ({Device.Ip}:{Device.Port})";
            lblConn.Text = Device.Connected ? "✓ 已连接" : "○ 未连接";
            lblConn.ForeColor = Device.Connected ? Color.FromArgb(16, 150, 72) : Color.FromArgb(160, 168, 180);

            if (Device.Connected && Device.StatusValid)
                lblStatus.Text = $"电磁铁/锁: {MapLock(Device.LockStatus)}  |  门: {MapDoor(Device.DoorStatus)}  |  门磁: {MapMag(Device.MagneticStatus)}";
            else
                lblStatus.Text = Device.Connected ? "已连接，等待状态刷新..." : (string.IsNullOrEmpty(Device.LastError) ? "离线" : $"错误: {Device.LastError}");

            btnPlay.Text = Device.RealHandle >= 0 ? "⏹ 停止" : "▶ 播放";
            btnPlay.BackColor = Device.RealHandle >= 0 ? Color.FromArgb(185, 28, 28) : Color.FromArgb(23, 105, 210);

            btnMute.Text = Device.SoundOn ? "🔊 声音开" : "🔇 静音中";
            btnMute.BackColor = ThemeStyles.Dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
            btnMute.ForeColor = ThemeStyles.Dark ? Color.White : Color.FromArgb(30, 45, 65);
            btnPlay.BackColor = ThemeStyles.Dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
            btnPlay.ForeColor = ThemeStyles.Dark ? Color.White : Color.FromArgb(30, 45, 65);
        }

        private static string MapLock(byte v) => v == 0 ? "关闭(上锁)" : v == 1 ? "打开(解锁)" : $"状态({v})";
        private static string MapDoor(byte v) => v == 0 ? "关闭" : v == 1 ? "休眠/常开" : v == 2 ? "打开" : $"状态({v})";
        private static string MapMag(byte v) => v == 0 ? "闭合" : v == 1 ? "开启" : $"状态({v})";
    }
    #endregion

    #region 录像机 4 路多画面卡片控件 (无通话功能)
    public class NvrMultiCard : Panel
    {
        public DeviceInfo Device { get; private set; }
        private readonly Label lblTitle;
        private readonly Label lblConn;
        private readonly Panel[] chPanels = new Panel[4];
        private readonly Button[] chBtns = new Button[4];
        private readonly Button btnAllPlay;
        private bool _showVideo = true;

        public event Action<DeviceInfo, int, IntPtr>? ToggleChannelVideoRequested;
        public event Action<DeviceInfo, IntPtr[]>? StartAllChannelsRequested;
        public event Action<DeviceInfo>? StopAllChannelsRequested;

        private void OpenFullscreen(int initialChannel)
        {
            if (!Device.Connected) return;
            using var form = new Form { FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
                Bounds = Screen.FromControl(this).Bounds, BackColor = Color.Black, KeyPreview = true };
            var grid = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
            for (int i = 0; i < 2; i++) { grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); grid.RowStyles.Add(new RowStyle(SizeType.Percent, 50)); }
            var surfaces = Enumerable.Range(0, 4).Select(_ => new Panel { Dock = DockStyle.Fill, BackColor = Color.Black }).ToArray();
            var handles = new[] { -1, -1, -1, -1 };
            foreach (var surface in surfaces) grid.Controls.Add(surface);
            form.Controls.Add(grid);
            void Stop()
            {
                for (int i = 0; i < 4; i++) if (handles[i] >= 0) { HCNetSDK.NET_DVR_StopRealPlay(handles[i]); handles[i] = -1; }
            }
            void Show(int channel)
            {
                Stop();
                grid.Controls.Clear();
                grid.ColumnCount = channel < 0 ? 2 : 1;
                grid.RowCount = channel < 0 ? 2 : 1;
                for (int i = 0; i < 4; i++)
                {
                    if (channel >= 0 && i != channel) continue;
                    grid.Controls.Add(surfaces[i]);
                    var preview = new HCNetSDK.NET_DVR_PREVIEWINFO { lChannel = Device.DigitalStartChannel + i,
                        dwStreamType = 1, hPlayWnd = surfaces[i].Handle, byStreamID = new byte[32], byRes = new byte[212] };
                    handles[i] = StreamTraffic.Start(Device.UserId, ref preview);
                }
            }
            for (int i = 0; i < 4; i++) { int index = i; surfaces[i].DoubleClick += (_, _) => form.Close(); }
            var bar = new Panel { Dock = DockStyle.Top, Height = 36, BackColor = Color.FromArgb(35, 45, 60) };
            var choices = new FlowLayoutPanel { Dock = DockStyle.Left, Width = 420, WrapContents = false };
            bar.Controls.Add(choices);
            void AddButton(string text, Action action) { var b = new Button { Text = text, FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = bar.BackColor, AutoSize = true }; b.FlatAppearance.BorderSize = 0; b.Click += (_, _) => action(); choices.Controls.Add(b); }
            AddButton("四分屏", () => Show(-1));
            for (int i = 0; i < 4; i++) { int index = i; AddButton($"CH{i + 1}", () => Show(index)); }
            var exit = new Button { Text = "退出 Esc", Dock = DockStyle.Right, Width = 100, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = bar.BackColor };
            exit.FlatAppearance.BorderSize = 0;
            exit.Click += (_, _) => form.Close();
            bar.Controls.Add(exit);
            form.Controls.Add(bar); bar.BringToFront();
            FullscreenToolbar.AutoHide(form, bar);
            form.KeyDown += (_, e) => { if (e.KeyCode == Keys.Escape) form.Close(); };
            form.Shown += (_, _) => Show(initialChannel);
            form.FormClosed += (_, _) => Stop();
            form.ShowDialog(this);
        }

        public void RefreshVideoSurface(int index)
        {
            var panel = chPanels[index];
            bool playing = Device.ChannelHandles[index] >= 0;
            foreach (Control child in panel.Controls) child.Visible = child is Button ? false : !_showVideo || !playing;
            if (!playing || !_showVideo)
            {
                panel.BackColor = Color.FromArgb(20, 24, 30);
                foreach (Control child in panel.Controls) { child.BringToFront(); child.Invalidate(); child.Update(); }
                panel.Invalidate(true);
                panel.Update();
            }
        }

        public void EnsureStreams()
        {
            if (!Device.Connected) return;
            StartAllChannelsRequested?.Invoke(Device, chPanels.Select(p => p.Handle).ToArray());
        }

        private void UpdateVideoVisibility()
        {
            for (int i = 0; i < chPanels.Length; i++)
            {
                var panel = chPanels[i];
                foreach (Control child in panel.Controls)
                {
                    child.Visible = child is not Button && (!_showVideo || Device.ChannelHandles[i] < 0);
                    if (child.Visible) child.BringToFront();
                }
                panel.Invalidate(true);
            }
        }

        public void LayoutVideoPanels()
        {
            if (chPanels[0] == null) return;
            float sx = Width / 560f, sy = Height / 420f;
            lblTitle.AutoEllipsis = true;
            lblTitle.Visible = true;
            lblConn.Visible = true;
            lblTitle.Bounds = new Rectangle((int)(10 * sx), (int)(8 * sy), (int)(430 * sx), (int)(24 * sy));
            lblConn.Bounds = new Rectangle((int)(450 * sx), (int)(8 * sy), (int)(100 * sx), (int)(24 * sy));
            lblTitle.BringToFront();
            lblConn.BringToFront();
            for (int i = 0; i < 4; i++)
                chPanels[i].Bounds = new Rectangle((int)((10 + i % 2 * 274) * sx),
                    (int)((38 + i / 2 * 152) * sy), (int)(264 * sx), (int)(144 * sy));
        }

        public NvrMultiCard(DeviceInfo device)
        {
            Device = device;
            Width = 560;
            Height = 420;
            Margin = new Padding(8);
            BackColor = Color.White;
            BorderStyle = BorderStyle.FixedSingle;

            lblTitle = new Label
            {
                Text = $"{device.Name}  ({device.Ip}:{device.Port}) · 4路实时",
                Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold),
                Location = new Point(10, 8),
                Size = new Size(440, 24),
                ForeColor = Color.FromArgb(24, 34, 48)
            };

            lblConn = new Label
            {
                Text = "○ 未连接",
                Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold),
                Location = new Point(455, 8),
                Size = new Size(92, 24),
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.Gray
            };

            Controls.Add(lblTitle);
            Controls.Add(lblConn);

            int gridTop = 38;
            int cellW = 264;
            int cellH = 144;
            for (int i = 0; i < 4; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int x = 10 + col * (cellW + 10);
                int y = gridTop + row * (cellH + 8);

                var p = new Panel
                {
                    Location = new Point(x, y),
                    Size = new Size(cellW, cellH),
                    BackColor = Color.FromArgb(20, 24, 30)
                };
                var lbl = new Label
                {
                    Text = $"通道 {i + 1}",
                    ForeColor = Color.FromArgb(180, 195, 210),
                    BackColor = Color.FromArgb(20, 24, 30),
                    Dock = DockStyle.Fill,
                    TextAlign = ContentAlignment.MiddleCenter,
                    Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold)
                };
                p.Controls.Add(lbl);
                int channelIndex = i;
                var fullscreen = new VideoFullButton { Text = "⛶", Visible = false, Size = new Size(32, 26) };
                fullscreen.FlatAppearance.BorderSize = 0;
                fullscreen.Location = new Point(cellW - 36, 4);
                fullscreen.Anchor = AnchorStyles.Top | AnchorStyles.Right;
                p.Resize += (_, _) => fullscreen.Location = new Point(Math.Max(0, p.ClientSize.Width - fullscreen.Width - 4), 4);
                fullscreen.Click += (_, _) => OpenFullscreen(channelIndex);
                p.Controls.Add(fullscreen);
                HoverVisibility.Attach(p, fullscreen);
                p.MouseLeave += (_, _) => { if (!p.ClientRectangle.Contains(p.PointToClient(Cursor.Position))) fullscreen.Visible = false; };
                fullscreen.MouseLeave += (_, _) => { if (!p.ClientRectangle.Contains(p.PointToClient(Cursor.Position))) fullscreen.Visible = false; };
                chPanels[i] = p;
                Controls.Add(p);
            }

            var allFullscreen = new VideoFullButton { Text = "全屏", FollowTheme = true, Size = new Size(60, 30),
                Location = new Point(145, 346) };
            allFullscreen.FlatAppearance.BorderSize = 0;
            allFullscreen.Click += (_, _) => OpenFullscreen(-1);
            Controls.Add(allFullscreen);

            btnAllPlay = MakeBtn("▶ 全部 4 路播放", 10, 346, 130, 30, Color.FromArgb(23, 105, 210), Color.White);
            btnAllPlay.Click += (s, e) =>
            {
                _showVideo = !_showVideo;
                if (_showVideo) EnsureStreams();
                UpdateVideoVisibility();
                RefreshView();
            };
            Controls.Add(btnAllPlay);

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var b = MakeBtn($"CH{i + 1}", 265 + i * 71, 346, 65, 30, Color.FromArgb(235, 240, 246), Color.FromArgb(30, 40, 55));
                b.Click += (s, e) => ToggleChannelVideoRequested?.Invoke(Device, idx, chPanels[idx].Handle);
                chBtns[i] = b;
                Controls.Add(b);
            }

        }

        private static Button MakeBtn(string text, int x, int y, int w, int h, Color bg, Color fg)
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(x, y),
                Size = new Size(w, h),
                BackColor = bg,
                ForeColor = fg,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Microsoft YaHei UI", 8.5F, FontStyle.Bold),
                Cursor = Cursors.Hand
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public void RefreshView()
        {
            lblTitle.Text = $"{Device.Name}  ({Device.Ip}:{Device.Port}) · 4路实时";
            btnAllPlay.Text = _showVideo ? "停止播放" : "播放";
            btnAllPlay.BackColor = ThemeStyles.Dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
            btnAllPlay.ForeColor = ThemeStyles.Dark ? Color.White : Color.FromArgb(30, 45, 65);
            lblConn.Text = Device.Connected ? "✓ 已连接" : "○ 未连接";
            lblConn.ForeColor = Device.Connected ? Color.FromArgb(16, 150, 72) : Color.FromArgb(160, 168, 180);

            for (int i = 0; i < 4; i++)
            {
                bool playing = i < Device.ChannelHandles.Length && Device.ChannelHandles[i] >= 0;
                chBtns[i].Text = playing ? $"⏹ CH{i + 1}" : $"▶ CH{i + 1}";
                chBtns[i].BackColor = ThemeStyles.Dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
                chBtns[i].ForeColor = ThemeStyles.Dark ? Color.White : Color.FromArgb(30, 45, 65);
            }
        }
    }
    #endregion

    #region 门禁双向通话窗口
    public class TalkForm : Form
    {
        private readonly DeviceInfo _device;
        private readonly Action<DeviceInfo, uint, string> _doorControl;
        private readonly Panel _videoPanel;
        private readonly ComboBox _cmbMic;
        private readonly TrackBar _tbVol;
        private int _voiceHandle = -1;
        private int _videoHandle = -1;
        private readonly Label _lblState;

        public TalkForm(DeviceInfo device, Action<DeviceInfo, uint, string> doorControl)
        {
            _device = device;
            _doorControl = doorControl;
            Text = $"双向通话 - {device.Name} ({device.Ip})";
            Size = new Size(560, 520);
            StartPosition = FormStartPosition.CenterParent;
            BackColor = Color.FromArgb(245, 247, 250);

            _videoPanel = new Panel { Location = new Point(12, 12), Size = new Size(520, 310), BackColor = Color.Black };
            Controls.Add(_videoPanel);

            _lblState = new Label { Text = "正在建立对讲...", Location = new Point(12, 330), Size = new Size(520, 22), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(23, 105, 210) };
            Controls.Add(_lblState);

            Controls.Add(new Label { Text = "麦克风:", Location = new Point(12, 362), Size = new Size(60, 24) });
            _cmbMic = new ComboBox { Location = new Point(75, 358), Size = new Size(240, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            _cmbMic.Items.Add("系统默认麦克风 (SDK 自动选择)");
            _cmbMic.SelectedIndex = 0;
            Controls.Add(_cmbMic);

            Controls.Add(new Label { Text = "音量:", Location = new Point(328, 362), Size = new Size(45, 24) });
            _tbVol = new TrackBar { Location = new Point(372, 354), Size = new Size(160, 35), Minimum = 0, Maximum = 100, Value = 80, TickStyle = TickStyle.None };
            _tbVol.Scroll += (s, e) =>
            {
                if (_voiceHandle >= 0)
                    HCNetSDK.NET_DVR_SetVoiceComClientVolume(_voiceHandle, (ushort)(_tbVol.Value * 655));
            };
            Controls.Add(_tbVol);

            var btnOpen = new Button { Text = "开门", Location = new Point(12, 412), Size = new Size(160, 46), BackColor = Color.FromArgb(23, 105, 210), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            btnOpen.Click += (s, e) => _doorControl(_device, 1, "远程开门(通话窗)");

            var btnClose = new Button { Text = "关门/受控", Location = new Point(185, 412), Size = new Size(160, 46), BackColor = Color.FromArgb(70, 88, 110), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            btnClose.Click += (s, e) => _doorControl(_device, 0, "关门/受控(通话窗)");

            var btnHang = new Button { Text = "挂断并关闭", Location = new Point(358, 412), Size = new Size(174, 46), BackColor = Color.FromArgb(185, 28, 28), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold) };
            btnHang.Click += (s, e) => Close();

            Controls.AddRange(new Control[] { btnOpen, btnClose, btnHang });

            Load += (s, e) => StartTalkAndVideo();
            FormClosing += (s, e) => StopTalkAndVideo();
            Shown += (s, e) => ThemeStyles.Apply(this, ThemeStyles.Dark);
        }

        private void StartTalkAndVideo()
        {
            if (!_device.Connected || _device.UserId < 0)
            {
                _lblState.Text = "设备未连接，无法开启通话。";
                _lblState.ForeColor = Color.Red;
                return;
            }

            var prev = new HCNetSDK.NET_DVR_PREVIEWINFO
            {
                lChannel = _device.Channel,
                dwStreamType = 1,
                dwLinkMode = 0,
                hPlayWnd = _videoPanel.Handle,
                bBlocked = 0,
                byStreamID = new byte[32],
                byRes = new byte[212]
            };
            _videoHandle = StreamTraffic.Start(_device.UserId, ref prev);

            _voiceHandle = HCNetSDK.NET_DVR_StartVoiceCom_V30(_device.UserId, 1, false, IntPtr.Zero, IntPtr.Zero);
            if (_voiceHandle >= 0)
            {
                HCNetSDK.NET_DVR_SetVoiceComClientVolume(_voiceHandle, (ushort)(_tbVol.Value * 655));
                _lblState.Text = "双向通话已接通";
                _lblState.ForeColor = Color.FromArgb(16, 150, 72);
            }
            else
            {
                uint err = HCNetSDK.NET_DVR_GetLastError();
                _lblState.Text = $"对讲启动失败 (SDK 错误码 {err}) - 请检查音频库或设备是否支持";
                _lblState.ForeColor = Color.Red;
            }
        }

        private void StopTalkAndVideo()
        {
            if (_voiceHandle >= 0) { HCNetSDK.NET_DVR_StopVoiceCom(_voiceHandle); _voiceHandle = -1; }
            if (_videoHandle >= 0) { HCNetSDK.NET_DVR_StopRealPlay(_videoHandle); _videoHandle = -1; }
        }
    }
    #endregion

    #region 主窗口
    public class MainForm : Form
    {
        private const int WM_HOTKEY = 0x0312;
        private const int HOTKEY_ID = 9001;
        private const string RegRunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        private const string AppRunName = "HikDoorGuard";

        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private readonly AppConfig _cfg = new AppConfig();
        private readonly string _rootDir;
        private readonly string _logPath;
        private readonly string _devicesJsonPath;
        private bool _sdkInited = false;
        private bool _isExiting = false;
        private DeviceKind _currentMode = DeviceKind.AccessControl;
        private Button _accessModeButton = null!;
        private Button _nvrModeButton = null!;

        private NotifyIcon _tray = null!;
        private FlowLayoutPanel _cardsPanel = null!;
        private readonly List<AccessCard> _accessCards = new List<AccessCard>();
        private readonly List<NvrMultiCard> _nvrCards = new List<NvrMultiCard>();
        private PageHost _tabs = null!;
        private CardScrollHost _cardScroll = null!;
        private Action? _themeNavigation;
        private TextBox _txtLog = null!;
        private DataGridView _dgvManage = null!;
        private Panel _idleBanner = null!;
        private Label _lblIdleWarn = null!;

        private readonly System.Windows.Forms.Timer _uiTimer;
        private DateTime _lastActiveAt = DateTime.Now;
        private bool _connecting = false;
        private int _statusPolling;
        private readonly System.Collections.Concurrent.ConcurrentDictionary<int, byte[]> _latestPackets = new();
        private HCNetSDK.RealDataCallback? _bufferCallback;
        private void InitializeBufferCallback() => _bufferCallback ??= (handle, _, buffer, size, _) =>
        {
            StreamTraffic.Count(size);
            if (size > 0 && size <= 4 * 1024 * 1024 && buffer != IntPtr.Zero)
            {
                var data = new byte[(int)size]; Marshal.Copy(buffer, data, 0, (int)size);
                _latestPackets[handle] = data;
            }
        };
        private int _reachabilityPolling;
        private long _lastRx = -1;
        private DateTime _lastNetworkSample = DateTime.UtcNow;
        private int _networkChanged;
        private readonly Label _networkRate = new Label { AutoSize = true, Text = "网络采样中" };

        public MainForm()
        {
            _rootDir = AppDomain.CurrentDomain.BaseDirectory;
            try
            {
                string streamSettings = Path.Combine(_rootDir, "stream-settings.json");
                if (File.Exists(streamSettings)) _cfg.KeepAccessStream = JsonSerializer.Deserialize<bool>(File.ReadAllText(streamSettings));
            }
            catch (IOException) { }
            catch (JsonException) { }
            _logPath = Path.Combine(_rootDir, "hik_guard.log");
            _devicesJsonPath = Path.Combine(_rootDir, "devices.json");

            Text = "海康门禁与录像机综合控制台";
            try
            {
                string layoutPath = Path.Combine(_rootDir, "window-size.json");
                if (File.Exists(layoutPath))
                {
                    var size = JsonSerializer.Deserialize<int[]>(File.ReadAllText(layoutPath));
                    if (size?.Length == 2) { _cfg.WindowWidth = size[0]; _cfg.WindowHeight = size[1]; }
                }
            }
            catch (IOException) { }
            catch (JsonException) { }
            Size = new Size(Math.Max(800, _cfg.WindowWidth), Math.Max(500, _cfg.WindowHeight));
            MinimumSize = new Size(800, 500);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(242, 245, 249);
            KeyPreview = true;

            LoadDevicesAndCredentials();
            BuildUI();
            ThemeStyles.Apply(this, ThemeStyles.Load());
            _themeNavigation?.Invoke();
            SetupTray();
            System.Net.NetworkInformation.NetworkChange.NetworkAddressChanged += OnNetworkChanged;
            InitSdk();
            RegisterConfiguredHotkey();

            var activity = new WindowActivity(this, ResetIdle);
            Application.AddMessageFilter(activity);
            FormClosed += (_, _) => activity.Dispose();

            _uiTimer = new System.Windows.Forms.Timer { Interval = 1000 };
            _uiTimer.Tick += UiTimer_Tick;
            _uiTimer.Start();
            Resize += (_, _) => ResizeCards();
            int lastContentWidth = _cardsPanel.Width;
            _cardsPanel.SizeChanged += (_, _) =>
            {
                if (_cardsPanel.Width == lastContentWidth) return;
                lastContentWidth = _cardsPanel.Width;
                ResizeCards();
            };
            Shown += (_, _) => { ResizeCards(); StartVisibleVideos(); };
            _tabs.SelectedIndexChanged += (_, _) => { if (_tabs.SelectedIndex == 0) StartVisibleVideos(); };

            FormClosing += MainForm_FormClosing;
            Log($"程序已启动，共加载 {_cfg.Devices.Count} 台设备。默认进入门禁模式。");
        }

        private void BuildUI()
        {
            var topBar = new Panel { Dock = DockStyle.Top, Height = 52, BackColor = Color.White };
            var btnAccess = new Button { Text = "🚪 门禁模式", Location = new Point(14, 9), Size = new Size(125, 34), BackColor = Color.FromArgb(23, 105, 210), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            var btnNvr = new Button { Text = "📹 录像机模式", Location = new Point(147, 9), Size = new Size(125, 34), BackColor = Color.FromArgb(235, 240, 246), ForeColor = Color.FromArgb(30, 40, 55), FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold) };
            _accessModeButton = btnAccess;
            _nvrModeButton = btnNvr;
            var btnStopAll = new Button { Text = "⏹ 停止所有视频", Location = new Point(288, 9), Size = new Size(130, 34), BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.FromArgb(60, 70, 85), FlatStyle = FlatStyle.Flat };
            var btnImport = new Button { Text = "📥 导入 iVMS CSV", Location = new Point(428, 9), Size = new Size(140, 34), BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.FromArgb(60, 70, 85), FlatStyle = FlatStyle.Flat };
            var btnReconnectNow = new Button { Text = "🔄 立即重连", Location = new Point(578, 9), Size = new Size(110, 34), BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.FromArgb(60, 70, 85), FlatStyle = FlatStyle.Flat };
            var btnTheme = new Button { Text = "深色模式", Location = new Point(700, 9), Size = new Size(100, 34), BackColor = Color.FromArgb(245, 247, 250), ForeColor = Color.FromArgb(60, 70, 85), FlatStyle = FlatStyle.Flat };
            btnTheme.Click += (s, e) =>
            {
                bool dark = !ThemeStyles.Dark;
                foreach (Form form in Application.OpenForms)
                    ThemeStyles.Apply(form, dark);
                _themeNavigation?.Invoke();
                ThemeStyles.Save(dark);
                foreach (var card in _accessCards) card.RefreshView();
                foreach (var card in _nvrCards) card.RefreshView();
                btnTheme.Text = dark ? "浅色模式" : "深色模式";
            };

            btnAccess.Click += (s, e) =>
            {
                _currentMode = DeviceKind.AccessControl;
                UpdateModeButtons();
                btnAccess.BackColor = Color.FromArgb(23, 105, 210); btnAccess.ForeColor = Color.White;
                btnNvr.BackColor = Color.FromArgb(235, 240, 246); btnNvr.ForeColor = Color.FromArgb(30, 40, 55);
                RebuildCards();
                _tabs.SelectedIndex = 0;
                StartVisibleVideos();
            };
            btnNvr.Click += (s, e) =>
            {
                _currentMode = DeviceKind.NVR;
                UpdateModeButtons();
                btnNvr.BackColor = Color.FromArgb(23, 105, 210); btnNvr.ForeColor = Color.White;
                btnAccess.BackColor = Color.FromArgb(235, 240, 246); btnAccess.ForeColor = Color.FromArgb(30, 40, 55);
                RebuildCards();
                _tabs.SelectedIndex = 0;
                StartVisibleVideos();
            };
            btnStopAll.Click += (s, e) => StopAllVideos();
            btnImport.Click += (s, e) => ImportIvmsCsvDialog();
            btnReconnectNow.Click += (s, e) =>
            {
                foreach (var d in _cfg.Devices.Where(x => !x.Connected))
                    d.LastConnectAttempt = DateTime.MinValue;
                Log("已触发全量离线设备立即重连。");
            };

            btnReconnectNow.Location = new Point(288, 9);
            btnTheme.Location = new Point(410, 9);
            var pin = new Button { Text = "置顶", Location = new Point(522, 9), Size = new Size(75, 34) };
            pin.Click += (_, _) => { TopMost = !TopMost; pin.Text = TopMost ? "取消置顶" : "置顶"; };
            topBar.Controls.AddRange(new Control[] { btnAccess, btnNvr, btnReconnectNow, btnTheme, pin });
            _networkRate.Location = new Point(620, 17);
            topBar.Controls.Add(_networkRate);
            btnTheme.Text = ThemeStyles.Load() ? "浅色模式" : "深色模式";
            Controls.Add(topBar);

            _idleBanner = new Panel { Dock = DockStyle.Bottom, Height = 42, BackColor = Color.FromArgb(255, 243, 205), Visible = false };
            _lblIdleWarn = new Label { Text = "未操作，15 秒后即将关闭视频并退回托盘", Dock = DockStyle.Left, Width = 440, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0), Font = new Font("Microsoft YaHei UI", 9.5F, FontStyle.Bold), ForeColor = Color.FromArgb(133, 100, 4) };
            var btnCancelIdle = new Button { Text = "取消", Dock = DockStyle.Right, Width = 100, BackColor = Color.FromArgb(217, 119, 6), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            btnCancelIdle.Click += (s, e) => ResetIdle();
            _idleBanner.Controls.Add(_lblIdleWarn);
            _idleBanner.Controls.Add(btnCancelIdle);
            Controls.Add(_idleBanner);

            _tabs = new PageHost { Dock = DockStyle.Fill, Font = new Font("Microsoft YaHei UI", 9.5F) };

            // Tab 1: 首页控制台
            var tabHome = new Panel { BackColor = Color.White };
            _cardScroll = new CardScrollHost { Dock = DockStyle.Fill, BackColor = Color.FromArgb(242, 245, 249) };
            _cardsPanel = _cardScroll.Content;
            tabHome.Controls.Add(_cardScroll);

            // Tab 2: 设备管理与日志（支持重命名、改账号密码/IP、查看状态与日志）
            var tabManage = new Panel { BackColor = Color.White };
            var manageBar = new Panel { Dock = DockStyle.Top, Height = 44, BackColor = Color.FromArgb(248, 250, 252) };
            var btnRename = new Button { Text = "✏ 重命名选中设备", Location = new Point(10, 7), Size = new Size(145, 30), BackColor = Color.FromArgb(23, 105, 210), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            var btnEditCred = new Button { Text = "🔑 修改账号/密码/IP", Location = new Point(165, 7), Size = new Size(165, 30), BackColor = Color.FromArgb(70, 88, 110), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            var btnBatchCred = new Button { Text = "📦 批量填统一密码", Location = new Point(340, 7), Size = new Size(155, 30), BackColor = Color.FromArgb(24, 134, 75), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            btnRename.Click += (s, e) => RenameSelectedDevice();
            btnEditCred.Click += (s, e) => EditSelectedDeviceFull();
            btnBatchCred.Click += (s, e) => BatchSetCredentials();
            var import = new Button { Text = "导入 iVMS CSV", Location = new Point(505, 7), Size = new Size(135, 30),
                FlatStyle = FlatStyle.Flat, Font = new Font("Microsoft YaHei UI", 9F, FontStyle.Bold) };
            import.Click += (_, _) => ImportIvmsCsvDialog();
            manageBar.Controls.AddRange(new Control[] { btnRename, btnEditCred, btnBatchCred, import });

            var split = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Horizontal, SplitterDistance = 260 };
            _dgvManage = new DataGridView
            {
                Dock = DockStyle.Fill,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                AllowUserToAddRows = false,
                BackgroundColor = Color.White
            };
            _dgvManage.Columns.Add("Name", "名称");
            _dgvManage.Columns.Add("Type", "类型");
            _dgvManage.Columns.Add("Ip", "IP:端口");
            _dgvManage.Columns.Add("User", "用户名");
            _dgvManage.Columns.Add("State", "状态");
            _dgvManage.Columns.Add("Serial", "序列号");
            _dgvManage.Columns.Add("Err", "最近错误");
            _dgvManage.CellDoubleClick += (s, e) => RenameSelectedDevice();
            split.Panel1.Controls.Add(_dgvManage);

            _txtLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, ReadOnly = true, Font = new Font("Consolas", 9F), BackColor = Color.FromArgb(20, 24, 30), ForeColor = Color.FromArgb(220, 230, 240) };
            split.Panel2.Controls.Add(_txtLog);

            tabManage.Controls.Add(split);
            tabManage.Controls.Add(manageBar);
            split.BringToFront();

            // Tab 3: 系统设置
            var tabCfg = new Panel { BackColor = Color.White };
            BuildSettingsTab(tabCfg);

            _tabs.SetPages(new[] { tabHome, tabManage, tabCfg });
            var navigation = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(10, 4, 0, 4), WrapContents = false };
            var navButtons = new List<Button>();
            foreach (var (title, index) in new[] { ("首页控制台", 0), ("设备管理与日志", 1), ("系统设置", 2) })
            {
                var button = new Button { Text = title, Size = new Size(135, 32), FlatStyle = FlatStyle.Flat,
                    UseVisualStyleBackColor = false, Margin = new Padding(2) };
                button.FlatAppearance.BorderSize = 0;
                button.Click += (_, _) => _tabs.SelectedIndex = index;
                navButtons.Add(button);
                navigation.Controls.Add(button);
            }
            void RefreshNavigation()
            {
                for (int i = 0; i < navButtons.Count; i++)
                {
                    bool selected = _tabs.SelectedIndex == i;
                    navButtons[i].BackColor = selected ? Color.FromArgb(23, 105, 210) : ThemeStyles.Dark ? Color.FromArgb(52, 65, 82) : Color.FromArgb(226, 234, 244);
                    navButtons[i].ForeColor = selected || ThemeStyles.Dark ? Color.White : Color.FromArgb(30, 45, 65);
                }
                navigation.BackColor = ThemeStyles.Dark ? Color.FromArgb(26, 33, 45) : Color.FromArgb(242, 245, 249);
            }
            _tabs.SelectedIndexChanged += (_, _) => RefreshNavigation();
            _themeNavigation = RefreshNavigation;
            // Explicit rows keep the content below both toolbars regardless of Z-order.
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                Margin = Padding.Empty, Padding = Padding.Empty, BackColor = BackColor
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            foreach (Control child in new Control[] { topBar, navigation, _tabs })
            {
                child.Dock = DockStyle.Fill;
                child.Margin = Padding.Empty;
            }
            layout.Controls.Add(topBar, 0, 0);
            layout.Controls.Add(navigation, 0, 1);
            layout.Controls.Add(_tabs, 0, 2);
            Controls.Add(layout);
            // Dock the idle banner first, then fill the remaining client area.
            Controls.SetChildIndex(layout, 0);
            RefreshNavigation();

            RebuildCards();
            RefreshDeviceGrid();
        }

        private void BuildSettingsTab(Panel page)
        {
            var chkAuto = new CheckBox { Text = "开机自启动", Location = new Point(28, 28), Size = new Size(200, 28), Checked = IsAutoStartEnabled() };
            var keepStream = new CheckBox { Text = "持续接收门禁视频，窗口可见时显示", Location = new Point(370, 28), Size = new Size(350, 28), Checked = _cfg.KeepAccessStream };
            keepStream.CheckedChanged += (_, _) =>
            {
                _cfg.KeepAccessStream = keepStream.Checked;
                try { File.WriteAllText(Path.Combine(_rootDir, "stream-settings.json"), JsonSerializer.Serialize(_cfg.KeepAccessStream)); }
                catch (IOException ex) { MessageBox.Show(ex.Message); }
            };
            page.Controls.Add(keepStream);
            chkAuto.CheckedChanged += (s, e) => SetAutoStart(chkAuto.Checked);

            page.Controls.Add(chkAuto);
            page.Controls.Add(new Label { Text = "重连间隔 (秒):", Location = new Point(28, 72), Size = new Size(120, 24) });
            var numRecon = new NumericUpDown { Location = new Point(155, 68), Size = new Size(100, 26), Minimum = 5, Maximum = 300, Value = _cfg.ReconnectIntervalSec };
            numRecon.ValueChanged += (s, e) => _cfg.ReconnectIntervalSec = (int)numRecon.Value;
            page.Controls.Add(numRecon);

            page.Controls.Add(new Label { Text = "无操作自动关闭/退回托盘 (秒):", Location = new Point(28, 114), Size = new Size(210, 24) });
            var numIdle = new NumericUpDown { Location = new Point(245, 110), Size = new Size(100, 26), Minimum = 15, Maximum = 600, Value = _cfg.IdleTimeoutSec };
            numIdle.ValueChanged += (s, e) => _cfg.IdleTimeoutSec = (int)numIdle.Value;
            page.Controls.Add(numIdle);

            page.Controls.Add(new Label { Text = "唤醒快捷键 (Ctrl+Alt + 字母):", Location = new Point(28, 156), Size = new Size(210, 24) });
            var cmbKey = new ComboBox { Location = new Point(245, 152), Size = new Size(100, 26), DropDownStyle = ComboBoxStyle.DropDownList };
            for (char c = 'A'; c <= 'Z'; c++) cmbKey.Items.Add(c.ToString());
            cmbKey.SelectedItem = "D";
            cmbKey.SelectedIndexChanged += (s, e) =>
            {
                if (cmbKey.SelectedItem is string keyStr)
                {
                    _cfg.HotkeyKey = (uint)Enum.Parse<Keys>(keyStr);
                    RegisterConfiguredHotkey();
                }
            };
            page.Controls.Add(cmbKey);
            var saveSize = new Button { Text = "将当前窗口大小设为默认", Location = new Point(28, 270), Size = new Size(230, 34) };
            saveSize.Click += (_, _) =>
            {
                if (WindowState != FormWindowState.Normal) return;
                try
                {
                    File.WriteAllText(Path.Combine(_rootDir, "window-size.json"), JsonSerializer.Serialize(new[] { Width, Height }));
                    Log($"已保存默认窗口大小 {Width} × {Height}");
                }
                catch (IOException ex) { MessageBox.Show(ex.Message); }
                catch (UnauthorizedAccessException ex) { MessageBox.Show(ex.Message); }
            };
            page.Controls.Add(saveSize);

            var lblTip = new Label
            {
                Text = "说明：iVMS 导出的 CSV 通常不含账号密码，可在“设备管理与日志”中双击重命名或批量填写统一密码（修改后自动保存至 devices.json）。\n按下快捷键唤醒时自动加载门禁视频（默认静音）；录像机模式为 3 台 × 4 通道实时查看，无双向通话。",
                Location = new Point(28, 200),
                Size = new Size(760, 56),
                ForeColor = Color.FromArgb(80, 95, 115)
            };
            page.Controls.Add(lblTip);
        }

        private void RebuildCards()
        {
            StopAllVideos();
            _cardsPanel.Controls.Clear();
            _accessCards.Clear();
            _nvrCards.Clear();

            if (_currentMode == DeviceKind.AccessControl)
            {
                foreach (var d in _cfg.Devices.Where(x => x.Kind == DeviceKind.AccessControl))
                {
                    var card = new AccessCard(d);
                    card.ControlRequested += SendDoorControl;
                    card.ToggleVideoRequested += ToggleAccessVideo;
                    card.ToggleMuteRequested += ToggleAccessMute;
                    card.TalkRequested += OpenTalkWindow;
                    _accessCards.Add(card);
                    _cardsPanel.Controls.Add(card);
                    card.RefreshView();
                }
            }
            else
            {
                foreach (var d in _cfg.Devices.Where(x => x.Kind == DeviceKind.NVR))
                {
                    var card = new NvrMultiCard(d);
                    card.ToggleChannelVideoRequested += ToggleNvrChannelVideo;
                    card.StartAllChannelsRequested += StartAllNvrChannels;
                    card.StopAllChannelsRequested += StopNvrChannels;
                    _nvrCards.Add(card);
                    _cardsPanel.Controls.Add(card);
                    card.RefreshView();
                }
            }
            ThemeStyles.Apply(_cardsPanel, ThemeStyles.Dark);
            ResizeCards();
            StartVisibleVideos();
        }

        private void ResizeCards()
        {
            if (_cardsPanel == null || _cardsPanel.ClientSize.Width < 100) return;
            int available = Math.Max(1, _cardsPanel.ClientSize.Width - _cardsPanel.Padding.Horizontal - 4);
            _cardsPanel.SuspendLayout();
            try
            {
            foreach (Control card in _cardsPanel.Controls)
            {
                int baseWidth = card is NvrMultiCard ? 560 : 365;
                int baseHeight = card is NvrMultiCard ? 420 : 430;
                int preferredColumns = card is NvrMultiCard ? 2 : 3;
                int columns = Math.Max(1, Math.Min(preferredColumns, available / (card is NvrMultiCard ? 400 : 260)));
                float scale = (float)Math.Max(1, available - columns * 16) / columns / baseWidth;
                var bounds = card.Tag as Dictionary<Control, Rectangle>;
                if (bounds == null)
                {
                    bounds = card.Controls.Cast<Control>().ToDictionary(c => c, c => c.Bounds);
                    card.Tag = bounds;
                }
                card.Size = new Size((int)(baseWidth * scale), (int)(baseHeight * scale));
                foreach (var entry in bounds)
                {
                    var r = entry.Value;
                    entry.Key.Bounds = new Rectangle((int)(r.X * scale), (int)(r.Y * scale), (int)(r.Width * scale), (int)(r.Height * scale));
                }
            }
            }
            finally { _cardsPanel.ResumeLayout(true); _cardScroll.RefreshExtent(); }
        }

        private void StartVisibleVideos()
        {
            if (!_sdkInited || !Visible || _tabs == null || _tabs.SelectedIndex != 0) return;
            foreach (var card in _accessCards)
                if (card.Device.Connected && card.Device.RealHandle < 0)
                    StartAccessVideo(card.Device, card.VideoPanel.Handle);
            foreach (var card in _nvrCards) card.EnsureStreams();
        }

        private void MaintainAccessBuffers()
        {
            InitializeBufferCallback();
            foreach (var d in _cfg.Devices.Where(d => d.Kind == DeviceKind.AccessControl))
            {
                if (!_cfg.KeepAccessStream || !d.Connected)
                {
                    if (d.BackgroundStreamHandle >= 0)
                    {
                        HCNetSDK.NET_DVR_StopRealPlay(d.BackgroundStreamHandle);
                        _latestPackets.TryRemove(d.BackgroundStreamHandle, out _);
                        d.BackgroundStreamHandle = -1;
                    }
                    continue;
                }
                if (d.BackgroundStreamHandle >= 0) continue;
                var preview = new HCNetSDK.NET_DVR_PREVIEWINFO { lChannel = d.Channel, dwStreamType = 1,
                    hPlayWnd = IntPtr.Zero, byStreamID = new byte[32], byRes = new byte[212] };
                d.BackgroundStreamHandle = HCNetSDK.RealPlayWithCallback(d.UserId, ref preview, _bufferCallback!, IntPtr.Zero);
            }
        }

        private void SetupTray()
        {
            var menu = new ContextMenuStrip();
            menu.Items.Add("打开控制台", null, (s, e) => WakeUp(true));
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Exit (退出)", null, (s, e) => { _isExiting = true; Close(); });

            _tray = new NotifyIcon
            {
                Icon = SystemIcons.Shield,
                Text = "海康门禁控制台",
                ContextMenuStrip = menu,
                Visible = true
            };
            _tray.DoubleClick += (s, e) => WakeUp(true);
            Icon = _tray.Icon;
        }

        private void WakeUp(bool autoLoadVideos)
        {
            Show();
            WindowState = FormWindowState.Normal;
            Activate();
            ResetIdle();

            if (autoLoadVideos)
            {
                _currentMode = DeviceKind.AccessControl;
                UpdateModeButtons();
                RebuildCards();
                _tabs.SelectedIndex = 0;
                foreach (var card in _accessCards)
                {
                    if (card.Device.Connected && card.Device.RealHandle < 0)
                        StartAccessVideo(card.Device, card.VideoPanel.Handle);
                }
                Log("已通过快捷键唤醒并自动加载全部门禁视频（默认静音）。");
            }
        }

        private void UpdateModeButtons()
        {
            bool access = _currentMode == DeviceKind.AccessControl;
            _accessModeButton.BackColor = access ? Color.FromArgb(23, 105, 210) : Color.FromArgb(235, 240, 246);
            _accessModeButton.ForeColor = access ? Color.White : Color.FromArgb(30, 40, 55);
            _nvrModeButton.BackColor = access ? Color.FromArgb(235, 240, 246) : Color.FromArgb(23, 105, 210);
            _nvrModeButton.ForeColor = access ? Color.FromArgb(30, 40, 55) : Color.White;
        }

        private void ResetIdle()
        {
            _lastActiveAt = DateTime.Now;
            if (_idleBanner != null) _idleBanner.Visible = false;
        }

        private void InitSdk()
        {
            try
            {
                string[] candidates =
                {
                    _rootDir,
                    Path.Combine(_rootDir, "lib"),
                    Path.Combine(_rootDir, "sdk", "HCNetSDKV6.1.11.30_build20260805", "HCNetSDKV6.1.11.30_build20260805_Win64_ZH", "库文件"),
                };
                bool found = false;
                foreach (var dir in candidates)
                {
                    if (File.Exists(Path.Combine(dir, "HCNetSDK.dll")))
                    {
                        if (!HCNetSDK.SetDllDirectory(dir))
                            throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
                        _cfg.SdkLibPath = dir;
                        found = true;
                        break;
                    }
                }
                if (!found) throw new FileNotFoundException("程序目录中缺少 HCNetSDK.dll，请使用一键编译生成完整发布目录。");

                if (HCNetSDK.NET_DVR_Init())
                {
                    _sdkInited = true;
                    HCNetSDK.NET_DVR_SetConnectTime(2000, 1);
                    HCNetSDK.NET_DVR_SetReconnect((uint)(_cfg.ReconnectIntervalSec * 1000), true);
                    HCNetSDK.NET_DVR_SetAudioMode(2);
                    Log("HCNetSDK 初始化成功，库目录: " + _cfg.SdkLibPath);
                }
                else
                {
                    Log("HCNetSDK 初始化失败，错误码: " + HCNetSDK.NET_DVR_GetLastError());
                }
            }
            catch (Exception ex)
            {
                Log("加载 HCNetSDK 异常: " + ex.Message);
            }
        }

        private void LoadDevicesAndCredentials()
        {
            string defaultUser = "admin", defaultPass = "";
            string keyFile = Path.Combine(_rootDir, "key.txt");
            if (File.Exists(keyFile))
            {
                var lines = File.ReadAllLines(keyFile, Encoding.UTF8);
                if (lines.Length >= 1 && !string.IsNullOrWhiteSpace(lines[0])) defaultUser = lines[0].Trim();
                if (lines.Length >= 2) defaultPass = lines[1].Trim();
            }

            if (File.Exists(_devicesJsonPath))
            {
                try
                {
                    var loaded = JsonSerializer.Deserialize<List<DeviceInfo>>(File.ReadAllText(_devicesJsonPath, Encoding.UTF8));
                    if (loaded != null && loaded.Count > 0)
                    {
                        _cfg.Devices = loaded;
                        return;
                    }
                }
                catch { }
            }

            string autoCsv = Path.Combine(_rootDir, "ivms导出设备.csv");
            if (File.Exists(autoCsv))
            {
                ParseIvmsCsv(autoCsv, defaultUser, defaultPass);
                return;
            }

            // 默认 3 台 4 通道录像机 + 3 台门禁
            _cfg.Devices.Add(new DeviceInfo { Name = "318录像机", Ip = "10.11.1.10", Port = 8000, Username = defaultUser, Password = defaultPass, ChannelCount = 4, Kind = DeviceKind.NVR });
            _cfg.Devices.Add(new DeviceInfo { Name = "316录像机", Ip = "10.11.1.101", Port = 8000, Username = defaultUser, Password = defaultPass, ChannelCount = 4, Kind = DeviceKind.NVR });
            _cfg.Devices.Add(new DeviceInfo { Name = "314录像机", Ip = "10.11.1.210", Port = 8000, Username = defaultUser, Password = defaultPass, ChannelCount = 4, Kind = DeviceKind.NVR });
            _cfg.Devices.Add(new DeviceInfo { Name = "316门禁", Ip = "10.11.1.136", Port = 8000, Username = defaultUser, Password = defaultPass, Kind = DeviceKind.AccessControl });
            _cfg.Devices.Add(new DeviceInfo { Name = "318门禁", Ip = "10.11.1.161", Port = 8000, Username = defaultUser, Password = defaultPass, Kind = DeviceKind.AccessControl });
            _cfg.Devices.Add(new DeviceInfo { Name = "314门禁", Ip = "10.11.1.137", Port = 8000, Username = defaultUser, Password = defaultPass, Kind = DeviceKind.AccessControl });
        }

        private void ImportIvmsCsvDialog()
        {
            using var dlg = new OpenFileDialog { Filter = "iVMS 导出 CSV (*.csv)|*.csv|所有文件 (*.*)|*.*" };
            if (dlg.ShowDialog() != DialogResult.OK) return;

            string defaultUser = "admin", defaultPass = "";
            string keyFile = Path.Combine(_rootDir, "key.txt");
            if (File.Exists(keyFile))
            {
                var lines = File.ReadAllLines(keyFile, Encoding.UTF8);
                if (lines.Length >= 1 && !string.IsNullOrWhiteSpace(lines[0])) defaultUser = lines[0].Trim();
                if (lines.Length >= 2) defaultPass = lines[1].Trim();
            }

            int added = ParseIvmsCsv(dlg.FileName, defaultUser, defaultPass);
            SaveDevicesJson();
            RebuildCards();
            RefreshDeviceGrid();
            Log($"已从 {Path.GetFileName(dlg.FileName)} 导入/更新 {added} 台设备。");
        }

        private int ParseIvmsCsv(string filePath, string defaultUser, string defaultPass)
        {
            string rawText = ReadCsvText(filePath);
            var lines = rawText.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries);
            int count = 0;

            for (int i = 0; i < lines.Length; i++)
            {
                var cols = SplitCsvLine(lines[i]);
                if (cols.Count < 4) continue;
                if (i == 0 && cols[0].Contains("设备类型")) continue;

                string typeStr = cols[0].Trim();
                string name = cols[1].Trim();
                string ip = cols[2].Trim();
                int port = int.TryParse(cols[3].Trim(), out int p) ? p : 8000;
                string serial = cols.Count > 4 ? cols[4].Trim() : "";
                string user = cols.Count > 5 && !string.IsNullOrWhiteSpace(cols[5]) ? cols[5].Trim() : defaultUser;
                string pass = cols.Count > 6 && !string.IsNullOrWhiteSpace(cols[6]) ? cols[6].Trim() : defaultPass;

                if (string.IsNullOrEmpty(ip)) continue;

                DeviceKind kind = typeStr.Contains("门禁") ? DeviceKind.AccessControl : DeviceKind.NVR;
                var existing = _cfg.Devices.FirstOrDefault(d => d.Ip == ip);
                if (existing != null)
                {
                    existing.Name = string.IsNullOrEmpty(name) ? existing.Name : name;
                    existing.Port = port;
                    existing.SerialNumber = string.IsNullOrEmpty(serial) ? existing.SerialNumber : serial;
                    existing.Kind = kind;
                    if (!string.IsNullOrWhiteSpace(user)) existing.Username = user;
                    if (!string.IsNullOrWhiteSpace(pass)) existing.Password = pass;
                }
                else
                {
                    _cfg.Devices.Add(new DeviceInfo
                    {
                        Name = string.IsNullOrEmpty(name) ? ip : name,
                        Ip = ip,
                        Port = port,
                        SerialNumber = serial,
                        Username = user,
                        Password = pass,
                        ChannelCount = kind == DeviceKind.NVR ? 4 : 1,
                        Kind = kind
                    });
                }
                count++;
            }
            return count;
        }

        private static string ReadCsvText(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            try
            {
                var utf8 = new UTF8Encoding(false, true);
                return utf8.GetString(bytes);
            }
            catch
            {
                return Encoding.GetEncoding("GB18030").GetString(bytes);
            }
        }

        private static List<string> SplitCsvLine(string line)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool inQuotes = false;
            foreach (char c in line)
            {
                if (c == '"') { inQuotes = !inQuotes; continue; }
                if (c == ',' && !inQuotes) { list.Add(sb.ToString()); sb.Clear(); continue; }
                sb.Append(c);
            }
            list.Add(sb.ToString());
            return list;
        }

        private void SaveDevicesJson()
        {
            try
            {
                var opts = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(_devicesJsonPath, JsonSerializer.Serialize(_cfg.Devices, opts), Encoding.UTF8);
            }
            catch { }
        }

        private DeviceInfo? GetSelectedDevice()
        {
            if (_dgvManage.CurrentRow == null) return null;
            int idx = _dgvManage.CurrentRow.Index;
            if (idx < 0 || idx >= _cfg.Devices.Count) return null;
            return _cfg.Devices[idx];
        }

        private void RenameSelectedDevice()
        {
            var d = GetSelectedDevice();
            if (d == null) return;

            string? newName = PromptText("重命名设备", $"请输入【{d.Ip}】的新名称：", d.Name);
            if (string.IsNullOrWhiteSpace(newName)) return;

            d.Name = newName.Trim();
            SaveDevicesJson();
            RebuildCards();
            RefreshDeviceGrid();
            Log($"已重命名设备 {d.Ip} -> {d.Name}");
        }

        private void EditSelectedDeviceFull()
        {
            var d = GetSelectedDevice();
            if (d == null) return;

            using var dlg = new Form { Text = $"编辑设备 - {d.Name}", Size = new Size(380, 260), StartPosition = FormStartPosition.CenterParent };
            var txtName = new TextBox { Text = d.Name, Location = new Point(110, 18), Size = new Size(230, 25) };
            var txtIp = new TextBox { Text = d.Ip, Location = new Point(110, 54), Size = new Size(230, 25) };
            var txtUser = new TextBox { Text = d.Username, Location = new Point(110, 90), Size = new Size(230, 25) };
            var txtPass = new TextBox { Text = d.Password, Location = new Point(110, 126), Size = new Size(230, 25), UseSystemPasswordChar = true };
            var btnOk = new Button { Text = "保存并重连", Location = new Point(235, 172), Size = new Size(105, 34), DialogResult = DialogResult.OK };

            dlg.Controls.AddRange(new Control[]
            {
                new Label { Text = "名称:", Location = new Point(20, 22), Size = new Size(80, 20) }, txtName,
                new Label { Text = "IP地址:", Location = new Point(20, 58), Size = new Size(80, 20) }, txtIp,
                new Label { Text = "用户名:", Location = new Point(20, 94), Size = new Size(80, 20) }, txtUser,
                new Label { Text = "密码:", Location = new Point(20, 130), Size = new Size(80, 20) }, txtPass,
                btnOk
            });

            if (dlg.ShowDialog(this) == DialogResult.OK)
            {
                d.Name = txtName.Text.Trim();
                d.Ip = txtIp.Text.Trim();
                d.Username = txtUser.Text.Trim();
                d.Password = txtPass.Text;
                LogoutDevice(d);
                d.LastConnectAttempt = DateTime.MinValue;
                SaveDevicesJson();
                RebuildCards();
                RefreshDeviceGrid();
                Log($"已更新设备 {d.Name} ({d.Ip}) 认证信息并触发重连。");
            }
        }

        private void BatchSetCredentials()
        {
            string? pass = PromptText("批量填写统一密码", "请输入所有设备共用的登录密码（用户名保持不变）：", "");
            if (pass == null) return;

            foreach (var d in _cfg.Devices)
            {
                d.Password = pass;
                LogoutDevice(d);
                d.LastConnectAttempt = DateTime.MinValue;
            }
            SaveDevicesJson();
            RefreshDeviceGrid();
            Log("已为全部设备批量更新密码并触发重连。");
        }

        private static string? PromptText(string title, string label, string defaultVal)
        {
            using var f = new Form { Text = title, Size = new Size(380, 170), StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog };
            var lbl = new Label { Text = label, Location = new Point(16, 16), Size = new Size(335, 24) };
            var tb = new TextBox { Text = defaultVal, Location = new Point(16, 46), Size = new Size(335, 26) };
            var ok = new Button { Text = "确定", Location = new Point(266, 86), Size = new Size(85, 32), DialogResult = DialogResult.OK };
            f.Controls.AddRange(new Control[] { lbl, tb, ok });
            f.AcceptButton = ok;
            return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
        }

        private void UiTimer_Tick(object? sender, EventArgs e)
        {
            SampleNetworkRate();
            if (_sdkInited && (_cfg.KeepAccessStream || _cfg.Devices.Any(d => d.BackgroundStreamHandle >= 0))) MaintainAccessBuffers();
            if (_sdkInited && System.Threading.Interlocked.Exchange(ref _reachabilityPolling, 1) == 0)
            {
                var devices = _cfg.Devices.Where(d => d.Connected).ToArray();
                Task.Run(async () =>
                {
                    try
                    {
                        await Task.WhenAll(devices.Select(async d =>
                        {
                            try
                            {
                                using var client = new System.Net.Sockets.TcpClient();
                                using var timeout = new System.Threading.CancellationTokenSource(1500);
                                await client.ConnectAsync(d.Ip, d.Port, timeout.Token);
                            }
                            catch (Exception ex) when (ex is System.Net.Sockets.SocketException or OperationCanceledException)
                            {
                                d.Connected = false;
                                d.StatusValid = false;
                                d.LastError = "设备网络不可达";
                            }
                        }));
                    }
                    finally { System.Threading.Interlocked.Exchange(ref _reachabilityPolling, 0); }
                });
            }
            if (System.Threading.Interlocked.Exchange(ref _networkChanged, 0) != 0 && !_connecting)
            {
                foreach (var d in _cfg.Devices)
                {
                    d.Connected = false;
                    d.StatusValid = false;
                    d.LastConnectAttempt = DateTime.MinValue;
                }
                var devices = _cfg.Devices.ToArray();
                _connecting = true;
                Task.Run(() =>
                {
                    try
                    {
                        foreach (var d in devices)
                        {
                            if (d.RealHandle >= 0) { HCNetSDK.NET_DVR_StopRealPlay(d.RealHandle); d.RealHandle = -1; }
                            for (int i = 0; i < d.ChannelHandles.Length; i++)
                                if (d.ChannelHandles[i] >= 0) { HCNetSDK.NET_DVR_StopRealPlay(d.ChannelHandles[i]); d.ChannelHandles[i] = -1; }
                            if (d.UserId >= 0) HCNetSDK.NET_DVR_Logout(d.UserId);
                            d.UserId = -1;
                        }
                    }
                    finally { _connecting = false; }
                });
            }
            if (_sdkInited && !_connecting)
            {
                var due = _cfg.Devices.Where(d => !d.Connected && (DateTime.Now - d.LastConnectAttempt).TotalSeconds >= _cfg.ReconnectIntervalSec).ToList();
                if (due.Count > 0)
                {
                    _connecting = true;
                    Task.Run(() =>
                    {
                        foreach (var d in due)
                        {
                            d.LastConnectAttempt = DateTime.Now;
                            TryLogin(d);
                        }
                        _connecting = false;
                    });
                }
            }

            if (_sdkInited && Visible && System.Threading.Interlocked.Exchange(ref _statusPolling, 1) == 0)
            {
                var devices = _cfg.Devices.Where(x => x.Connected && x.Kind == DeviceKind.AccessControl).ToArray();
                Task.Run(() =>
                {
                    try { foreach (var d in devices) ReadDoorStatus(d); }
                    finally { System.Threading.Interlocked.Exchange(ref _statusPolling, 0); }
                });
            }

            foreach (var c in _accessCards) c.RefreshView();
            foreach (var c in _nvrCards) c.RefreshView();
            RefreshDeviceGrid();

            if (Visible)
            {
                double idle = (DateTime.Now - _lastActiveAt).TotalSeconds;
                double remain = _cfg.IdleTimeoutSec - idle;
                if (remain <= 0)
                {
                    StopAllVideos();
                    _idleBanner.Visible = false;
                    Hide();
                    Log("超过无操作时间，已停止所有视频流并退回系统托盘。");
                }
                else if (remain <= _cfg.WarningBeforeHideSec)
                {
                    _idleBanner.Visible = true;
                    _lblIdleWarn.Text = $"未操作，{(int)Math.Ceiling(remain)} 秒后即将关闭视频并退回托盘";
                }
            }
        }

        private void OnNetworkChanged(object? sender, EventArgs e) =>
            System.Threading.Interlocked.Exchange(ref _networkChanged, 1);

        private void SampleNetworkRate()
        {
            try
            {
                long rx = StreamTraffic.Received;
                var now = DateTime.UtcNow;
                double seconds = (now - _lastNetworkSample).TotalSeconds;
                _networkRate.Text = _lastRx < 0 || seconds <= 0 ? "视频流采样中" :
                    $"视频接收 ↓ {Math.Max(0, rx - _lastRx) * 8 / seconds / 1_000_000:F2} Mbps";
                _lastRx = rx; _lastNetworkSample = now;
            }
            catch { _networkRate.Text = "网络速率不可用"; }
        }

        private void TryLogin(DeviceInfo d)
        {
            try
            {
                var login = HCNetSDK.NET_DVR_USER_LOGIN_INFO.Create(d.Ip, d.Port, d.Username, d.Password);
                var info = new HCNetSDK.NET_DVR_DEVICEINFO_V40();
                int uid = HCNetSDK.NET_DVR_Login_V40(ref login, ref info);
                if (uid >= 0)
                {
                    d.UserId = uid;
                    d.DigitalStartChannel = info.struDeviceV30.byStartDChan;
                    if (d.DigitalStartChannel <= 0) d.DigitalStartChannel = 1;
                    d.Connected = true;
                    d.LastError = "";
                    string sn = Encoding.ASCII.GetString(info.struDeviceV30.sSerialNumber).TrimEnd('\0');
                    if (!string.IsNullOrEmpty(sn)) d.SerialNumber = sn;
                    BeginInvoke((Action)(() =>
                    {
                        Log($"[连接成功] {d.Name} ({d.Ip}:{d.Port})");
                        if (_tabs.SelectedIndex == 0)
                            StartVisibleVideos();
                    }));
                }
                else
                {
                    d.Connected = false;
                    d.LastError = "错误码 " + HCNetSDK.NET_DVR_GetLastError();
                }
            }
            catch (Exception ex)
            {
                d.Connected = false;
                d.LastError = ex.Message;
            }
        }

        private void LogoutDevice(DeviceInfo d)
        {
            StopDeviceVideos(d);
            if (_sdkInited && d.UserId >= 0)
            {
                HCNetSDK.NET_DVR_Logout(d.UserId);
                d.UserId = -1;
            }
            d.Connected = false;
            d.StatusValid = false;
        }

        private void ReadDoorStatus(DeviceInfo d)
        {
            try
            {
                int size = Marshal.SizeOf(typeof(HCNetSDK.NET_DVR_ACS_WORK_STATUS_V50));
                IntPtr ptr = Marshal.AllocHGlobal(size);
                try
                {
                    var st = new HCNetSDK.NET_DVR_ACS_WORK_STATUS_V50 { dwSize = (uint)size };
                    Marshal.StructureToPtr(st, ptr, false);
                    uint ret = 0;
                    if (HCNetSDK.NET_DVR_GetDVRConfig(d.UserId, HCNetSDK.NET_DVR_GET_ACS_WORK_STATUS_V50, -1, ptr, (uint)size, ref ret))
                    {
                        var outSt = Marshal.PtrToStructure<HCNetSDK.NET_DVR_ACS_WORK_STATUS_V50>(ptr);
                        d.LockStatus = outSt.byDoorLockStatus[0];
                        d.DoorStatus = outSt.byDoorStatus[0];
                        d.MagneticStatus = outSt.byMagneticStatus[0];
                        d.StatusValid = true;
                    }
                    else
                    {
                        d.StatusValid = false;
                        d.LastError = "状态读取失败 " + HCNetSDK.NET_DVR_GetLastError();
                    }
                }
                finally { Marshal.FreeHGlobal(ptr); }
            }
            catch { }
        }

        private void SendDoorControl(DeviceInfo d, uint cmd, string label)
        {
            ResetIdle();
            if (!d.Connected || d.UserId < 0)
            {
                MessageBox.Show($"{d.Name} 尚未连接！", "提示", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (HCNetSDK.NET_DVR_ControlGateway(d.UserId, 1, cmd))
                Log($"[门禁控制] {d.Name} 执行【{label}】成功");
            else
                Log($"[门禁控制失败] {d.Name} 【{label}】错误码: {HCNetSDK.NET_DVR_GetLastError()}");
        }

        private void ToggleAccessVideo(DeviceInfo d, IntPtr hwnd)
        {
            ResetIdle();
            if (d.RealHandle >= 0) StopAccessVideo(d);
            else StartAccessVideo(d, hwnd);
        }

        private void StartAccessVideo(DeviceInfo d, IntPtr hwnd)
        {
            if (!d.Connected || d.UserId < 0) return;
            SetVideoOverlayVisible(hwnd, false);
            var prev = new HCNetSDK.NET_DVR_PREVIEWINFO
            {
                lChannel = d.Channel,
                dwStreamType = 1,
                dwLinkMode = 0,
                hPlayWnd = hwnd,
                bBlocked = 0,
                byStreamID = new byte[32],
                byRes = new byte[212]
            };
            int h = StreamTraffic.Start(d.UserId, ref prev);
            if (h >= 0) { d.RealHandle = h; d.SoundOn = false; Log($"[视频开启] {d.Name} (默认静音)"); }
            else
            {
                uint error = HCNetSDK.NET_DVR_GetLastError();
                SetVideoOverlayVisible(hwnd, true);
                Log($"[视频失败] {d.Name} 错误码: {error}");
            }
        }

        private static void SetVideoOverlayVisible(IntPtr hwnd, bool visible)
        {
            var panel = Control.FromHandle(hwnd);
            if (panel == null) return;
            foreach (Control child in panel.Controls)
                if (child is Label) child.Visible = visible;
            panel.Invalidate();
        }

        private void StopAccessVideo(DeviceInfo d)
        {
            if (d.SoundOn && d.RealHandle >= 0) { HCNetSDK.NET_DVR_CloseSoundShare(d.RealHandle); d.SoundOn = false; }
            if (d.RealHandle >= 0) { HCNetSDK.NET_DVR_StopRealPlay(d.RealHandle); d.RealHandle = -1; }
            var card = _accessCards.FirstOrDefault(c => c.Device == d);
            if (card != null && card.VideoPanel.IsHandleCreated)
                SetVideoOverlayVisible(card.VideoPanel.Handle, true);
        }

        private void ToggleNvrChannelVideo(DeviceInfo d, int chIndex, IntPtr hwnd)
        {
            ResetIdle();
            if (!d.Connected || d.UserId < 0) return;
            if (d.ChannelHandles[chIndex] >= 0)
            {
                HCNetSDK.NET_DVR_StopRealPlay(d.ChannelHandles[chIndex]);
                d.ChannelHandles[chIndex] = -1;
                _nvrCards.FirstOrDefault(c => c.Device == d)?.RefreshVideoSurface(chIndex);
            }
            else
            {
                var prev = new HCNetSDK.NET_DVR_PREVIEWINFO
                {
                    lChannel = d.DigitalStartChannel + chIndex,
                    dwStreamType = 1, // 子码流多路更流畅
                    dwLinkMode = 0,
                    hPlayWnd = hwnd,
                    bBlocked = 0,
                    byStreamID = new byte[32],
                    byRes = new byte[212]
                };
                SetVideoOverlayVisible(hwnd, false);
                int h = StreamTraffic.Start(d.UserId, ref prev);
                d.ChannelHandles[chIndex] = h;
                _nvrCards.FirstOrDefault(c => c.Device == d)?.RefreshVideoSurface(chIndex);
                if (h < 0)
                {
                    uint error = HCNetSDK.NET_DVR_GetLastError();
                    SetVideoOverlayVisible(hwnd, true);
                    Log($"[NVR视频失败] {d.Name} CH{chIndex + 1} 错误码: {error}");
                }
            }
        }

        private void StartAllNvrChannels(DeviceInfo d, IntPtr[] hwnds)
        {
            ResetIdle();
            if (!d.Connected || d.UserId < 0) return;
            for (int i = 0; i < Math.Min(4, hwnds.Length); i++)
            {
                if (d.ChannelHandles[i] < 0)
                    ToggleNvrChannelVideo(d, i, hwnds[i]);
            }
            Log($"[NVR多路] {d.Name} 已请求开启 4 路实时画面。");
        }

        private void StopNvrChannels(DeviceInfo d)
        {
            for (int i = 0; i < d.ChannelHandles.Length; i++)
            {
                if (d.ChannelHandles[i] >= 0)
                {
                    HCNetSDK.NET_DVR_StopRealPlay(d.ChannelHandles[i]);
                    d.ChannelHandles[i] = -1;
                    _nvrCards.FirstOrDefault(c => c.Device == d)?.RefreshVideoSurface(i);
                }
            }
        }

        private void StopDeviceVideos(DeviceInfo d)
        {
            StopAccessVideo(d);
            StopNvrChannels(d);
        }

        private void StopAllVideos()
        {
            foreach (var d in _cfg.Devices) StopDeviceVideos(d);
        }

        private void ToggleAccessMute(DeviceInfo d)
        {
            ResetIdle();
            if (d.RealHandle < 0) return;
            if (d.SoundOn) { HCNetSDK.NET_DVR_CloseSoundShare(d.RealHandle); d.SoundOn = false; }
            else if (HCNetSDK.NET_DVR_OpenSoundShare(d.RealHandle)) { HCNetSDK.NET_DVR_Volume(d.RealHandle, 52000); d.SoundOn = true; }
        }

        private void OpenTalkWindow(DeviceInfo d)
        {
            ResetIdle();
            using var tf = new TalkForm(d, SendDoorControl);
            tf.ShowDialog(this);
        }

        private void RefreshDeviceGrid()
        {
            var devices = _cfg.Devices;
            if (_dgvManage.Rows.Count != devices.Count)
            {
                int selected = _dgvManage.CurrentRow?.Index ?? -1;
                _dgvManage.Rows.Clear();
                foreach (var d in devices)
                    _dgvManage.Rows.Add(d.Name, d.Kind == DeviceKind.AccessControl ? "门禁" : "录像机",
                        $"{d.Ip}:{d.Port}", d.Username, d.Connected ? "✓ 已连接" : "离线", d.SerialNumber, d.LastError);
                if (selected >= 0 && selected < _dgvManage.Rows.Count)
                    _dgvManage.CurrentCell = _dgvManage.Rows[selected].Cells[0];
                return;
            }

            // Update cells in place so selection, focus and scrolling remain intact.
            for (int i = 0; i < devices.Count; i++)
            {
                var d = devices[i];
                object?[] values = { d.Name, d.Kind == DeviceKind.AccessControl ? "门禁" : "录像机",
                    $"{d.Ip}:{d.Port}", d.Username, d.Connected ? "✓ 已连接" : "离线", d.SerialNumber, d.LastError };
                for (int j = 0; j < values.Length; j++)
                    if (!Equals(_dgvManage.Rows[i].Cells[j].Value, values[j]))
                        _dgvManage.Rows[i].Cells[j].Value = values[j];
            }
        }

        private void RegisterConfiguredHotkey()
        {
            try { UnregisterHotKey(Handle, HOTKEY_ID); RegisterHotKey(Handle, HOTKEY_ID, _cfg.HotkeyModifiers, _cfg.HotkeyKey); }
            catch { }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_HOTKEY && m.WParam.ToInt32() == HOTKEY_ID)
            {
                if (Visible && WindowState != FormWindowState.Minimized)
                    Close(); // Use the existing close-to-tray lifecycle.
                else
                    WakeUp(true);
            }
            base.WndProc(ref m);
        }

        private bool IsAutoStartEnabled()
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegRunKey, false);
            return key?.GetValue(AppRunName) != null;
        }

        private void SetAutoStart(bool enable)
        {
            using var key = Registry.CurrentUser.OpenSubKey(RegRunKey, true);
            if (enable) key?.SetValue(AppRunName, $"\"{Application.ExecutablePath}\"");
            else key?.DeleteValue(AppRunName, false);
            Log($"开机自启动已{(enable ? "开启" : "关闭")}");
        }

        private void Log(string msg)
        {
            string line = $"[{DateTime.Now:HH:mm:ss}] {msg}";
            if (_txtLog != null && !_txtLog.IsDisposed) _txtLog.AppendText(line + Environment.NewLine);
            try { File.AppendAllText(_logPath, line + Environment.NewLine, Encoding.UTF8); } catch { }
        }

        private void MainForm_FormClosing(object? sender, FormClosingEventArgs e)
        {
            if (!_isExiting)
            {
                e.Cancel = true;
                StopAllVideos();
                Hide();
                Log("窗口已关闭，停止所有视频流并最小化至系统托盘。");
                return;
            }

            UnregisterHotKey(Handle, HOTKEY_ID);
            StopAllVideos();
            if (_sdkInited)
            {
                foreach (var d in _cfg.Devices.Where(x => x.UserId >= 0)) HCNetSDK.NET_DVR_Logout(d.UserId);
                HCNetSDK.NET_DVR_Cleanup();
            }
            _tray.Visible = false;
        }
    }
    #endregion

    static class Program
    {
        private static void ClosePreviousInstances()
        {
            using var current = System.Diagnostics.Process.GetCurrentProcess();
            foreach (var process in System.Diagnostics.Process.GetProcessesByName("HikDoorGuard"))
            {
                using (process)
                {
                    if (process.Id == current.Id || process.SessionId != current.SessionId) continue;
                    try
                    {
                        process.CloseMainWindow();
                        if (!process.WaitForExit(2000))
                        {
                            process.Kill();
                            process.WaitForExit(2000);
                        }
                    }
                    catch (System.ComponentModel.Win32Exception) { }
                    catch (InvalidOperationException) { }
                }
            }
        }

        [STAThread]
        static void Main()
        {
            using var instanceMutex = new System.Threading.Mutex(
                true, @"Local\HikDoorGuard.SingleInstance", out bool firstInstance);
            if (!firstInstance) return;

            try
            {
                Application.SetCompatibleTextRenderingDefault(false);
                Application.Run(new MainForm());
            }
            catch (Exception ex)
            {
                string path = Path.Combine(AppContext.BaseDirectory, "startup-error.log");
                try { File.AppendAllText(path, $"[{DateTime.Now:O}] {ex}{Environment.NewLine}"); } catch { }
                MessageBox.Show($"程序启动失败。\n{ex.Message}\n日志位置：{path}", "HikDoorGuard", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                instanceMutex.ReleaseMutex();
            }
        }
    }
}
