using Device_Config_Tool.Models;
using Newtonsoft.Json;
using System.IO.Ports;
using System.Management;
using System.Linq;
using System.Collections.Generic;
using System.Threading;
using System.Windows.Forms;
using System.Text;

namespace Device_Config_Tool.Service
{
    public static class USBUtility
    {       
        public static bool SendCommand(SerialPort serialPort, string command)
        {
            try
            {
                if (!serialPort.IsOpen)
                {
                    serialPort.Open();
                }
                serialPort.Write(command);
                //Thread.Sleep(100);
                return true;
            }
            catch
            {
                return false;
            }
        }

        //public static string ReadResponse(SerialPort serialPort, int timeout = 0)
        //{
        //    try
        //    {
        //        Thread.Sleep(timeout);
        //        return serialPort.ReadExisting();
        //    }
        //    catch
        //    {
        //        return null;
        //    }
        //}


        public static string ReadResponse(SerialPort serialPort, int timeout = 3000)
        {
            StringBuilder buffer = new StringBuilder();
            DateTime start = DateTime.Now;

            while ((DateTime.Now - start).TotalMilliseconds < timeout)
            {
                try
                {
                    string data = serialPort.ReadExisting();
                    if (!string.IsNullOrEmpty(data))
                    {
                        buffer.Append(data);

                        if (buffer.ToString().Contains("$"))
                        {
                            return buffer.ToString();
                        }
                    }
                }
                catch
                {
                    MessageBox.Show("TimeOut 3000 milliseconds Exceeded");
                }

                Thread.Sleep(50); // small polling delay
            }

            return buffer.ToString(); // return whatever received
        }


        public static void CloseSerialPort(SerialPort serialPort)
        {
            if (serialPort.IsOpen)
            {
                serialPort.Close();
            }
        }

        public static void ShowError(string message)
        {
            MessageBox.Show(message,"Error", MessageBoxButtons.OK);
        }

        public static void ShowMessage(string message)
        {
            MessageBox.Show(message, "Info", MessageBoxButtons.OK);
        }
    }
}
