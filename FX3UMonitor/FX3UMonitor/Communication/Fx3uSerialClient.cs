using System;
using System.IO.Ports;
using System.Text;
using System.Threading;

namespace FX3UMonitor.Communication
{
    /// <summary>
    /// 三菱 PLC FX3U 序列埠通訊類別 (RS-232/RS-422 Programming Port Protocol)
    /// 通訊參數固定為: 9600 bps, 7 Data Bits, Even Parity, 1 Stop Bit
    /// </summary>
    public class Fx3uSerialClient : IDisposable
    {
        public const byte Stx = 0x02;
        public const byte Etx = 0x03;
        public const byte Ack = 0x06;
        public const byte Nak = 0x15;

        public const ushort AddressX0ToX17 = 0x0080;
        public const ushort AddressY0ToY17 = 0x00A0;
        public const ushort BaseBitAddressY = 0x0500;
        public const int PointCount = 16;

        private readonly SerialPort _serialPort;
        private readonly object _syncRoot = new object();
        private bool _disposed;

        /// <summary>
        /// 當送出或接收封包時觸發，參數為 (方向 "TX"/"RX", 原始位元組陣列)
        /// </summary>
        public event Action<string, byte[]> PacketLogged;

        public Fx3uSerialClient()
        {
            _serialPort = new SerialPort
            {
                BaudRate = 9600,
                DataBits = 7,
                Parity = Parity.Even,
                StopBits = StopBits.One,
                Handshake = Handshake.None,
                ReadTimeout = 1000,
                WriteTimeout = 1000
            };
        }

        public bool IsConnected
        {
            get { return _serialPort.IsOpen; }
        }

        public string PortName
        {
            get { return _serialPort.PortName; }
        }

        public int BaudRate
        {
            get { return _serialPort.BaudRate; }
        }

        public int DataBits
        {
            get { return _serialPort.DataBits; }
        }

        public Parity Parity
        {
            get { return _serialPort.Parity; }
        }

        public StopBits StopBits
        {
            get { return _serialPort.StopBits; }
        }

        public static string[] GetAvailablePorts()
        {
            return SerialPort.GetPortNames();
        }

        public void Connect(string portName)
        {
            if (string.IsNullOrWhiteSpace(portName))
            {
                throw new ArgumentException("請指定有效的 COM Port 名稱。", "portName");
            }

            lock (_syncRoot)
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }

                _serialPort.PortName = portName.Trim();
                _serialPort.BaudRate = 9600;
                _serialPort.DataBits = 7;
                _serialPort.Parity = Parity.Even;
                _serialPort.StopBits = StopBits.One;
                _serialPort.Open();
                _serialPort.DiscardInBuffer();
                _serialPort.DiscardOutBuffer();
            }
        }

        public void Disconnect()
        {
            lock (_syncRoot)
            {
                if (_serialPort.IsOpen)
                {
                    _serialPort.Close();
                }
            }
        }

        /// <summary>
        /// 讀取 Y0~Y7, Y10~Y17 狀態 (共 16 點)
        /// </summary>
        public bool[] ReadY0ToY17()
        {
            byte[] command = BuildReadCommand(AddressY0ToY17, 2);
            byte[] response = SendAndReceiveFrame(command, 8);
            return ParseReadResponse(response, true);
        }

        /// <summary>
        /// 讀取 X0~X7, X10~X17 狀態 (共 16 點)
        /// </summary>
        public bool[] ReadX0ToX17()
        {
            byte[] command = BuildReadCommand(AddressX0ToX17, 2);
            byte[] response = SendAndReceiveFrame(command, 8);
            return ParseReadResponse(response, true);
        }

        /// <summary>
        /// 強制設定指定 Y 接點 ON 或 OFF
        /// </summary>
        /// <param name="yIndex">0~7 對應 Y0~Y7，8~15 對應 Y10~Y17</param>
        /// <param name="turnOn">true 為強制 ON，false 為強制 OFF</param>
        public bool ForceY(int yIndex, bool turnOn)
        {
            byte[] command = BuildForceYCommand(yIndex, turnOn);
            byte ackByte = SendAndReceiveAck(command);
            if (ackByte == Ack)
            {
                return true;
            }
            if (ackByte == Nak)
            {
                throw new InvalidOperationException(
                    string.Format("PLC 回傳 NAK (0x15)，強制 {0} {1} 失敗。",
                        FormatPointName("Y", yIndex), turnOn ? "ON" : "OFF"));
            }

            throw new InvalidOperationException(
                string.Format("PLC 回傳非預期回應: 0x{0:X2}", ackByte));
        }

        /// <summary>
        /// 依據目前讀取到的 Y 狀態切換：目前 OFF 則送 ON，目前 ON 則送 OFF
        /// </summary>
        public bool ToggleY(int yIndex, bool currentIsOn)
        {
            bool targetState = !currentIsOn;
            return ForceY(yIndex, targetState);
        }

        private byte[] SendAndReceiveFrame(byte[] command, int expectedLength)
        {
            lock (_syncRoot)
            {
                EnsureConnected();
                _serialPort.DiscardInBuffer();
                _serialPort.Write(command, 0, command.Length);
                LogPacket("TX", command);

                byte[] buffer = new byte[expectedLength];
                int received = 0;
                DateTime deadline = DateTime.UtcNow.AddMilliseconds(_serialPort.ReadTimeout);

                while (received < expectedLength)
                {
                    if (DateTime.UtcNow > deadline)
                    {
                        throw new TimeoutException(
                            string.Format("讀取 PLC 回應逾時 (已接收 {0}/{1} bytes)。", received, expectedLength));
                    }

                    int available = _serialPort.BytesToRead;
                    if (available > 0)
                    {
                        int toRead = Math.Min(available, expectedLength - received);
                        int count = _serialPort.Read(buffer, received, toRead);
                        if (received == 0 && count > 0 && buffer[0] == Nak)
                        {
                            byte[] nakFrame = new byte[] { Nak };
                            LogPacket("RX", nakFrame);
                            throw new InvalidOperationException("PLC 回傳 NAK (0x15)。");
                        }
                        received += count;
                    }
                    else
                    {
                        Thread.Sleep(5);
                    }
                }

                LogPacket("RX", buffer);
                return buffer;
            }
        }

        private byte SendAndReceiveAck(byte[] command)
        {
            lock (_syncRoot)
            {
                EnsureConnected();
                _serialPort.DiscardInBuffer();
                _serialPort.Write(command, 0, command.Length);
                LogPacket("TX", command);

                DateTime deadline = DateTime.UtcNow.AddMilliseconds(_serialPort.ReadTimeout);
                while (DateTime.UtcNow <= deadline)
                {
                    if (_serialPort.BytesToRead > 0)
                    {
                        int b = _serialPort.ReadByte();
                        if (b >= 0)
                        {
                            byte result = (byte)b;
                            LogPacket("RX", new byte[] { result });
                            return result;
                        }
                    }
                    Thread.Sleep(5);
                }

                throw new TimeoutException("等待 PLC ACK/NAK 回應逾時。");
            }
        }

        private void EnsureConnected()
        {
            if (!_serialPort.IsOpen)
            {
                throw new InvalidOperationException("Serial Port 尚未連線。");
            }
        }

        private void LogPacket(string direction, byte[] data)
        {
            Action<string, byte[]> handler = PacketLogged;
            if (handler != null)
            {
                byte[] copy = new byte[data.Length];
                Buffer.BlockCopy(data, 0, copy, 0, data.Length);
                handler(direction, copy);
            }
        }

        /// <summary>
        /// 建立讀取指令封包 (CMD = '0')
        /// 範例:
        /// - 讀取 Y0~Y17 (0x00A0, 2 bytes): 02 30 30 30 41 30 30 32 03 36 36
        /// - 讀取 X0~X17 (0x0080, 2 bytes): 02 30 30 30 38 30 30 32 03 35 44
        /// </summary>
        public static byte[] BuildReadCommand(ushort startAddress, byte byteCount)
        {
            string payload = string.Format("0{0:X4}{1:X2}", startAddress, byteCount);
            return WrapWithStxEtxAndChecksum(payload);
        }

        /// <summary>
        /// 建立強制 Y0~Y17 ON/OFF 指令封包 (ON = '7', OFF = '8')
        /// 位址採小端序 4 位十六進位 ASCII，Y0=0005, Y1=0105, ..., Y10=0805, ..., Y17=0F05
        /// </summary>
        public static byte[] BuildForceYCommand(int yIndex, bool turnOn)
        {
            if (yIndex < 0 || yIndex >= PointCount)
            {
                throw new ArgumentOutOfRangeException("yIndex", "Y 點位索引必須介於 0 到 15 之間。");
            }

            ushort bitAddress = (ushort)(BaseBitAddressY + yIndex);
            byte lowByte = (byte)(bitAddress & 0xFF);
            byte highByte = (byte)((bitAddress >> 8) & 0xFF);
            char cmdChar = turnOn ? '7' : '8';
            string payload = string.Format("{0}{1:X2}{2:X2}", cmdChar, lowByte, highByte);
            return WrapWithStxEtxAndChecksum(payload);
        }

        /// <summary>
        /// 解析讀取回傳封包 (8 bytes: STX + 4 ASCII Hex + ETX + 2 ASCII Checksum)
        /// </summary>
        public static bool[] ParseReadResponse(byte[] response, bool validateChecksum)
        {
            if (response == null)
            {
                throw new ArgumentNullException("response");
            }
            if (response.Length != 8)
            {
                throw new FormatException(
                    string.Format("回傳封包長度錯誤，預期 8 bytes，實際 {0} bytes。", response.Length));
            }
            if (response[0] != Stx || response[5] != Etx)
            {
                throw new FormatException("回傳封包 STX/ETX 格式不正確。");
            }

            if (validateChecksum)
            {
                byte[] expectedChecksum = CalculateChecksumBytes(response, 1, 5);
                if (response[6] != expectedChecksum[0] || response[7] != expectedChecksum[1])
                {
                    throw new FormatException(
                        string.Format("回傳封包 Checksum 驗證失敗，預期 {0}{1}，實際 {2}{3}。",
                            (char)expectedChecksum[0], (char)expectedChecksum[1],
                            (char)response[6], (char)response[7]));
                }
            }

            int nibbleHighLowByte = ParseHexNibble(response[1]); // bit 4~7 (Y4~Y7 / X4~X7)
            int nibbleLowLowByte = ParseHexNibble(response[2]);  // bit 0~3 (Y0~Y3 / X0~X3)
            int nibbleHighHighByte = ParseHexNibble(response[3]); // bit 12~15 (Y14~Y17 / X14~X17)
            int nibbleLowHighByte = ParseHexNibble(response[4]);  // bit 8~11 (Y10~Y13 / X10~X13)

            bool[] states = new bool[PointCount];
            for (int bit = 0; bit < 4; bit++)
            {
                states[bit] = (nibbleLowLowByte & (1 << bit)) != 0;       // 0~3: Y0~Y3 / X0~X3
                states[bit + 4] = (nibbleHighLowByte & (1 << bit)) != 0; // 4~7: Y4~Y7 / X4~X7
                states[bit + 8] = (nibbleLowHighByte & (1 << bit)) != 0; // 8~11: Y10~Y13 / X10~X13
                states[bit + 12] = (nibbleHighHighByte & (1 << bit)) != 0; // 12~15: Y14~Y17 / X14~X17
            }

            return states;
        }

        private static byte[] WrapWithStxEtxAndChecksum(string asciiPayload)
        {
            byte[] payloadBytes = Encoding.ASCII.GetBytes(asciiPayload);
            byte[] frame = new byte[1 + payloadBytes.Length + 1 + 2];
            frame[0] = Stx;
            Buffer.BlockCopy(payloadBytes, 0, frame, 1, payloadBytes.Length);
            int etxIndex = 1 + payloadBytes.Length;
            frame[etxIndex] = Etx;

            byte[] checksum = CalculateChecksumBytes(frame, 1, etxIndex);
            frame[etxIndex + 1] = checksum[0];
            frame[etxIndex + 2] = checksum[1];
            return frame;
        }

        public static byte[] CalculateChecksumBytes(byte[] frame, int startIndex, int endIndexInclusive)
        {
            int sum = 0;
            for (int i = startIndex; i <= endIndexInclusive; i++)
            {
                sum += frame[i];
            }

            byte lowByte = (byte)(sum & 0xFF);
            string hex = lowByte.ToString("X2");
            return Encoding.ASCII.GetBytes(hex);
        }

        private static int ParseHexNibble(byte asciiByte)
        {
            char c = (char)asciiByte;
            if (c >= '0' && c <= '9')
            {
                return c - '0';
            }
            if (c >= 'A' && c <= 'F')
            {
                return c - 'A' + 10;
            }
            if (c >= 'a' && c <= 'f')
            {
                return c - 'a' + 10;
            }
            throw new FormatException(string.Format("無效的 ASCII Hex 字元: 0x{0:X2}", asciiByte));
        }

        /// <summary>
        /// 將索引 0~15 轉換為三菱八進位點位名稱 (0~7 -> 0~7, 8~15 -> 10~17)
        /// </summary>
        public static string FormatPointName(string prefix, int index)
        {
            if (index < 0 || index >= PointCount)
            {
                throw new ArgumentOutOfRangeException("index", "點位索引必須介於 0 到 15 之間。");
            }

            int octalValue = (index < 8) ? index : (10 + (index - 8));
            return prefix + octalValue.ToString();
        }

        public static string BytesToHex(byte[] data)
        {
            if (data == null || data.Length == 0)
            {
                return string.Empty;
            }

            StringBuilder sb = new StringBuilder(data.Length * 3);
            for (int i = 0; i < data.Length; i++)
            {
                if (i > 0)
                {
                    sb.Append(' ');
                }
                sb.AppendFormat("{0:X2}", data[i]);
            }
            return sb.ToString();
        }

        public void Dispose()
        {
            if (!_disposed)
            {
                Disconnect();
                _serialPort.Dispose();
                _disposed = true;
            }
        }
    }
}
