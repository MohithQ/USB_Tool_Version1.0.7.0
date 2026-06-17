using Device_Config_Tool.Models;
using Device_Config_Tool.Service;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Device_Config_Tool.Config
{
    public partial class ModbusConfig : UserControl
    {
        private enum ModbusProtocolType
        {
            RTU,
            TCP,
            RTU_TCP
        }

        private Control[] _rtuFields;
        private Control[] _tcpFields;
        private Control[] _clientServerFields;
        private Control[] _allFields;

        public ModbusConfig()
        {
            InitializeComponent();
            InitializeControlGroups();
            InitializeProtocolSelection();
        }

        private void ModbusConfigControl_Load(object sender, EventArgs e)
        {
            ModbusInfo();
        }

        #region Initialization

        private void InitializeProtocolSelection()
        {
            cmb_Protocol.DataSource = Enum.GetValues(typeof(ModbusProtocolType));
            cmb_Protocol.SelectedIndexChanged += cmb_Protocol_SelectedIndexChanged;
        }

        private void InitializeControlGroups()
        {
            _rtuFields = new Control[]
            {
                Lbl_RTUHeader,
                Lbl_SlaveID, txt_SlaveID,
                Lbl_Parity, txt_Parity,
                Lbl_BaudRate, txt_BaudRate,
                Lbl_DataBit, txt_DataBit,
                Lbl_StopBit, txt_StopBit
            };

            _tcpFields = new Control[]
            {
                Lbl_TCPHeader,
                Lbl_ServerIP, txt_ServerIP,
                Lbl_PortNo, txt_PortNo
            };

            _clientServerFields = new Control[]
            {
                Lbl_ClientServerHeader,
                Lbl_ClientServer,
                panel_ClientServer,
                chk_Client,
                chk_Server
            };

            _allFields = new Control[]
            {
                Lbl_RTUHeader,
                Lbl_SlaveID, txt_SlaveID,
                Lbl_Parity, txt_Parity,
                Lbl_BaudRate, txt_BaudRate,
                Lbl_DataBit, txt_DataBit,
                Lbl_StopBit, txt_StopBit,

                Lbl_TCPHeader,
                Lbl_ServerIP, txt_ServerIP,
                Lbl_PortNo, txt_PortNo,

                Lbl_ClientServerHeader,
                Lbl_ClientServer,
                panel_ClientServer,
                chk_Client,
                chk_Server
            };
        }

        #endregion

        #region Load Data

        public void ModbusInfo()
        {
            ShowAllRows();

            var config = USB_communication.signalConfiguration;

            if (config == null)
            {
                ClearAllFields();
                SetControlsEnabled(false, _allFields);
                return;
            }

            cmb_Protocol.SelectedIndexChanged -= cmb_Protocol_SelectedIndexChanged;

            if (Enum.TryParse(config.ModbusProtocol, out ModbusProtocolType protocol))
            {
                cmb_Protocol.SelectedItem = protocol;
            }
            else
            {
                cmb_Protocol.SelectedIndex = -1;
            }

            cmb_Protocol.SelectedIndexChanged += cmb_Protocol_SelectedIndexChanged;

            // Load values
            txt_SlaveID.Text = config.SlaveID ?? "";
            txt_Parity.Text = config.Parity ?? "";
            txt_BaudRate.Text = config.BaudRate ?? "";
            txt_DataBit.Text = config.DataBit ?? "";
            txt_StopBit.Text = config.StopBit ?? "";
            txt_ServerIP.Text = config.ModbusServerIP ?? "";
            txt_PortNo.Text = config.ModbusPortNo ?? "";

            if (config.ChkMode == 1)
            {
                chk_Client.Checked = true;
                chk_Server.Checked = false;
            }
            else if (config.ChkMode == 2)
            {
                chk_Client.Checked = false;
                chk_Server.Checked = true;
            }
            else if (config.ChkMode == 3)
            {
                chk_Client.Checked = true;
                chk_Server.Checked = true;
            }
            else
            {
                chk_Client.Checked = false;
                chk_Server.Checked = false;
            }



            ApplyDevicePermissions();
        }

        private void ShowAllRows()
        {
            SetControlsVisible(true, _allFields);
        }

        private void ClearAllFields()
        {
            txt_SlaveID.Text = "";
            txt_Parity.Text = "";
            txt_BaudRate.Text = "";
            txt_DataBit.Text = "";
            txt_StopBit.Text = "";
            txt_ServerIP.Text = "";
            txt_PortNo.Text = "";
            chk_Client.Checked = false;
            chk_Server.Checked = false;

            cmb_Protocol.SelectedIndexChanged -= cmb_Protocol_SelectedIndexChanged;
            cmb_Protocol.SelectedIndex = -1;
            cmb_Protocol.SelectedIndexChanged += cmb_Protocol_SelectedIndexChanged;
        }

        #endregion

        #region Device Permission Logic

        private void ApplyDevicePermissions()
        {
            var config = USB_communication.signalConfiguration;
            if (config == null) return;

            string deviceId = !string.IsNullOrWhiteSpace(config.DevID) ? config.DevID!.Trim().ToUpper() : !string.IsNullOrWhiteSpace(config.DeviceID)
                     ? config.DeviceID!.Trim().ToUpper()
                     : string.Empty;

            if (deviceId == "IRD001")
            {
                // Freeze all Modbus controls for IRD001
                SetControlsEnabled(false, _allFields);
                cmb_Protocol.Enabled = false;
                chk_Client.Enabled = false;
                chk_Server.Enabled = false;
            }
            else if (deviceId == "ET3300")
            {
                SetControlsEnabled(false, _allFields);
                cmb_Protocol.Enabled = false;
                chk_Client.Enabled = false;
                chk_Server.Enabled = false;
            }
            else
            {
                cmb_Protocol.Enabled = true;
                ApplyProtocolBasedPermissions();
            }
        }

        private void ApplyProtocolBasedPermissions()
        {
            if (cmb_Protocol.SelectedItem is not ModbusProtocolType protocol) return;

            SetControlsEnabled(false, _allFields);

            switch (protocol)
            {
                case ModbusProtocolType.RTU:
                    SetControlsVisible(true, _rtuFields);
                    SetControlsVisible(true, _clientServerFields);
                    SetControlsEnabled(false, _tcpFields);
                    SetControlsEnabled(true, _rtuFields);
                    SetControlsEnabled(true, chk_Client, chk_Server);
                    break;

                case ModbusProtocolType.TCP:
                    SetControlsVisible(true, _tcpFields);
                    SetControlsEnabled(false, _rtuFields);
                    SetControlsEnabled(false, _clientServerFields);
                    SetControlsEnabled(true, _tcpFields);
                    break;

                case ModbusProtocolType.RTU_TCP:
                    SetControlsVisible(true, _rtuFields);
                    SetControlsVisible(true, _tcpFields);
                    SetControlsVisible(true, _clientServerFields);
                    SetControlsEnabled(true, _rtuFields);
                    SetControlsEnabled(true, _tcpFields);
                    SetControlsEnabled(true, chk_Client, chk_Server);
                    break;

            }
        }

        #endregion

        #region Events

        private void cmb_Protocol_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (cmb_Protocol.SelectedItem is not ModbusProtocolType protocol) return;

            var config = USB_communication.signalConfiguration;
            if (config == null) return;

            config.ModbusProtocol = protocol.ToString();

            ShowAllRows();

            ApplyDevicePermissions();
        }

        private void chk_Client_CheckedChanged(object? sender, EventArgs e)
        {
            UpdateModeValue();
        }

        private void chk_Server_CheckedChanged(object? sender, EventArgs e)
        {
            UpdateModeValue();
        }

        private void UpdateModeValue()
        {
            var config = USB_communication.signalConfiguration;
            if (config == null) return;

            bool client = chk_Client.Checked;
            bool server = chk_Server.Checked;

            if (client && server)
            {
                config.ChkMode = 3;
            }
            else if (client)
            {
                config.ChkMode = 1;
            }
            else if (server)
            {
                config.ChkMode = 2;
            }
            else config.ChkMode = 0;
        }

        private void TextBox_TextChanged(object? sender, EventArgs e)
        {
            if (sender is not TextBox textBox) return;

            var config = USB_communication.signalConfiguration;
            if (config == null) return;

            if (!textBox.Enabled) return;

            if (textBox == txt_SlaveID) config.SlaveID = textBox.Text;
            else if (textBox == txt_Parity) config.Parity = textBox.Text;
            else if (textBox == txt_BaudRate) config.BaudRate = textBox.Text;
            else if (textBox == txt_DataBit) config.DataBit = textBox.Text;
            else if (textBox == txt_StopBit) config.StopBit = textBox.Text;
            else if (textBox == txt_ServerIP) config.ModbusServerIP = textBox.Text;
            else if (textBox == txt_PortNo) config.ModbusPortNo = textBox.Text;
        }

        #endregion

        #region Helpers

        private void SetControlsVisible(bool visible, params Control[] controls)
        {
            foreach (var control in controls)
            {
                control.Visible = visible;
            }
        }

        private void SetControlsEnabled(bool enabled, params Control[]? controls)
        {
            if (controls == null) return;
            foreach (var control in controls)
            {
                control.Enabled = enabled;

                // If control is a TextBox, also set ReadOnly and background color to indicate frozen state
                if (control is TextBox tb)
                {
                    if (!enabled)
                    {
                        tb.ReadOnly = true;
                        tb.BackColor = Color.FromArgb(240, 240, 240);
                    }
                    else
                    {
                        tb.ReadOnly = false;
                        tb.BackColor = Color.White;
                    }
                }
            }
        }

        #endregion
    }
}