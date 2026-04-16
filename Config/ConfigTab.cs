using System.Configuration;
using System.Diagnostics.Metrics;
using System.IO.Ports;
using System.Management;
using System.Net.Mail;
using System.Security.Permissions;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using Device_Config_Tool.Config;
using Device_Config_Tool.Login;
using Device_Config_Tool.Models;
using Device_Config_Tool.Service;
using LibUsbDotNet.Info;
using Newtonsoft.Json;

namespace Device_Config_Tool
{
    public partial class ConfigTab : Form
    {
        private readonly DeviceConfigControl deviceConfig;
        private readonly DeviceInfocontrol deviceInfo;
        private readonly NetworkConfigControl networkConfig;
        private readonly ModbusConfig modbusConfig;
        private readonly ElapsedTime elapsedTime;
        private readonly ADC? adcTest;
        private readonly VasConfig vasConfig;
        private readonly ModConfig modConfig;
        private readonly LoggingConsole loggingConsole;
        private readonly Userlogs getUserlogs;
        private readonly USB_communication usb;
        public readonly ApplicationConfig appConfig;
        private readonly SignalControl signalControl;
        private readonly SerialPort? serialPort;
        private readonly logo logo;

        public static string? ProductId { get; private set; }

        public ConfigTab()
        {
            InitializeComponent();
            deviceConfig = new DeviceConfigControl();
            deviceInfo = new DeviceInfocontrol();
            networkConfig = new NetworkConfigControl();
            elapsedTime = new ElapsedTime();
            modbusConfig = new ModbusConfig();
            appConfig = new ApplicationConfig();
            loggingConsole = new LoggingConsole();
            vasConfig = new VasConfig();
            modConfig = new ModConfig();
            signalControl = new SignalControl();

            getUserlogs = new Userlogs();
            usb = new USB_communication();
            logo = new logo();
            usb.TextChanged += OnTextChanged;

            splitContainer2.Panel1.Controls.Add(loggingConsole);
            loggingConsole.Dock = DockStyle.Fill;
            loggingConsole.Hide();
        }

        private void ConfigTab_Load(object sender, EventArgs e)
        {
            Form? firstForm = Application.OpenForms.OfType<config_Tool_Login>().FirstOrDefault();
            firstForm?.Dispose();
            usb.DetectUSBPort();
            condition();
            image();
        }

        public void condition()
        {
            try
            {
                if (USB_communication.signalConfiguration == null)
                {
                    return;
                }
                var config = USB_communication.signalConfiguration;

               bool isDeviceReady = (config.DevID != null && !string.IsNullOrEmpty(config.DevName)) || (config.DeviceID != null && !string.IsNullOrEmpty(config.DeviceName));
                  
                UpdateButtonVisibility(btn_Update, isDeviceReady);
                linkvisibility(Link_AboutMore, isDeviceReady);
                UpdateButtonVisibility(btn_ModbusConfig, isDeviceReady);
                UpdateButtonVisibility(btn_GSMConfig, isDeviceReady);
                UpdateButtonVisibility(btn_AppConfig, isDeviceReady);
                UpdateButtonVisibility(btn_ElapsedConfig, isDeviceReady);
                //UpdateButtonVisibility(btn_ADCTest, isDeviceReady);
                UpdateButtonVisibility(btn_VasConfig, isDeviceReady);
                UpdateButtonVisibility(btn_ModConfig, isDeviceReady);
                UpdateButtonVisibility(btn_SignalConfig, isDeviceReady);
                UpdateButtonVisibility(btn_Logging, config.DevID != null);

                deviceConfig?.DeviceConfig();
                deviceInfo?.DeviceInfo();
                modbusConfig?.ModbusInfo();
                networkConfig?.GsmInfo();
                elapsedTime?.LoadElapsedInfo();
                //adcTest?.AdcInfo();
                modConfig?.LoadConfigToUI();
                vasConfig?.VasInfo();
                signalControl?.SignalInfo();
                appConfig?.ApplicationInfo();

                if (btn_DeviceInfo.InvokeRequired)
                {
                    btn_DeviceInfo.Invoke(new MethodInvoker(() =>
                    {
                        btn_DeviceInfo.PerformClick();
                    }));
                }
                else
                {
                    btn_DeviceInfo.PerformClick();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Condition Error: " + ex.Message);
            }
        }

        public void image()
        {
            if (!string.IsNullOrEmpty(USB_communication.signalConfiguration.DevID))
            {
                try
                {
                    string relativePath = "";
                    string absolutePath = Path.Combine(Application.StartupPath, relativePath);

                    ProductId = ConfigurationManager.AppSettings["ProductIds"];

                    if (!string.IsNullOrEmpty(ProductId))
                    {
                        var productIds = ProductId.Split(',').Select(id => id.Trim().ToUpper()).ToList();

                        string? currentProductId = USB_communication.productId?.Replace("PID_", "").ToUpper();

                        if (productIds.Contains(currentProductId) && File.Exists(absolutePath))
                        {
                            splitContainer3.Panel1.BackgroundImage = Image.FromFile(absolutePath);
                            splitContainer3.Panel1.BackgroundImageLayout = ImageLayout.Zoom;
                        }
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show($"Image loading failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
        }

        private void UpdateButtonVisibility(Button button, bool isVisible)
        {
            if (button.InvokeRequired)
            {
                button.BeginInvoke(new Action(() => button.Visible = isVisible));
            }
            else
            {
                button.Visible = isVisible;
            }
        }

        private void linkvisibility(LinkLabel linkLabel, bool isVisible)
        {
            if (linkLabel.InvokeRequired)
            {
                linkLabel.BeginInvoke(new Action(() => linkLabel.Visible = isVisible));
            }
            else
            {
                linkLabel.Visible = isVisible;
            }
        }

        private void ConfigTab_FormClosing(object sender, FormClosingEventArgs e)
        {
            Application.Exit();
        }

        private void Btn_DeviceConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, deviceConfig);
        private void btn_DeviceInfo_Click(object sender, EventArgs e) => HandleButtonClick(sender, deviceInfo);
        private void btn_GSMConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, networkConfig);
        private void btn_ModbusConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, modbusConfig);
        private void btn_Elapsed_Click(object sender, EventArgs e) => HandleButtonClick(sender, elapsedTime);
        private void btn_App_Click(object sender, EventArgs e) => HandleButtonClick(sender, appConfig);
        private void btn_Vas_Click(object sender, EventArgs e) => HandleButtonClick(sender, vasConfig);
        private void btn_SignalConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, signalControl);
        private void btn_ModConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, modConfig);


        private void HandleButtonClick(object sender, Control control)
        {
            ShowControl(control);
            SetButtonColor(sender as Button);
        }

        private void ShowControl(Control control)
        {
            if (control == null)
            {
                return;
            }
            try
            {
                deviceConfig?.Hide();
                deviceInfo?.Hide();
                networkConfig?.Hide();
                modbusConfig?.Hide();
                elapsedTime?.Hide();
                appConfig?.Hide();
                vasConfig?.Hide();
                modConfig?.Hide();
                signalControl?.Hide();
                loggingConsole?.Hide();

                if (!splitContainer2.Panel1.Controls.Contains(control))
                {
                    splitContainer2.Panel1.Controls.Add(control);
                }

                control.Dock = DockStyle.Fill;
                control.Show();
                control.BringToFront();
            }
            catch (Exception ex)
            {
                MessageBox.Show("UI Error: " + ex.Message);
            }
        }

        private void SetButtonColor(Button? clickedButton)
        {
            // Reset all button colors to default and set clicked button color to pale yellow
            foreach (var button in new[] { btn_DeviceInfo, Btn_DeviceConfig, btn_GSMConfig, btn_ModbusConfig,btn_ElapsedConfig, btn_AppConfig,btn_VasConfig, btn_Logging, btn_Update, btn_ModConfig ,btn_SignalConfig})
            {
                button.BackColor = (button == clickedButton) ? Color.LemonChiffon : SystemColors.Control;
            }
        }

        private void panel1_MouseDown(object sender, MouseEventArgs e)
        {
            if (getUserlogs.Visible)
            {
                getUserlogs.Visible = false;
            }
            else
            {
                getUserlogs.TopLevel = false;
                panel3.Controls.Add(getUserlogs);
                getUserlogs.Dock = DockStyle.Right;
                getUserlogs.Visible = true;
            }
        }

        private void OnTextChanged(string newText)
        {
            if (lbl_status.InvokeRequired)
            {
                lbl_status.Invoke(new Action<string>(OnTextChanged), newText);
                return;
            }

            lbl_status.Text = newText;
            if (newText == "Connected")
            {
                lbl_status.ForeColor = Color.FromArgb(0, 255, 0);
                condition();
                MessageBox.Show("Device is Connected");
            }
            else if (newText == "Disconnected")
            {
                lbl_status.ForeColor = Color.Red;
            }
        }

        private void linkLabel1_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            try
            {
                ProductId = ConfigurationManager.AppSettings["ProductIds"];

                if (!string.IsNullOrEmpty(ProductId))
                {
                    var productIds = ProductId.Split(',').Select(id => id.Trim().ToUpper()).ToList();

                    string? currentProductId = USB_communication.productId?.Replace("PID_", "").ToUpper();

                    if (productIds.Contains(currentProductId))
                    {
                        string chromePath = @"C:\Program Files\Google\Chrome\Application\chrome.exe";
                        string quillBotUrl = "";

                        System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = chromePath,
                            Arguments = $"--new-tab {quillBotUrl}",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"An error occurred: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void Btn_Update_Click(object sender, EventArgs e)
         {

            SetButtonColor(sender as Button);

            try
            {
                var config = USB_communication.signalConfiguration;

                if (config == null)
                {
                    USBUtility.ShowError("No device configuration found.");
                    return;
                }

                // Open port only if not already open
                if (!USB_communication.serialPort.IsOpen)
                {
                    USB_communication.serialPort.Open();
                }

                USBUtility.SendCommand(USB_communication.serialPort, $"#ELPconfigtool;{USB_communication.count};savdevinfo;EV3$");
                Console.WriteLine($"Command Sent: #ELPconfigtool;{USB_communication.count};savdevinfo;EV3$");

                Thread.Sleep(100);

                string initialResponse = USBUtility.ReadResponse(USB_communication.serialPort);
                Console.WriteLine($"Initial Response: {initialResponse}");
                
                if (initialResponse.Contains($"#20040000{USB_communication.count}$"))
                {

                    List<string> signalConfig = new List<string>();

                    // Basic Device Info
                    signalConfig.Add($"DevID>{config.DevID}");
                    signalConfig.Add($"DevName>{config.DevName}");
                    signalConfig.Add($"SerialNo>{config.SerialNo}");
                    signalConfig.Add($"SwVer>{config.SwVer}");
                    signalConfig.Add($"HwVer>{config.HwVer}");
                    signalConfig.Add($"FlashDt>{config.FlashDt}");

                    string[] groupDevices = { "EG4090_2427_001", "mDaq2_1", "EV5", "mDaq2_2" };

                    if (groupDevices.Contains(config.DevID))
                    {
                        signalConfig.Add($"DevIP>{config.DevIP}");
                        signalConfig.Add($"DevPort>{config.DevPort}");
                        signalConfig.Add($"RTCTime>{config.RTCTime}");
                    }

                    string[] gatewayRestrictedDevices = { "ELP_SEL_004", "ET3300" };

                    if (gatewayRestrictedDevices.Contains(config.DevID))
                    {
                        signalConfig.Add($"DevIP>{config.DevIP}");
                        signalConfig.Add($"DevPort>{config.DevPort}");
                        signalConfig.Add($"DevGateway>{config.DevGateway}");
                        signalConfig.Add($"RTCTime>{config.RTCTime}");
                        signalConfig.Add($"ElpisServer>{config.ElpisServer}");
                        signalConfig.Add($"ExtServer>{config.ExtServer}");
                        signalConfig.Add($"MenuDriven>{config.MenuDriven}");

                    }
                    string[] mDaqDevice = { "EG6270_2435_001" };

                    if (mDaqDevice.Contains(config.DevID))
                    {
                        signalConfig.Add($"DevIP>{config.DevIP}");
                        signalConfig.Add($"DevPort>{config.DevPort}");
                        signalConfig.Add($"DevGatewy>{config.DevGateway}");
                        signalConfig.Add($"RTCTime>{config.RTCTime}");
                        signalConfig.Add($"PostingTime>{config.PostingTime}");
                    }

                    if (config.DevID == "mDaq2_1")
                    {
                        signalConfig.Add($"DevicePartNo>{config.DevicePartNo}");
                        signalConfig.Add($"CustomerName>{config.CustomerName}");
                        signalConfig.Add($"TestIdType>{config.TestIdType}");
                        signalConfig.Add($"TestId>{config.TestId}");
                        signalConfig.Add($"sensorModel>{config.SensorModel}");
                        signalConfig.Add($"CalibrationDate>{config.CalibrationDate}");
                        signalConfig.Add($"CalibCheck>{config.Calibration}");
                        signalConfig.Add($"reportPndrv>{config.ReportToPendrive}");
                        signalConfig.Add($"CycleCount>{config.CycleCount}");
                        signalConfig.Add($"ScanInterval>{config.ScanInterval}");
                        signalConfig.Add($"TestStandard>{config.TestStandard}");
                        signalConfig.Add($"LogOption>{config.LogOption}");
                        signalConfig.Add($"MenuDriven>{config.MenuDriven}");
                    }

                    // network Protocol
                    string? netProtocol = config.Protocol;
                    signalConfig.Add($"GSM_Protocol>{netProtocol}");

                    if (!string.IsNullOrWhiteSpace(netProtocol))
                    {
                        switch (netProtocol)
                        {
                            case "TCP":
                                signalConfig.Add($"ServerIP>{config.ServerIP}");
                                signalConfig.Add($"ServerPort>{config.ServerPort}");
                                break;

                            case "MQTT":
                                signalConfig.Add($"Usrname>{config.Username}");
                                signalConfig.Add($"Passwd>{config.Password}");
                                signalConfig.Add($"ServerURL>{config.ServerIpUrl}");
                                signalConfig.Add($"Port>{config.Port}");
                                signalConfig.Add($"Topicname>{config.TopicName}");
                                break;

                            case "TCP/MQTT":
                                signalConfig.Add($"ServerIP>{config.ServerIP}");
                                signalConfig.Add($"ServerPort>{config.ServerPort}");
                                signalConfig.Add($"Usrname>{config.Username}");
                                signalConfig.Add($"Passwd>{config.Password}");
                                signalConfig.Add($"ServerURL>{config.ServerIpUrl}");
                                signalConfig.Add($"Port>{config.Port}");
                                signalConfig.Add($"Topicname>{config.TopicName}");
                                break;

                            case "Wifi":
                                signalConfig.Add($"WifiUsername>{config.WifiUsername}");
                                signalConfig.Add($"WifiPassword>{config.WifiPassword}");
                                break;

                            case "TCP/WIFI/4G":
                                signalConfig.Add($"ServerIP>{config.ServerIP}");
                                signalConfig.Add($"ServerPort>{config.ServerPort}");
                                signalConfig.Add($"WifiUsername>{config.WifiUsername}");
                                signalConfig.Add($"WifiPassword>{config.WifiPassword}");
                                signalConfig.Add($"SATCOM_PostTime>{config.SatcomPostTime}");
                                signalConfig.Add($"SATCOM_MinSigStrength>{config.SatcomMinStr}");
                                signalConfig.Add($"gsm_PostTime>{config.FourGPost}");
                                signalConfig.Add($"gsm_min_signal>{config.FourGMinStr}");
                                signalConfig.Add($"Set_OffsetVal>{config.SetOffSetValue}");
                                break;

                            case "TCP/Wifi":
                                signalConfig.Add($"ServerIP>{config.ServerIP}");
                                signalConfig.Add($"ServerPort>{config.ServerPort}");
                                signalConfig.Add($"WifiUsername>{config.WifiUsername}");
                                signalConfig.Add($"WifiPassword>{config.WifiPassword}");
                                break;

                            case "TCP/4G":
                                signalConfig.Add($"ServerIP>{config.ServerIP}");
                                signalConfig.Add($"ServerPort>{config.ServerPort}");
                                signalConfig.Add($"gsm_PostTime>{config.FourGPost}");
                                signalConfig.Add($"gsm_min_signal>{config.FourGMinStr}");
                                break;

                            default:
                                break;
                        }
                    }

                    string[] modbus = { "EG6270_2435_001", "EV3" };

                    if (modbus.Contains(config.DevID)) 
                    { 
                        //Modbus
                        string? modbusProtocol = config.ModbusProtocol;
                        signalConfig.Add($"ModbusProtocol>{modbusProtocol}");

                        if (!string.IsNullOrWhiteSpace(modbusProtocol))
                        {
                            switch (modbusProtocol)
                            {
                                case "RTU/TCP":
                                    signalConfig.Add($"SlaveId>{config.SlaveID}");
                                    signalConfig.Add($"Parity>{config.Parity}");
                                    signalConfig.Add($"BaudRate>{config.BaudRate}");
                                    signalConfig.Add($"DataBits>{config.DataBit}");
                                    signalConfig.Add($"StopBits>{config.StopBit}");
                                    signalConfig.Add($"Mode>{config.ChkMode}");
                                    signalConfig.Add($"ModbusDeviceIP>{config.ModbusServerIP}");
                                    signalConfig.Add($"ModbusPortNo>{config.ModbusPortNo}");
                                    break;

                                case "RTU":
                                    signalConfig.Add($"SlaveId>{config.SlaveID}");
                                    signalConfig.Add($"Parity>{config.Parity}");
                                    signalConfig.Add($"BaudRate>{config.BaudRate}");
                                    signalConfig.Add($"DataBits>{config.DataBit}");
                                    signalConfig.Add($"StopBits>{config.StopBit}");
                                    signalConfig.Add($"Mode>{config.ChkMode}");
                                    break;

                                case "TCP":
                                    signalConfig.Add($"ModbusDeviceIP>{config.ModbusServerIP}");
                                    signalConfig.Add($"ModbusPortNo>{config.ModbusPortNo}");
                                    break;
                            }
                        }
                    }

                    if (config.DevID == "EV3")
                    {
                        string? channelSelection = config.ChannelSelection;
                        signalConfig.Add($"ChannelSelection>{channelSelection}");

                        if (!string.IsNullOrWhiteSpace(channelSelection))
                        {
                            switch (channelSelection)
                            {
                                case "CH1/CH2":
                                    signalConfig.Add($"BuzzTime>{config.BuzzTime}");
                                    signalConfig.Add($"ElapsedTime>{config.ElapsedTime}");
                                    signalConfig.Add($"NonBuzzStTime>{config.NonBuzzStTime}");
                                    signalConfig.Add($"NonBuzzEndTime>{config.NonBuzzEndTime}");
                                    signalConfig.Add($"ContinousBuzz>{config.ContinousBuzz}");

                                    signalConfig.Add($"BuzzTimeCold>{config.BuzzTimeCold}");
                                    signalConfig.Add($"ElapsedTimeCold>{config.ElapsedTimeCold}");
                                    signalConfig.Add($"NonBuzzStCold>{config.NonBuzzStCold}");
                                    signalConfig.Add($"NonBuzzEndCold>{config.NonBuzzEndCold}");
                                    signalConfig.Add($"ContinousBuzzCold>{config.ContinousBuzzCold}");
                                    break;

                                case "CH1":
                                    signalConfig.Add($"BuzzTime>{config.BuzzTime}");
                                    signalConfig.Add($"ElapsedTime>{config.ElapsedTime}");
                                    signalConfig.Add($"NonBuzzStTime>{config.NonBuzzStTime}");
                                    signalConfig.Add($"NonBuzzEndTime>{config.NonBuzzEndTime}");
                                    signalConfig.Add($"ContinousBuzz>{config.ContinousBuzz}");
                                    break;

                                case "CH2":
                                    signalConfig.Add($"BuzzTimeCold>{config.BuzzTimeCold}");
                                    signalConfig.Add($"ElapsedTimeCold>{config.ElapsedTimeCold}");
                                    signalConfig.Add($"NonBuzzStCold>{config.NonBuzzStCold}");
                                    signalConfig.Add($"NonBuzzEndCold>{config.NonBuzzEndCold}");
                                    signalConfig.Add($"ContinousBuzzCold>{config.ContinousBuzzCold}");
                                    break;
                            }
                        }
                    }

                    // Only update parameters for device ID 'IRD001' and only the specified keys
                    if (config.DeviceID == "IRD001")
                    {
                        signalConfig.Clear();

                        signalConfig.Add($"Device_Name>{config.DeviceName}");
                        signalConfig.Add($"Device_ID>{config.DeviceID}");
                        signalConfig.Add($"Local_IP>{config.LocalIP}");
                        signalConfig.Add($"Remote_IP>{config.RemoteIP}");
                        signalConfig.Add($"Local_Gateway>{config.LocalGateway}");
                        signalConfig.Add($"Local_Netmask>{config.LocalNetmask}");
                        signalConfig.Add($"Remote_Port>{config.RemotePort}");
                        signalConfig.Add($"Vas_Protocol>{config.VasProtocol}");
                        signalConfig.Add($"Frequency>{config.Frequency}");
                        signalConfig.Add($"Interval>{config.IntervalMSec}");
                        signalConfig.Add($"Duration>{config.DurationMSec}");
                        signalConfig.Add($"Channels>{config.Channels}");
                        signalConfig.Add($"AcqusitionTrigger>{config.AcqusitionTrigger}");
                        signalConfig.Add($"AcqusitionCount>{config.AcqusitionCant}");
                    }

                    if (config.DevID == "ET3300") 
                    {
                        signalConfig.Add($"RS232_enable>{config.RS232_Enable}");
                        signalConfig.Add($"RS232_Name>{config.RS232_Name}");
                        signalConfig.Add($"RS232_BaudRate>{config.RS232_BaudRate}");
                        signalConfig.Add($"RS232_Parity>{config.RS232_Parity}");
                        signalConfig.Add($"RS232_DataBit>{config.RS232_DataBit}");
                        signalConfig.Add($"RS232_StopBit>{config.RS232_StopBit}");
                        signalConfig.Add($"RS485_enable>{config.RS485_Enable}");
                        signalConfig.Add($"RS485_Name>{config.RS485_Name}");
                        signalConfig.Add($"RS485_BaudRate>{config.RS485_BaudRate}");
                        signalConfig.Add($"RS485_Parity>{config.RS485_Parity}");
                        signalConfig.Add($"RS485_DataBit>{config.RS485_DataBit}");
                        signalConfig.Add($"RS485_StopBit>{config.RS485_StopBit}");
                    }

                    if (config.DevID == "ET3300")
                    {
                        string? signalList = config.SignalLists;

                        signalConfig.Add($"Signals_list>{signalList}");

                        var signals = new List<string?>
                        {
                            config.SignalList1,
                            config.SignalList2,
                            config.SignalList3,
                            config.SignalList4,
                            config.SignalList5,
                            config.SignalList6,
                            config.SignalList7,
                            config.SignalList8,
                            config.SignalList9,
                            config.SignalList10
                        };

                        if (!string.IsNullOrWhiteSpace(signalList) && int.TryParse(signalList, out int count))
                        {
                            for (int i = 0; i < count && i < signals.Count; i++)
                            {
                                if (!string.IsNullOrWhiteSpace(signals[i]))
                                {
                                    signalConfig.Add($"Signal_{i + 1}>{signals[i]}");
                                }
                            }
                        }
                    }

                    USB_communication.count++;
                    bool isDataSentSuccessfully = true;
                    int chunkSize = 64;

                    string formattedString = $"[{USB_communication.count},[{string.Join(",", signalConfig)}]]";

                    for (int i = 0; i < formattedString.Length; i += chunkSize)
                    {
                        try
                        {
                            int length = Math.Min(chunkSize, formattedString.Length - i);
                            string dataToSend = formattedString.Substring(i, length);
                            USB_communication.serialPort.Write(dataToSend);
                            Thread.Sleep(20);
                        }
                       
                        //bool isDataSentSuccessfully = false;
                        //int chunkSize = 128;

                        //string formattedString = $"[{USB_communication.count},[{string.Join(",", signalConfig)}]]";

                        //for (int i = 0; i < formattedString.Length; i += chunkSize)
                        //{
                        //    try
                        //    {
                        //        string dataToSend = formattedString.Substring(i, Math.Min(chunkSize, formattedString.Length - i));
                        //        USB_communication.serialPort.Write(dataToSend);
                        //        isDataSentSuccessfully = true;
                        //        Thread.Sleep(20);
                        //    }
                        catch (TimeoutException ex)
                        {
                            Console.WriteLine("Write operation timed out: " + ex.Message);
                            isDataSentSuccessfully = false;
                            break;
                        }
                        catch (IOException ex)
                        {
                            Console.WriteLine("I/O error occurred: " + ex.Message);
                            isDataSentSuccessfully = false;
                            break;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("An error occurred: " + ex.Message);
                            isDataSentSuccessfully = false;
                            break;
                        }
                    }

                    if (isDataSentSuccessfully)
                    {
                        Console.WriteLine($"Printing Data: {formattedString}");
                    }

                    Thread.Sleep(300);
                    string response = USBUtility.ReadResponse(USB_communication.serialPort);

                    if (response.Contains($"#20040000{USB_communication.count}$"))
                    {
                        USBUtility.ShowMessage("DeviceConfig Data saved successfully");
                    }
                    else if (string.IsNullOrWhiteSpace(response))
                    {
                        USBUtility.ShowMessage("No response received from the device");
                    }
                    else
                    {
                        USBUtility.ShowMessage("Failed to save update device config data");
                    }
                }
            }

            catch (Exception ex)
            {
                USBUtility.ShowError($"An error occurred: {ex.Message}");
            }
            finally
            {
                // Close port after update is fully complete
                USBUtility.CloseSerialPort(USB_communication.serialPort);
            }
        }

        private void btn_Logging_Click(object sender, EventArgs e)
        {
            if (USB_communication.existingPorts == null || !USB_communication.existingPorts.Any())
            {
                USBUtility.ShowError("No COM port available. Please connect the device.");
                return;
            }

            if (loggingConsole == null)
            {
                USBUtility.ShowError("Logging console is not initialized.");
                return;
            }

            if (USB_communication.serialPort == null)
            {
                USBUtility.ShowError("Serial port object is not initialized.");
                return;
            }

            if (string.IsNullOrWhiteSpace(USB_communication.serialPort.PortName))
            {
                USBUtility.ShowError("Serial port is not configured. Please select a valid COM port.");
                return;
            }

            if (!USB_communication.serialPort.IsOpen)
            {
                try
                {
                    USB_communication.serialPort.Open();
                }
                catch (Exception ex)
                {
                    USBUtility.ShowError($"Failed to open port: {ex.Message}");
                    return;
                }
            }

            try
            {
                USBUtility.SendCommand(USB_communication.serialPort, $"#ELPconfigtool;5;getlogs;EV5$");
                loggingConsole.AppendToConsole($"Printing the command: #ELPconfigtool;5;getlogs;EV5$");

                // Show the LoggingConsole control in the UI
                ShowControl(loggingConsole);

                // Wait for ACK (#200400005$) before starting streaming
                string ackData = string.Empty;
                int ackTimeoutMs = 1000;
                var ackStart = DateTime.Now;
                while ((DateTime.Now - ackStart).TotalMilliseconds < ackTimeoutMs)
                {
                    if (USB_communication.serialPort != null && USB_communication.serialPort.IsOpen)
                    {
                        ackData += USB_communication.serialPort.ReadExisting();
                        if (!string.IsNullOrEmpty(ackData) && ackData.Contains("#200400005$"))
                        {
                            loggingConsole.AppendToConsole($"ACK received: #200400005$");
                            break;
                        }
                    }
                    Application.DoEvents();
                    System.Threading.Thread.Sleep(100);
                }

                if (!ackData.Contains("#200400005$"))
                {
                    USBUtility.ShowMessage("ACK #200400005$ not received. Logging will not start.");
                    return;
                }

                // Start streaming log data to console
                loggingConsole.AppendStreamingData(() =>
                {
                    if (USB_communication.serialPort != null && USB_communication.serialPort.IsOpen)
                    {
                        string data = USB_communication.serialPort.ReadExisting();
                        return !string.IsNullOrWhiteSpace(data) ? data : null;
                    }
                    return null;
                }, 200);
            }
            catch (Exception ex)
            {
                USBUtility.ShowError($"An error occurred: {ex.Message}");
            }
        }
    }
}
