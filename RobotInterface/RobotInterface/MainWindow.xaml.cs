using ExtendedSerialPort_NS;
using System.IO.Ports;
using System.Security.RightsManagement;
using System.Text;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Media3D;
using System.Windows.Navigation;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace RobotInterface
{
    /// <summary>
    /// Interaction logic for MainWindow.xaml
    /// </summary

    public partial class MainWindow : Window
    {
        ExtendedSerialPort serialPort1;
        Robot robot = new Robot();
        DispatcherTimer timerAffichage;
        byte[] byteList = new byte[20]; // tablau de 20 byute



        public MainWindow()
        {
            // Port, vitesse, parité, bits de données, bits de stop
            serialPort1 = new ExtendedSerialPort("COM5", 115200, Parity.None, 8, StopBits.One);

            serialPort1.Open();
            serialPort1.DataReceived += SerialPort1_DataReceived;

            timerAffichage = new DispatcherTimer();
            timerAffichage.Interval = new TimeSpan(0, 0, 0, 0, 100);
            timerAffichage.Tick += TimerAffichage_Tick;
            timerAffichage.Start();

            InitializeComponent();
        }

        private void TimerAffichage_Tick(object? sender, EventArgs e)
        {
            // Tant qu y a des octets
            while(robot.byteListReceived.Count>0)
            {
                byte octet = robot.byteListReceived.Dequeue(); // retire le plus ieuv
                textBoxReception.Text += octet.ToString("X2") + " ";
                DecodeMessage(octet);
                
            }
        }
        public void SerialPort1_DataReceived(object sender, DataReceivedArgs e)
        {
            for (int i = 0; i < e.Data.Length; i++)

            {
                robot.byteListReceived.Enqueue(e.Data[i]);
            }
        }


        private void buttonEnvoyer_Click(object sender, RoutedEventArgs e)
        {
            sendMsg();

            if (buttonEnvoyer.Background == Brushes.RoyalBlue)
            {
                buttonEnvoyer.Background = Brushes.Beige;
            }
            else
            {
                buttonEnvoyer.Background = Brushes.RoyalBlue;
            }
        }

        private void buttonClear_Click(object sender, RoutedEventArgs e)
        {
            clearMsgs();
        }

        public void sendMsg()
        {
            string msg = textBoxEmission.Text.Trim();
            if (!serialPort1.IsOpen)
            {
                MessageBox.Show("port pas cos");
            }
            else
            {
                serialPort1.Write(msg);
                textBoxEmission.Text = "";
            }
            
        }


        public void clearMsgs()
        {
            textBoxReception.Text = "";
        }

        private void textBoxEmission_KeyUp_1(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                sendMsg();
            }
        }

        private void buttonTester_Click(object sender, RoutedEventArgs e)      //67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67 67!!!!!!!
        {
            byte[] payload = Encoding.ASCII.GetBytes("Bonjour");

            UartEncodeAndSendMessage(0x0080, payload.Length, payload);

        }

        byte CalculateChecksum(int msgFunction, int msgPayloadLenght, byte[] msgPayload)
        {
            byte checksum = 0;
            checksum ^= 0xFE;
            checksum ^= (byte)msgFunction;
            checksum ^= (byte)msgPayloadLenght;
            foreach (byte b in msgPayload)
            {
                checksum ^= b; 
            }
            return checksum;
        }

        void UartEncodeAndSendMessage(int msgFunction, int msgPayloadLength, byte[] msgPayload)
        {
            byte[] trame = new byte[6 + msgPayloadLength];
            int pos = 0;

            trame[pos++] = 0xFE;
            trame[pos++] = (byte)(msgFunction >> 8);
            trame[pos++] = (byte)msgFunction;       
            trame[pos++] = (byte)(msgPayloadLength >> 8);  
            trame[pos++] = (byte)msgPayloadLength;

            foreach (byte b in msgPayload)                 
            {
                trame[pos++] = b;
            }

            trame[pos] = CalculateChecksum(msgFunction, msgPayloadLength, msgPayload);

            if (!serialPort1.IsOpen)
            {
                MessageBox.Show("port pas cos");
            }
            else
            {
                serialPort1.Write(trame, 0, trame.Length);
            }
        }

        public enum StateReception
        {
            Waiting,
            FunctionMSB,
            FunctionLSB,
            PayloadLengthMSB,
            PayloadLengthLSB,
            Payload,
            CheckSum
        }
        StateReception rcvState = StateReception.Waiting;              //RIN GAN GULI GULI GULI NGAN GO RIN GAN GO RIN GAN GO!!!
        int msgDecodedFunction = 0;
        int msgDecodedPayloadLength = 0;
        byte[] msgDecodedPayload;
        int msgDecodedPayloadIndex = 0;
        private void DecodeMessage(byte c)
        {
            switch (rcvState)
            {
                case StateReception.Waiting:
                    if(c == 0xFE)
                    {
                        rcvState = StateReception.FunctionMSB;
                        break;
                    }
                    break;
                case StateReception.FunctionMSB:
                    msgDecodedFunction = c<<8;
                    rcvState = StateReception.FunctionLSB;
                    break;
                case StateReception.FunctionLSB:
                    msgDecodedFunction += c;
                    rcvState = StateReception.PayloadLengthMSB;
                    break;
                case StateReception.PayloadLengthMSB:
                    msgDecodedPayloadLength = c<<8;
                    rcvState = StateReception.PayloadLengthLSB;
                    break;
                case StateReception.PayloadLengthLSB:
                    msgDecodedPayloadLength += c;
                    msgDecodedPayload = new byte[msgDecodedPayloadLength];
                    rcvState = StateReception.Payload;
                    break;
                case StateReception.Payload:
                    msgDecodedPayload[msgDecodedPayloadIndex++] = c;
                    if (msgDecodedPayloadIndex == msgDecodedPayloadLength)
                    {
                        msgDecodedPayloadIndex = 0;
                        
                        rcvState = StateReception.CheckSum;
                        break;
                    }
                    break;
                case StateReception.CheckSum:
                    byte receivedChecksum = c;


                    int calculateChecksum = 0;
                    calculateChecksum ^= 0xFE;
                    calculateChecksum ^= msgDecodedFunction;
                    calculateChecksum ^= msgDecodedPayloadLength;

                    foreach (byte b in msgDecodedPayload)
                    {
                        calculateChecksum ^= b;
                    }
                    //I like childrens
                    if (calculateChecksum == receivedChecksum)
                    {
                        rcvState = StateReception.Waiting;
                        MessageBox.Show(
                            "Commande : "                       + msgDecodedFunction.ToString("X4")
                            + "\nPayload Length : "             + msgDecodedPayloadLength
                            + "\nPayload : "                    + Encoding.ASCII.GetString(msgDecodedPayload)
                            + "\nCalculate CheckSum : "         + calculateChecksum.ToString("X2")
                            + "\nRecived CheckSum : "           + receivedChecksum.ToString("X2")
                            );
                        break;
                    }
                    break;

                default:
                    rcvState = StateReception.Waiting;
                    break;
            }
        }
    }
}
