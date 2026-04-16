using Device_Config_Tool.Config;
using Device_Config_Tool.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Configuration;
using System.Drawing.Printing;
using System.IO.Ports;
using System.Management;
using System.Security.Policy;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms.VisualStyles;
using Timer = System.Threading.Timer;

namespace Device_Config_Tool.Service
{
    /// <summary>
    /// This class is created for checking the active USB port to which a device is connected.
    /// Device and software communication will be established based on command.
    /// </summary>
    public class USB_communication
    {
        public delegate void TextChangedEventHandler(string newText);
        public event TextChangedEventHandler? TextChanged;
        public event EventHandler? ContentChanged;

        private ManagementEventWatcher? watcher;

        private Timer? serialPortWatcher;
        private static List<string> connectedPorts = new List<string>();
        public static List<string> existingPorts = new List<string>();
        public static SignalConfigurationModel signalConfiguration = new SignalConfigurationModel();
        public static SerialPort serialPort = new SerialPort();
        public static int count = 1;
        public static string? productId;
        public static string? VendorId { set; get; }

        public USB_communication()
        {
            StartUSBWatcher();
        }

        private void StartUSBWatcher()
        {
            string query = "SELECT * FROM Win32_DeviceChangeEvent WHERE EventType = 2 or EventType = 3";
            watcher = new ManagementEventWatcher(query);
            //serialPortWatcher = new Timer(CheckSerialPortChanges, null, 0, 5000); // Check every 5 seconds
            existingPorts.AddRange(SerialPort.GetPortNames());
            watcher.EventArrived += USBEventArrived;
            watcher.Start();
        }

        public static string? Status { get; private set; }

        //public void DetectUSBPort()
        //{
        //    existingPorts.Clear();
        //    foreach (var port in SerialPort.GetPortNames())
        //    {
        //        // Console.WriteLine(port);
        //        var device = GetDeviceFromPort(port);
        //        if (device != null && IsTargetDevice(device))
        //        {
        //            ConfigureSerialPort(port);
        //            Console.WriteLine("not sending");
        //            if (existingPorts.Count > 0)
        //            {
        //                break;
        //            }
        //        }
        //    }
        //    if (existingPorts.Count == 0)
        //    {
        //        var result = MessageBox.Show("Connect the device properly.");
        //    }
        //}

        public void DetectUSBPort()
        {
            while (true)
            {
                existingPorts.Clear();

                string openConPort = null;
                string fallbackPort = null;

                foreach (var port in SerialPort.GetPortNames())
                {
                    var device = GetDeviceFromPort(port);
                    string deviceName = GetDeviceName(port);

                    Console.WriteLine($"{port} -> {deviceName}");

                    if (device != null && IsTargetDevice(device))
                    {
                        if (fallbackPort == null)
                        {
                            fallbackPort = port;
                        }
                        if (!string.IsNullOrEmpty(deviceName) && deviceName.ToLower().Contains("open_con"))
                        {
                            openConPort = port;
                            break; 
                        }
                    }
                }

                string targetPort = openConPort ?? fallbackPort;

                if (targetPort != null)
                {
                    ConfigureSerialPort(targetPort);

                    Console.WriteLine(openConPort != null ? "Connected to OPEN_CON: " + targetPort : "Connected to Port: " + targetPort);

                    if (existingPorts.Count > 0)
                    {
                        break;
                    }
                }

                if (existingPorts.Count == 0)
                {
                    var result = MessageBox.Show("Connect the device properly.");
                }
            }
        }

        private async void ConfigureSerialPort(string port)
        {
            Console.WriteLine("Port is ready to open");
            serialPort.PortName = port;
            serialPort.BaudRate = 115200;
            serialPort.DataBits = 8;
            serialPort.StopBits = StopBits.One;
            serialPort.Parity = Parity.None;
            serialPort.DtrEnable = true;
            serialPort.RtsEnable = true;
            Console.WriteLine(port);
            //serialPort.WriteBufferSize = 1024
            int retryCount = 0;
            while (retryCount < 1000)
            {

                bool success = await SendCommand($"#ELPconfigtool;{count};getdevinfo;??$");
                Console.WriteLine("Device Reply :{0}", success);
                if (success)
                {
                    try
                    {
                        Thread.Sleep(700);
                        string data = serialPort.ReadExisting();
                        Console.WriteLine("Data :{0}", data);
                        if (data.Contains($"#20040000{count}$"))
                        {
                            count++;
                            Thread.Sleep(1000);
                            if (serialPort.IsOpen)
                            {
                                string data1 = serialPort.ReadExisting();
                                Console.WriteLine("Device config Data :{0}", data1);
                                if (!string.IsNullOrEmpty(data1))
                                {
                                    ProcessDeviceInfo(data1);
                                    existingPorts.Add(port);
                                    changeStatus();
                                    break;
                                }
                                else
                                {
                                    retryCount++;
                                }
                            }
                        }
                        else
                        {
                            retryCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        ShowError($"Error: {ex.Message}");
                        break;
                    }
                    finally
                    {
                        CloseSerialPort();
                    }
                }
                else
                {
                    CloseSerialPort();
                    MessageBox.Show("Wi-Fi is not connected");
                    break;
                }
            }
        }


        private async Task<bool> SendCommand(string? command)
        {
            try
            {
                if (!serialPort.IsOpen)
                {
                    serialPort.Open();
                }
                Console.WriteLine("Ready to send command");
                serialPort.Write(command);
                Console.WriteLine("Printing the command: {0}", command);
                return true;
            }
            catch (UnauthorizedAccessException ex)
            {
                // Port is in use or access denied
                MessageBox.Show($"Access to the port is denied: {ex.Message}", "Port Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (IOException ex)
            {
                // Device might be disconnected
                MessageBox.Show($"I/O error while sending command: {ex.Message}", "I/O Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (InvalidOperationException ex)
            {
                // Serial port is not ready
                MessageBox.Show($"Serial port operation error: {ex.Message}", "Port Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            catch (Exception ex)
            {
                // Catch-all for unexpected errors
                MessageBox.Show($"An unexpected error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
        }

        private ManagementObject GetDeviceFromPort(string port)
        {
            try
            {
                string query = $"SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%({port})%'";
                var searcher = new ManagementObjectSearcher(query);
                var results = searcher.Get();

                // Check if any results are returned
                if (results.Count > 0)
                {
                    foreach (ManagementObject obj in results)
                    {
                        return obj;
                    }
                }
            }
            catch (ManagementException mex)
            {
                ShowError($"WMI error occurred while retrieving device: {mex.Message}");
            }
            catch (Exception ex)
            {
                ShowError($"Unexpected error retrieving device from port: {ex.Message}");
            }
            return null;
        }

        public string GetDeviceName(string portName)
        {
            using (var searcher = new ManagementObjectSearcher(
                $"SELECT * FROM Win32_PnPEntity WHERE Name LIKE '%({portName})%'"))
            {
                foreach (ManagementObject device in searcher.Get())
                {
                    return device["Name"]?.ToString();
                }
            }
            return null;
        }


        private bool IsTargetDevice(ManagementObject device)
        {
            var hardwareIds = device.GetPropertyValue("HardwareID") as string[];
            if (hardwareIds != null)
            {
                VendorId = ConfigurationManager.AppSettings["VendorIds"];

                if (!string.IsNullOrEmpty(VendorId))
                {
                    var vendorIds = VendorId.Split(',').Select(id => id.Trim().ToUpper().Replace("0X", "")).ToList();

                    foreach (var id in hardwareIds)
                    {
                        foreach (var vendorId in vendorIds)
                        {
                            if (id.ToUpper().Contains($"USB\\VID_{vendorId}"))
                            {
                                var parts = id.Split('&');
                                if (parts.Length > 1)
                                {
                                    productId = parts[1];
                                }
                                return true;
                            }
                        }
                    }
                }
            }
            return false;
        }


        private Dictionary<string, string> signalData = new Dictionary<string, string>();

        private void ProcessDeviceInfo(string data)
        {
            try
            {
                // Clear old data
                signalData.Clear();

                // Extract all JSON objects from incoming data
                var jsonObjects = Regex.Matches(data, @"\{.*?\}")
                                       .Cast<Match>()
                                       .Select(m => m.Value)
                                       .ToList();

                if (jsonObjects.Count == 0)
                {
                    ShowError("No valid JSON found in device data.");
                    return;
                }

                // Use the last JSON object
                var latestJson = jsonObjects.Last();

                var deviceInfo = JsonConvert.DeserializeObject<GetSignalListModel>(latestJson);

                if (deviceInfo?.SignalDataList != null)
                {
                    signalData = deviceInfo.SignalDataList
                        .Where(item => !string.IsNullOrWhiteSpace(item) && item.Contains('>'))
                        .Select(item => item.Split('>', 2))
                        .ToDictionary(parts => parts[0], parts => parts[1]);

                    USB_communication.signalConfiguration = new SignalConfigurationModel
                    {
                        DevID = signalData.ContainsKey("DevID") ? signalData["DevID"] : string.Empty,
                        DevName = signalData.ContainsKey("DevName") ? signalData["DevName"] : string.Empty,
                        SerialNo = signalData.ContainsKey("SerialNo") ? signalData["SerialNo"] : string.Empty,
                        SwVer = signalData.ContainsKey("SwVer") ? signalData["SwVer"] : string.Empty,
                        HwVer = signalData.ContainsKey("HwVer") ? signalData["HwVer"] : string.Empty,
                        FlashDt = DateOnly.TryParse(signalData.ContainsKey("Flash_date") ? signalData["Flash_date"] : null, out var dt) ? dt : default,
                        DevicePartNo = signalData.ContainsKey("DevicePartNo") ? signalData["DevicePartNo"] : string.Empty,
                        CustomerName = signalData.ContainsKey("CustomerName") ? signalData["CustomerName"] : string.Empty,
                        TestIdType = signalData.ContainsKey("TestIdType") ? signalData["TestIdType"] : string.Empty,
                        TestId = signalData.ContainsKey("TestId") ? signalData["TestId"] : string.Empty,
                        SensorModel = signalData.ContainsKey("sensorModel") ? signalData["sensorModel"] : string.Empty,
                        CalibrationDate = signalData.ContainsKey("CalibrationDate") ? signalData["CalibrationDate"] : string.Empty,
                        Calibration = signalData.ContainsKey("CalibCheck") && (
                        signalData["CalibCheck"].Equals("Yes", StringComparison.OrdinalIgnoreCase) ||
                        signalData["CalibCheck"].Equals("true", StringComparison.OrdinalIgnoreCase) ||
                        signalData["CalibCheck"] == "1"),
                        ReportToPendrive = signalData.ContainsKey("reportPndrv") && (
                        signalData["reportPndrv"].Equals("Yes", StringComparison.OrdinalIgnoreCase) ||
                        signalData["reportPndrv"].Equals("true", StringComparison.OrdinalIgnoreCase) ||
                        signalData["reportPndrv"] == "1"),
                        ElpisServer = signalData.ContainsKey("ElpisServer") && signalData["ElpisServer"] == "Yes" ? "Yes" : "No",
                        ExtServer = signalData.ContainsKey("ExtServer") && signalData["ExtServer"] == "Yes" ? "Yes" : "No",
                        DevIP = signalData.ContainsKey("DevIP") ? signalData["DevIP"] : string.Empty,
                        DevPort = signalData.ContainsKey("DevPort") ? signalData["DevPort"] : string.Empty,
                        DevGateway = signalData.ContainsKey("DevGateway") ? signalData["DevGateway"] : string.Empty,
                        RTCTime = signalData.ContainsKey("RTCTime") ? signalData["RTCTime"] : string.Empty,
                        PostingTime = signalData.ContainsKey("PostingTime") ? signalData["PostingTime"] : string.Empty,
                        // GSM parameters
                        Protocol = signalData.ContainsKey("GSM_Protocol") ? signalData["GSM_Protocol"] : string.Empty,
                        ServerIP = signalData.ContainsKey("ServerIP") ? signalData["ServerIP"] : string.Empty,
                        ServerPort = signalData.ContainsKey("ServerPort") ? signalData["ServerPort"] : string.Empty,
                        WifiUsername = signalData.ContainsKey("WifiUsername") ? signalData["WifiUsername"] : string.Empty,
                        WifiPassword = signalData.ContainsKey("WifiPassword") ? signalData["WifiPassword"] : string.Empty,
                        Username = signalData.ContainsKey("Usrname") ? signalData["Usrname"] : string.Empty,
                        Password = signalData.ContainsKey("Passwd") ? signalData["Passwd"] : string.Empty,
                        ServerIpUrl = signalData.ContainsKey("ServerURL") ? signalData["ServerURL"] : string.Empty,
                        Port = signalData.ContainsKey("Port") ? signalData["Port"] : string.Empty,
                        TopicName = signalData.ContainsKey("Topicname") ? signalData["Topicname"] : string.Empty,
                        // Modbus parameters
                        ModbusProtocol = signalData.ContainsKey("ModbusProtocol") ? signalData["ModbusProtocol"] : string.Empty,
                        SlaveID = signalData.ContainsKey("SlaveId") ? signalData["SlaveId"] : string.Empty,
                        Parity = signalData.ContainsKey("Parity") ? signalData["Parity"] : string.Empty,
                        BaudRate = signalData.ContainsKey("BaudRate") ? signalData["BaudRate"] : string.Empty,
                        DataBit = signalData.ContainsKey("DataBits") ? signalData["DataBits"] : string.Empty,
                        StopBit = signalData.ContainsKey("StopBits") ? signalData["StopBits"] : string.Empty,
                        ModbusServerIP = signalData.ContainsKey("ModbusServerIP") ? signalData["ModbusServerIP"] : string.Empty,
                        ModbusPortNo = signalData.ContainsKey("ModbusPortNo") ? signalData["ModbusPortNo"] : string.Empty,
                        ChkMode = signalData.ContainsKey("Mode") ? int.Parse(signalData["Mode"]) : 0,
                        //channel selection
                        ChannelSelection = signalData.ContainsKey("ChannelSelection") ? signalData["ChannelSelection"] : string.Empty,
                        BuzzTime = signalData.ContainsKey("BuzzTime") ? signalData["BuzzTime"] : string.Empty,
                        ElapsedTime = signalData.ContainsKey("ElapsedTime") ? signalData["ElapsedTime"] : string.Empty,
                        NonBuzzStTime = signalData.ContainsKey("NonBuzzStTime") ? signalData["NonBuzzStTime"] : string.Empty,
                        NonBuzzEndTime = signalData.ContainsKey("NonBuzzEndTime") ? signalData["NonBuzzEndTime"] : string.Empty,
                        ContinousBuzz = signalData.ContainsKey("ContinousBuzz") ? signalData["ContinousBuzz"] : string.Empty,
                        BuzzTimeCold = signalData.ContainsKey("BuzzTimeCold") ? signalData["BuzzTimeCold"] : string.Empty,
                        ElapsedTimeCold = signalData.ContainsKey("ElapsedTimeCold") ? signalData["ElapsedTimeCold"] : string.Empty,
                        NonBuzzStCold = signalData.ContainsKey("NonBuzzStCold") ? signalData["NonBuzzStCold"] : string.Empty,
                        ContinousBuzzCold = signalData.ContainsKey("ContinousBuzzCold") ? signalData["ContinousBuzzCold"] : string.Empty,
                        CycleCount = signalData.ContainsKey("CycleCount") ? signalData["CycleCount"] : string.Empty,
                        ScanInterval = signalData.ContainsKey("ScanInterval") ? signalData["ScanInterval"] : string.Empty,
                        TestStandard = signalData.ContainsKey("TestStandard") ? signalData["TestStandard"] : string.Empty,
                        LogOption = signalData.ContainsKey("LogOption") ? signalData["LogOption"] : string.Empty,
                        MenuDriven = signalData.ContainsKey("MenuDriven") && (
                        signalData["MenuDriven"].Equals("Yes", StringComparison.OrdinalIgnoreCase) ||
                        signalData["MenuDriven"].Equals("true", StringComparison.OrdinalIgnoreCase) ||
                        signalData["MenuDriven"] == "1"),
                        SatcomPostTime = signalData.ContainsKey("SATCOM_PostTime") ? signalData["SATCOM_PostTime"] : string.Empty,
                        SatcomMinStr = signalData.ContainsKey("SATCOM_MinSigStrength") ? signalData["SATCOM_MinSigStrength"] : string.Empty,
                        FourGPost = signalData.ContainsKey("gsm_PostTime") ? signalData["gsm_PostTime"] : string.Empty,
                        FourGMinStr = signalData.ContainsKey("gsm_min_signal") ? signalData["gsm_min_signal"] : string.Empty,
                        SetOffSetValue = signalData.ContainsKey("Set_OffsetVal") ? signalData["Set_OffsetVal"] : string.Empty,
                        // VAS parameters
                        DeviceName = signalData.ContainsKey("Device_Name") ? signalData["Device_Name"] : string.Empty,
                        DeviceID = signalData.ContainsKey("Device_ID") ? signalData["Device_ID"] : string.Empty,
                        LocalIP = signalData.ContainsKey("Local_IP") ? signalData["Local_IP"] : string.Empty,
                        RemoteIP = signalData.ContainsKey("Remote_IP") ? signalData["Remote_IP"] : string.Empty,
                        LocalGateway = signalData.ContainsKey("Local_Gateway") ? signalData["Local_Gateway"] : string.Empty,
                        LocalNetmask = signalData.ContainsKey("Local_Netmask") ? signalData["Local_Netmask"] : string.Empty,
                        RemotePort = signalData.ContainsKey("Remote_Port") ? signalData["Remote_Port"] : string.Empty,
                        VasProtocol = signalData.ContainsKey("Vas_Protocol") ? signalData["Vas_Protocol"] : string.Empty,
                        Frequency = signalData.ContainsKey("Frequency") ? signalData["Frequency"] : string.Empty,
                        IntervalMSec = signalData.ContainsKey("Interval") ? signalData["Interval"] : string.Empty,
                        DurationMSec = signalData.ContainsKey("Duration") ? signalData["Duration"] : string.Empty,
                        Channels = signalData.ContainsKey("Channels") ? signalData["Channels"] : string.Empty,
                        AcqusitionTrigger = signalData.ContainsKey("AcqusitionTrigger") ? signalData["AcqusitionTrigger"]:string.Empty,
                        AcqusitionCant= signalData.ContainsKey("AcqusitionCount") ? signalData["AcqusitionCount"] :string.Empty,
                        // ADC parameters
                        SignalZero = signalData.ContainsKey("Signal_Zero") ? signalData["Signal_Zero"] : string.Empty,
                        SignalOne = signalData.ContainsKey("Signal_One") ? signalData["Signal_One"] : string.Empty,
                        SignalTwo = signalData.ContainsKey("Signal_Two") ? signalData["Signal_Two"] : string.Empty,
                        SignalThree = signalData.ContainsKey("Signal_Three") ? signalData["Signal_Three"] : string.Empty,
                        GainZero = signalData.ContainsKey("Gain_Zero") ? signalData["Gain_Zero"] : string.Empty,
                        GainOne = signalData.ContainsKey("Gain_One") ? signalData["Gain_One"] : string.Empty,
                        GainTwo = signalData.ContainsKey("Gain_Two") ? signalData["Gain_Two"] : string.Empty,
                        GainThree = signalData.ContainsKey("Gain_Three") ? signalData["Gain_Three"] : string.Empty,
                        GainMax = signalData.ContainsKey("Gain_Max") ? signalData["Gain_Max"] : string.Empty,
                        GainMin = signalData.ContainsKey("Gain_Min") ? signalData["Gain_Min"] : string.Empty,
                        OffsetZero = signalData.ContainsKey("Offset_Zero") ? signalData["Offset_Zero"] : string.Empty,
                        OffsetOne = signalData.ContainsKey("Offset_One") ? signalData["Offset_One"] : string.Empty,
                        OffsetTwo = signalData.ContainsKey("Offset_Two") ? signalData["Offset_Two"] : string.Empty,
                        OffsetThree = signalData.ContainsKey("Offset_Three") ? signalData["Offset_Three"] : string.Empty,
                        VoltageMax = signalData.ContainsKey("Voltage_Max") ? signalData["Voltage_Max"] : string.Empty,
                        VoltageMin = signalData.ContainsKey("Voltage_Min") ? signalData["Voltage_Min"] : string.Empty,
                        RmsCalculation = signalData.ContainsKey("Rms_Window") ? signalData["Rms_Window"] : string.Empty,
                        //modConfig
                        RS232_Enable = signalData.ContainsKey("RS232_enable") ? signalData["RS232_enable"] : string.Empty,
                        RS232_Name = signalData.ContainsKey("RS232_Name") ? signalData["RS232_Name"] : string.Empty,
                        RS232_BaudRate = signalData.ContainsKey("RS232_BaudRate") ? signalData["RS232_BaudRate"] : string.Empty,
                        RS232_Parity = signalData.ContainsKey("RS232_Parity") ? signalData["RS232_Parity"] : string.Empty,
                        RS232_DataBit = signalData.ContainsKey("RS232_DataBit") ? signalData["RS232_DataBit"] : string.Empty,
                        RS232_StopBit = signalData.ContainsKey("RS232_StopBit") ? signalData["RS232_StopBit"] : string.Empty,
                        RS485_Enable = signalData.ContainsKey("RS485_enable") ? signalData["RS485_enable"] : string.Empty,
                        RS485_Name = signalData.ContainsKey("RS485_Name") ? signalData["RS485_Name"] : string.Empty,
                        RS485_BaudRate = signalData.ContainsKey("RS485_BaudRate") ? signalData["RS485_BaudRate"] : string.Empty,
                        RS485_Parity = signalData.ContainsKey("RS485_Parity") ? signalData["RS485_Parity"] : string.Empty,
                        RS485_DataBit = signalData.ContainsKey("RS485_DataBit") ? signalData["RS485_DataBit"] : string.Empty,
                        RS485_StopBit = signalData.ContainsKey("RS485_StopBit") ? signalData["RS485_StopBit"] : string.Empty,
                        //SingalList
                        SignalLists = signalData.ContainsKey("Signals_list") ? signalData["Signals_list"] : string.Empty,
                        SignalList1 = signalData.ContainsKey("Signal_1") ? signalData["Signal_1"] : string.Empty,
                        SignalList2 = signalData.ContainsKey("Signal_2") ? signalData["Signal_2"] : string.Empty,
                        SignalList3 = signalData.ContainsKey("Signal_3") ? signalData["Signal_3"] : string.Empty,
                        SignalList4 = signalData.ContainsKey("Signal_4") ? signalData["Signal_4"] : string.Empty,
                        SignalList5 = signalData.ContainsKey("Signal_5") ? signalData["Signal_5"] : string.Empty,
                        SignalList6 = signalData.ContainsKey("Signal_6") ? signalData["Signal_6"] : string.Empty,
                        SignalList7 = signalData.ContainsKey("Signal_7") ? signalData["Signal_7"] : string.Empty,
                        SignalList8 = signalData.ContainsKey("Signal_8") ? signalData["Signal_8"] : string.Empty,
                        SignalList9 = signalData.ContainsKey("Signal_9") ? signalData["Signal_9"] : string.Empty,
                        SignalList10 = signalData.ContainsKey("Signal_10") ? signalData["Signal_10"] : string.Empty,

                    };
                }
                else
                {
                    ShowError("Received invalid device information.");
                }
            }
            catch (JsonSerializationException)
            {
                ShowError("Error deserializing device information.");
            }
        }

        
        #region old code
        //private void ProcessDeviceInfo(string data)
        //{
        //    try
        //    {
        //        var deviceInfo = JsonConvert.DeserializeObject<GetSignalListModel>(data);
        //        if (deviceInfo?.SignalDataList != null)
        //        {
        //            var signalData = deviceInfo.SignalDataList.SelectMany(item => item.Split(">")).ToList();
        //            signalConfiguration = new SignalConfigurationModel
        //            {
        //                DevID = signalData.ElementAtOrDefault(1) ?? string.Empty, // Use empty string if null
        //                DevName = signalData.ElementAtOrDefault(3) ?? string.Empty,
        //                SerialNo = signalData.ElementAtOrDefault(5) ?? string.Empty,
        //                SwVer = signalData.ElementAtOrDefault(7) ?? string.Empty,
        //                HwVer = signalData.ElementAtOrDefault(9) ?? string.Empty,
        //                FlashDt = DateOnly.TryParse(signalData.ElementAtOrDefault(11), out var dt) ? dt : default,
        //                DevIP = signalData.ElementAtOrDefault(13) ?? string.Empty,
        //                DevPort = signalData.ElementAtOrDefault(15) ?? string.Empty,
        //                DevGatewy = signalData.ElementAtOrDefault(17) ?? string.Empty,
        //                WifiSSID = signalData.ElementAtOrDefault(19) ?? string.Empty,
        //                WifiPswd = signalData.ElementAtOrDefault(21) ?? string.Empty,
        //                ServerIP = signalData.ElementAtOrDefault(23) ?? string.Empty,
        //                ServerPort = signalData.ElementAtOrDefault(25) ?? string.Empty,
        //                BuzzTime = signalData.ElementAtOrDefault(27) ?? string.Empty,
        //                ElapsedTime = signalData.ElementAtOrDefault(29) ?? string.Empty,
        //                NonBuzzStTime = signalData.ElementAtOrDefault(31) ?? string.Empty,
        //                NonBuzzEndTime = signalData.ElementAtOrDefault(33) ?? string.Empty,
        //                RTCTime = signalData.ElementAtOrDefault(35) ?? string.Empty

        //            };
        //        }
        //        else
        //        {
        //            ShowError("Received invalid device information.");
        //        }
        //    }
        //    catch (JsonSerializationException)
        //    {
        //        ShowError("Error deserializing device information.");
        //    }
        //}
        #endregion
        //private void CheckSerialPortChanges(object state)
        //{
        //    var currentPorts = SerialPort.GetPortNames().ToList();
        //    var newPort = currentPorts.Except(existingPorts).FirstOrDefault();

        //    var device = GetDeviceFromPort(newPort);
        //    if (device != null && IsTargetDevice(device))
        //    {
        //        HandleDeviceDetection(newPort);
        //    }
        //    else if (existingPorts.Any(port => !currentPorts.Contains(port)))
        //    {
        //        signalConfiguration = new SignalConfigurationModel();
        //        existingPorts.Clear();
        //        ChangeText("Disconnected");
        //        changeStatus();
        //        MessageBox.Show("Device is Disconnected");
        //        USBUtility.CloseSerialPort(serialPort);
        //        ResetCount(); // Reset count on disconnect
        //    }
        //}

        private void USBEventArrived(object sender, EventArrivedEventArgs e)
        {
            // Get the current list of ports
            string[] currentPorts = SerialPort.GetPortNames();

            // Loop through the old ports and see if any are missing
            foreach (string oldPort in existingPorts)
            {
                bool? stillExists = currentPorts.Contains(oldPort);

                if (stillExists != null)
                {
                    // Reset configuration
                    signalConfiguration = new SignalConfigurationModel();
                    existingPorts.Clear();

                    // Update status
                    ChangeText("Disconnected");
                    Status = "Disconnected";

                    // Close the port immediately
                    if (serialPort.IsOpen)
                    {
                        serialPort.Close();
                    }
                    MessageBox.Show("Device is Disconnected");
                    ResetCount(); // Reset count on disconnect
                    break;
                }
            }
        }

        private bool IsProlificDevice(ManagementObject device)
        {
            var hardwareIds = device.GetPropertyValue("HardwareID") as string[];

            return hardwareIds != null;
        }


        private void HandleDeviceDetection(string port)
        {
            ConfigureSerialPort(port);
        }

        private void ShowError(string? message)
        {
            MessageBox.Show(message, "Information", MessageBoxButtons.OK);
        }

        private void CloseSerialPort()
        {
            if (serialPort.IsOpen)
            {
                serialPort.Close();
            }
        }

        public void ChangeText(string newText)
        {
            TextChanged?.Invoke(newText);
        }

        public void changeStatus()
        {
            Status = signalConfiguration.DevID != null && signalConfiguration.DevIP != null ? "Connected" : "Disconnected";
            ChangeText(Status);
        }

        /// <summary>
        /// Resets the command count when user logs out or disconnects the device
        /// </summary>
        public static void ResetCount()
        {
            count = 1;
        }
    }
}