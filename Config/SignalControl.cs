using Device_Config_Tool.Service;
using System;
using System.Drawing;
using System.Windows.Forms;

namespace Device_Config_Tool.Config
{
    public partial class SignalControl : UserControl
    {
        private bool _isLoading = false;

        private TextBox[] _signalFields;
        private Label[] _signalLabels;

        public SignalControl()
        {
            InitializeComponent();
            InitializeFields();
            LoadDropdown();
        }

        private void InitializeFields()
        {
            _signalFields = new TextBox[]
            {
            edit_Signal1, edit_Signal2, edit_Signal3, edit_Signal4, edit_Signal5,
            edit_Signal6, edit_Signal7, edit_Signal8, edit_Signal9, edit_Signal10
            };

            _signalLabels = new Label[]
            {
            Lbl_Signal1, Lbl_Signal2, Lbl_Signal3, Lbl_Signal4, Lbl_Signal5,
            Lbl_Signal6, Lbl_Signal7, Lbl_Signal8, Lbl_Signal9, Lbl_Signal10
            };

            foreach (var field in _signalFields)
            {
                field.TextChanged += TextBox_TextChanged;
            }
        }

        private void LoadDropdown()
        {
            edit_SignalCount.Items.Clear();

            for (int i = 1; i <= 10; i++)
            {
                edit_SignalCount.Items.Add(i.ToString());
            }

            edit_SignalCount.SelectedIndex = 0;
        }

        private void SignalControl_Load(object sender, EventArgs e)
        {
            SignalInfo();
        }

        public void SignalInfo()
        {
            try
            {
                if (InvokeRequired)
                {
                    BeginInvoke(new Action(SignalInfo));
                    return;
                }

                _isLoading = true;

                var config = USB_communication.signalConfiguration;

                if (config == null)
                {
                    ClearAllFields();
                    UpdateSignalEditState(0);
                    return;
                }

                string?[] values =
                {
                    config.SignalList1, config.SignalList2, config.SignalList3,
                    config.SignalList4, config.SignalList5, config.SignalList6,
                    config.SignalList7, config.SignalList8, config.SignalList9,
                    config.SignalList10
                };

                for (int i = 0; i < _signalFields.Length; i++)
                {
                    _signalFields[i].Text = values[i] ?? "";
                }

                int count = int.TryParse(config.SignalLists, out int c) ? c : 0;

                SetComboBoxValue(edit_SignalCount, count.ToString());

                UpdateSignalEditState(count);
                ApplyDevicePermissions();
            }
            finally
            {
                _isLoading = false;
            }
        }

        private void UpdateSignalEditState(int count)
        {
            tableLayoutPanel1.SuspendLayout();

            count = Math.Max(0, Math.Min(10, count));

            for (int i = 0; i < _signalFields.Length; i++)
            {
                bool isVisible = i < count;

                _signalFields[i].Visible = isVisible;
                _signalLabels[i].Visible = isVisible;

                _signalFields[i].ReadOnly = !isVisible;
                _signalFields[i].BackColor = isVisible ? Color.White : Color.LightGray;
            }

            tableLayoutPanel1.ResumeLayout();
        }

        private void ApplyDevicePermissions()
        {
            var config = USB_communication.signalConfiguration;
            if (config == null) return;

            string deviceId = !string.IsNullOrWhiteSpace(config.DevID) ? config.DevID!.Trim().ToUpper()
                : !string.IsNullOrWhiteSpace(config.DeviceID) ? config.DeviceID!.Trim().ToUpper() : string.Empty;

            if (deviceId == "IRD001")
            {
                // Disable and make readonly all signal fields and disable count selector
                SetEnabled(false, _signalFields);
                edit_SignalCount.Enabled = false;
            }
            else
            {
                SetEnabled(true, _signalFields);
                edit_SignalCount.Enabled = true;
            }
        }


        private void ComboBox_SelectionChanged(object sender, EventArgs e)
        {
            if (_isLoading) return;

            var config = USB_communication.signalConfiguration;
            if (config == null)
            {
                return;
            }
            int count = int.Parse(edit_SignalCount.SelectedItem.ToString());

            config.SignalLists = count.ToString();

            UpdateSignalEditState(count);
        }

        private void TextBox_TextChanged(object? sender, EventArgs e)
        {
            if (_isLoading) return;

            if (sender is not TextBox textBox || textBox.ReadOnly)
            {
                return;
            }
            var config = USB_communication.signalConfiguration;
            if (config == null)
            {
                return;
            }
            int index = Array.IndexOf(_signalFields, textBox);
            if (index < 0)
            {
                return;
            }
            switch (index)
            {
                case 0: config.SignalList1 = textBox.Text; break;
                case 1: config.SignalList2 = textBox.Text; break;
                case 2: config.SignalList3 = textBox.Text; break;
                case 3: config.SignalList4 = textBox.Text; break;
                case 4: config.SignalList5 = textBox.Text; break;
                case 5: config.SignalList6 = textBox.Text; break;
                case 6: config.SignalList7 = textBox.Text; break;
                case 7: config.SignalList8 = textBox.Text; break;
                case 8: config.SignalList9 = textBox.Text; break;
                case 9: config.SignalList10 = textBox.Text; break;
            }
        }

        private void ClearAllFields()
        {
            foreach (var field in _signalFields)
            {
                field.Text = "";
            }
        }

        private void SetEnabled(bool enabled, params TextBox[] fields)
        {
            foreach (var field in fields)
            {
                field.Enabled = enabled;
                if (!enabled)
                {
                    field.ReadOnly = true;
                    field.BackColor = Color.LightGray;
                }
                else
                {
                    field.ReadOnly = false;
                    field.BackColor = Color.White;
                }
            }
        }

        private void SetComboBoxValue(ComboBox comboBox, string value)
        {
            int index = comboBox.FindStringExact(value);

            if (index >= 0)
            {
                comboBox.SelectedIndex = index;
            }
        }
    }
}