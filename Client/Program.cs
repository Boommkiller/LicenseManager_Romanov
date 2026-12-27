using System;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;

namespace Client
{
    public class Program
    {
        public static IPAddress IpAddress;
        public static int Port;
        public static string Token;
        public static DateTime DateConnect;
        public static string ClientIp;
        public static int ClientPort;
        public static int Left;
        public static string Status = "Подключение...";

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            while (true)
            {
                Console.Write("Введите IP адрес сервера: ");
                if (IPAddress.TryParse(Console.ReadLine(), out IpAddress))
                    break;
                WriteLine("Не верный IP адрес.", ConsoleColor.Red);
            }
            while (true)
            {
                Console.Write("Введите порт сервера: ");
                if (int.TryParse(Console.ReadLine(), out Port))
                    break;
                WriteLine("Не верный порт.", ConsoleColor.Red);
            }
            while (true)
            {
                if (Token == null)
                    GetToken();
                else
                    CheckToken();
                ShowInfo();
                Thread.Sleep(2000);
            }
        }

        public static void WriteLine(string Text, ConsoleColor Color = ConsoleColor.White)
        {
            Console.ForegroundColor = Color;
            Console.WriteLine(Text);
            Console.ForegroundColor = ConsoleColor.White;
        }

        public static string SendMessage(string Message)
        {
            using (TcpClient TcpClient = new TcpClient())
            {
                TcpClient.Connect(IpAddress, Port);
                NetworkStream Stream = TcpClient.GetStream();
                byte[] Data = Encoding.UTF8.GetBytes(Message);
                Stream.Write(Data, 0, Data.Length);
                byte[] Buffer = new byte[1024];
                int Count = Stream.Read(Buffer, 0, Buffer.Length);
                return Encoding.UTF8.GetString(Buffer, 0, Count);
            }
        }

        public static void GetToken()
        {
            try
            {
                string[] Data = SendMessage("token").Split('|');
                if (Data[0] == "token")
                {
                    Token = Data[1];
                    DateConnect = DateTime.ParseExact(Data[2], "dd.MM.yyyy HH:mm:ss", null);
                    ClientIp = Data[3];
                    ClientPort = int.Parse(Data[4]);
                    Left = int.Parse(Data[5]);
                    Status = "Лицензия получена";
                }
                else
                    Status = Data[1];
            }
            catch (Exception exp)
            {
                Status = "Сервер недоступен: " + exp.Message;
            }
        }

        public static void CheckToken()
        {
            try
            {
                string[] Data = SendMessage("check|" + Token).Split('|');
                if (Data[0] == "ok")
                {
                    Left = int.Parse(Data[1]);
                    Status = "Лицензия активна";
                }
                else
                {
                    Token = null;
                    Status = Data[1];
                }
            }
            catch (Exception exp)
            {
                Status = "Сервер недоступен: " + exp.Message;
            }
        }

        public static void ShowInfo()
        {
            try
            {
                Console.Clear();
            }
            catch
            {
            }
            WriteLine($"Сервер: {IpAddress}:{Port}", ConsoleColor.Cyan);
            if (Token != null)
            {
                TimeSpan Time = DateTime.Now - DateConnect;
                WriteLine($"Дата и время подключения: {DateConnect:dd.MM.yyyy HH:mm:ss}");
                WriteLine($"Продолжительность подключения: {Time:hh\\:mm\\:ss}");
                WriteLine($"IP адрес клиента: {ClientIp}");
                WriteLine($"Порт клиента: {ClientPort}");
                WriteLine($"Уникальный код: {Token}", ConsoleColor.Green);
                WriteLine($"До обновления кода: {Left} сек.");
            }
            WriteLine("Статус: " + Status, Token == null ? ConsoleColor.Red : ConsoleColor.Green);
        }
    }
}
