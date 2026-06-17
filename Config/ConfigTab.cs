using System.Configuration;
using System.Diagnostics;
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
        private readonly ApplicationConfig appConfig;
        private readonly VasConfig vasConfig;
        private readonly ADC adcTest;
        private readonly ModConfig modConfig;
        private readonly SignalControl signalControl;
        private readonly LoggingConsole loggingConsole;
        private readonly Userlogs getUserlogs;
        private readonly USB_communication usb;

        private readonly SerialPort serialPort;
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
            vasConfig = new VasConfig();
            adcTest = new ADC();
            modConfig = new ModConfig();
            signalControl = new SignalControl();
            loggingConsole = new LoggingConsole();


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

                bool isDeviceReady = config.DevID != null && !string.IsNullOrEmpty(config.DevName);

                UpdateButtonVisibility(btn_Update, isDeviceReady);
                linkvisibility(Link_AboutMore, isDeviceReady);
                UpdateButtonVisibility(btn_ModbusConfig, isDeviceReady);
                UpdateButtonVisibility(btn_GSMConfig, isDeviceReady);
                UpdateButtonVisibility(btn_AppConfig, isDeviceReady);
                UpdateButtonVisibility(btn_ElapsedConfig, isDeviceReady);
                UpdateButtonVisibility(btn_ADCTest, isDeviceReady);
                UpdateButtonVisibility(btn_VasConfig, isDeviceReady);
                UpdateButtonVisibility(btn_ModConfig, isDeviceReady);
                UpdateButtonVisibility(btn_SignalConfig, isDeviceReady);
                UpdateButtonVisibility(btn_Logging, config.DevID != null);

                deviceConfig?.DeviceConfig();
                deviceInfo?.DeviceInfo();
                modbusConfig?.ModbusInfo();
                networkConfig?.GsmInfo();
                elapsedTime?.LoadElapsedInfo();
                adcTest?.AdcInfo();
                vasConfig?.VasInfo();
                modConfig?.LoadConfigToUI();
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

        /// <summary>
        /// Resolves a per-device value from App.config by trying the connected device's
        /// identifiers (DevID, DeviceID, product id) in priority order. The <paramref name="prefix"/>
        /// namespaces the setting (e.g. "Image_" or "Url_") so the same device id can have
        /// separate entries for different purposes without colliding in appSettings.
        /// Returns null when no matching entry exists.
        /// </summary>
        private static string? ResolveDeviceSetting(string prefix)
        {
            var config = USB_communication.signalConfiguration;
            if (config == null)
            {
                return null;
            }

            // Order matters: the most specific identifier wins.
            var candidateKeys = new List<string?>
            {
                config.DevID,
                config.DeviceID,
                USB_communication.productId,                          // e.g. "PID_A4A7"
                USB_communication.productId?.Replace("PID_", "")      // e.g. "A4A7"
            };

            foreach (var key in candidateKeys)
            {
                if (string.IsNullOrWhiteSpace(key))
                {
                    continue;
                }

                string? value = ConfigurationManager.AppSettings[prefix + key];
                if (!string.IsNullOrWhiteSpace(value))
                {
                    return value;
                }
            }

            return null;
        }

        public void image()
        {
            try
            {
                // Look up this device's image. To add a device, add an
                // <add key="Image_<DevID|DeviceID|ProductId>" value="Images\..." /> entry.
                string? imagePath = ResolveDeviceSetting("Image_");

                if (string.IsNullOrWhiteSpace(imagePath))
                {
                    // No image configured for this device; clear any previous image.
                    splitContainer3.Panel1.BackgroundImage = null;
                    return;
                }

                // Support both relative (resolved against the app folder) and absolute paths.
                string absolutePath = Path.IsPathRooted(imagePath) ? imagePath : Path.Combine(AppDomain.CurrentDomain.BaseDirectory, imagePath);

                if (File.Exists(absolutePath))
                {
                    splitContainer3.Panel1.BackgroundImage = Image.FromFile(absolutePath);
                    splitContainer3.Panel1.BackgroundImageLayout = ImageLayout.Zoom;
                }
                else
                {
                    splitContainer3.Panel1.BackgroundImage = null;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Image loading failed: {ex.Message}", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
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

        public void btn_Vas_Click(object sender, EventArgs e) => HandleButtonClick(sender, vasConfig);
        private void btn_Adc_Click(object sender, EventArgs e) => HandleButtonClick(sender, adcTest);
        private void btn_ModConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, modConfig);
        private void btn_SignalConfig_Click(object sender, EventArgs e) => HandleButtonClick(sender, signalControl);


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
                adcTest?.Hide();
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

        private void SetButtonColor(Button clickedButton)
        {
            // Reset all button colors to default and set clicked button color to pale yellow
            foreach (var button in new[] { btn_DeviceInfo, Btn_DeviceConfig, btn_GSMConfig, btn_ModbusConfig, btn_ElapsedConfig, btn_AppConfig, btn_ADCTest, btn_VasConfig, btn_ModConfig, btn_SignalConfig, btn_Logging, btn_Update })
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
                // Look up this device's URL. To add a device, add an
                // <add key="Url_<DevID|DeviceID|ProductId>" value="https://..." /> entry.
                string? url = ResolveDeviceSetting("Url_");

                if (string.IsNullOrWhiteSpace(url))
                {
                    // No URL configured for this device.
                    return;
                }

                Process.Start(new ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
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
                Thread.Sleep(100);

                string initialResponse = USBUtility.ReadResponse(USB_communication.serialPort);

                if (initialResponse.Contains($"#20040000{USB_communication.count}$"))
                {
                    return;
                }

                List<string> signalConfig = new List<string>();

                // Basic Device Info
                signalConfig.Add($"DevID>{config.DevID}");
                signalConfig.Add($"DevName>{config.DevName}");
                signalConfig.Add($"SerialNo>{config.SerialNo}");
                signalConfig.Add($"SwVer>{config.SwVer}");
                signalConfig.Add($"HwVer>{config.HwVer}");
                signalConfig.Add($"Flash_date>{config.FlashDt}");

                string[] groupDevices = { "EG4090_2427_001", "mDaq2_1", "EV5", "mDaq2_2" };

                if (groupDevices.Contains(config.DevID))
                {
                    signalConfig.Add($"DevIP>{config.DevIP}");
                    signalConfig.Add($"DevPort>{config.DevPort}");
                    signalConfig.Add($"RTCTime>{config.RTCTime}");
                }

                // Device Specific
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

                // GSM Protocol
                string? gsmProtocol = config.Protocol;
                signalConfig.Add($"GSM_Protocol>{gsmProtocol}");

                if (!string.IsNullOrWhiteSpace(gsmProtocol))
                {
                    if (gsmProtocol.Contains("TCP"))
                    {
                        signalConfig.Add($"ServerIP>{config.ServerIP}");
                        signalConfig.Add($"ServerPort>{config.ServerPort}");
                    }

                    if (gsmProtocol.Contains("MQTT"))
                    {
                        signalConfig.Add($"Usrname>{config.Username}");
                        signalConfig.Add($"Passwd>{config.Password}");
                        signalConfig.Add($"ServerURL>{config.ServerIpUrl}");
                        signalConfig.Add($"Port>{config.Port}");
                        signalConfig.Add($"Topicname>{config.TopicName}");
                    }

                    if (gsmProtocol.Contains("Wifi"))
                    {
                        signalConfig.Add($"WifiUsername>{config.WifiUsername}");
                        signalConfig.Add($"WifiPassword>{config.WifiPassword}");
                    }

                    if (gsmProtocol.Contains("TCP/WIFI/4G"))
                    {
                        signalConfig.Add($"ServerIP>{config.ServerIP}");
                        signalConfig.Add($"ServerPort>{config.ServerPort}");
                        signalConfig.Add($"WifiUsername>{config.WifiUsername}");
                        signalConfig.Add($"WifiPassword>{config.WifiPassword}");
                        signalConfig.Add($"SATCOM_PostTime>{config.SatcomPostTime}");
                        signalConfig.Add($"SATCOM_MinSigStrength>{config.SatcomMinStr}");
                        signalConfig.Add($"_4G_PostTime>{config.FourGPost}");
                        signalConfig.Add($"_4G_MinSigStrength>{config.FourGMinStr}");
                        signalConfig.Add($"Set_OffsetVal>{config.SetOffSetValue}");
                    }
                }

                // Modbus
                string? modbusProtocol = config.ModbusProtocol;
                signalConfig.Add($"ModbusProtocol>{modbusProtocol}");

                if (!string.IsNullOrWhiteSpace(modbusProtocol))
                {
                    if (modbusProtocol.Contains("RTU"))
                    {
                        signalConfig.Add($"SlaveId>{config.SlaveID}");
                        signalConfig.Add($"Parity>{config.Parity}");
                        signalConfig.Add($"BaudRate>{config.BaudRate}");
                        signalConfig.Add($"DataBits>{config.DataBit}");
                        signalConfig.Add($"StopBits>{config.StopBit}");
                        signalConfig.Add($"Mode>{config.ChkMode}");
                    }

                    if (modbusProtocol.Contains("TCP"))
                    {
                        signalConfig.Add($"ModbusDeviceIP>{config.ModbusServerIP}");
                        signalConfig.Add($"ModbusPortNo>{config.ModbusPortNo}");
                        //signalConfig.Add($"PlcReg>{config.PlcReg}");
                    }
                }

                if (config.DevID == "EV3")
                {
                    string? channelSelection = config.ChannelSelection;
                    signalConfig.Add($"ChannelSelection>{channelSelection}");

                    if (!string.IsNullOrWhiteSpace(channelSelection))
                    {
                        if (channelSelection.Contains("CH1"))
                        {
                            signalConfig.Add($"BuzzTime>{config.BuzzTime}");
                            signalConfig.Add($"ElapsedTime>{config.ElapsedTime}");
                            signalConfig.Add($"NonBuzzStTime>{config.NonBuzzStTime}");
                            signalConfig.Add($"NonBuzzEndTime>{config.NonBuzzEndTime}");
                            signalConfig.Add($"ContinousBuzz>{config.ContinousBuzz}");
                        }

                        if (channelSelection.Contains("CH2"))
                        {
                            signalConfig.Add($"BuzzTimeCold>{config.BuzzTimeCold}");
                            signalConfig.Add($"ElapsedTimeCold>{config.ElapsedTimeCold}");
                            signalConfig.Add($"NonBuzzStCold>{config.NonBuzzStCold}");
                            signalConfig.Add($"NonBuzzEndCold>{config.NonBuzzEndCold}");
                            signalConfig.Add($"ContinousBuzzCold>{config.ContinousBuzzCold}");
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
                }

                USB_communication.count++;
                bool isDataSentSuccessfully = false;
                int chunkSize = config.DeviceID == "IRD001" ? 512 : 64;

                string formattedString = $"[{USB_communication.count},[{string.Join(",", signalConfig)}]]";

                for (int i = 0; i < formattedString.Length; i += chunkSize)
                {
                    try
                    {
                        string dataToSend = formattedString.Substring(i, Math.Min(chunkSize, formattedString.Length - i));
                        USB_communication.serialPort.Write(dataToSend);
                        isDataSentSuccessfully = true;
                        Thread.Sleep(300);
                    }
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
