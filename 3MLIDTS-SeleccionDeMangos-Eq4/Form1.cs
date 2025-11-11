using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Data.SqlClient;
using System.Drawing;
using System.IO;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using MySql.Data.MySqlClient; 
                 
namespace _3MLIDTS_SeleccionDeMangos_Eq4
{
    public partial class Form1 : Form
    {
        SerialPort arduinoPort;
        MySqlConnection conn;

        public Form1()
        {
            InitializeComponent();

            // Inicializar labels
            lblMaduro.Text = "0";
            lblVerde.Text = "0";

            // Configurar puerto serial
            arduinoPort = new SerialPort("COM8", 9600);
            arduinoPort.DataReceived += ArduinoPort_DataReceived;
            try
            {
                arduinoPort.Open();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al abrir el puerto: " + ex.Message);
            }

            // Conectar a MySQL
            string connStr = "server=localhost;user=root;database=mangoDB;port=3306;password=;";
            conn = new MySqlConnection(connStr);
            try
            {
                conn.Open();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al conectar a MySQL: " + ex.Message);
            }

            // Asignar eventos de botones
            btnEncender.Click += BtnEncender_Click;
            btnApagar.Click += BtnApagar_Click;
        }

        private void BtnEncender_Click(object sender, EventArgs e)
        {
            try
            {
                if (arduinoPort.IsOpen)
                    arduinoPort.WriteLine("START");
                MessageBox.Show("Comando START enviado al Arduino.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al enviar START: " + ex.Message);
            }
        }

        private void BtnApagar_Click(object sender, EventArgs e)
        {
            try
            {
                if (arduinoPort.IsOpen)
                    arduinoPort.WriteLine("STOP");
                MessageBox.Show("Comando STOP enviado al Arduino.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Error al enviar STOP: " + ex.Message);
            }
        }

        private void ArduinoPort_DataReceived(object sender, SerialDataReceivedEventArgs e)
        {
            try
            {
                string data = arduinoPort.ReadLine().Trim();

                if (data.StartsWith("Estado:"))
                {
                    string[] partes = data.Split(':');
                    if (partes.Length >= 2)
                    {
                        string estado = partes[1];

                        string sql = "INSERT INTO Mangos (estado) VALUES (@estado)";
                        using (MySqlCommand cmd = new MySqlCommand(sql, conn))
                        {
                            cmd.Parameters.AddWithValue("@estado", estado);
                            cmd.ExecuteNonQuery();
                        }

                        // Actualiza la UI
                        this.Invoke(new Action(() =>
                        {
                            lstMangos.Items.Add($"{DateTime.Now}: {estado}");

                            if (estado == "Maduro")
                                lblMaduro.Text = (int.Parse(lblMaduro.Text) + 1).ToString();
                            else if (estado == "Verde")
                                lblVerde.Text = (int.Parse(lblVerde.Text) + 1).ToString();
                        }));
                    }
                }
                else
                {
                    // Ignorar líneas que no son del tipo "Estado:"
                    Console.WriteLine($"[DEBUG] Ignorado: {data}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error en subproceso serial: {ex.Message}");
            }
        }


        private void Form1_Load(object sender, EventArgs e)
        {
            //No hace nada
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            // Cerrar puerto y conexión al salir
            if (arduinoPort != null)
            {
                if (arduinoPort.IsOpen)
                {
                    arduinoPort.DataReceived -= ArduinoPort_DataReceived;
                    arduinoPort.Close();
                }
                arduinoPort.Dispose();
            }

            if (conn != null && conn.State == System.Data.ConnectionState.Open)
                conn.Close();

            base.OnFormClosing(e);
        }
    }

}