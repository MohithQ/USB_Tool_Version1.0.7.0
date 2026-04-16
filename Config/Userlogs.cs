using Device_Config_Tool.Login;
using Device_Config_Tool.Models;
using Device_Config_Tool.Service;

namespace Device_Config_Tool.Config
{
    public partial class Userlogs : Form
    {
        config_Tool_Login? Config_;
        public string UserRole { get; set; } = "User"; 

        public Userlogs()
        {
            InitializeComponent();
        }
        private void Userlogs_Load(object sender, EventArgs e)
        {
            // Display the username and role of the logged-in user
            Lbl_UserLog.Text = $"{CurrentUser.Username} ({CurrentUser.Role})";
        }
        private void link_UserLog_LinkClicked(object sender, LinkLabelLinkClickedEventArgs e)
        {
            // Reset the role on logout
            UserRole = "User";

            // Existing logout logic
            Form? firstForm = Application.OpenForms.OfType<ConfigTab>().FirstOrDefault();
            firstForm?.Dispose();
            USBUtility.CloseSerialPort(USB_communication.serialPort);
            Config_ = new config_Tool_Login();
            Config_.Show();
        }

        // Method to set the user role dynamically
        public void SetUserRole(string role)
        {
            if (role == "Admin" || role == "User")
            {
                UserRole = role;
            }
            else
            {
                throw new ArgumentException("Invalid role. Only 'Admin' and 'User' are allowed.");
            }
        }
    }
}
