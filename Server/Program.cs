using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Server.Classes;

namespace Server
{
    public class Program
    {
        public static IPAddress IpAddress;
        public static int Port;
        public static int MaxClients;
        public static int Duration;
        public static int ConfirmTime;
        public static List<Client> AllClients = new List<Client>();
        static readonly object Locker = new object();

        static void Main(string[] args)
        {
            Console.OutputEncoding = Encoding.UTF8;
            BlackList.Load();
            IpAddress = ReadIpAddress("Введите IP адрес сервера: ");
            Port = ReadNumber("Введите порт сервера: ");
            MaxClients = ReadNumber("Введите количество лицензий: ");
            Duration = ReadNumber("Введите время работы клиента (сек): ");
            ConfirmTime = ReadNumber("Введите время подтверждения кода (сек): ");

            Thread ListenerThread = new Thread(StartServer) { IsBackground = true };
            ListenerThread.Start();
            Thread CheckThread = new Thread(CheckClients) { IsBackground = true };
            CheckThread.Start();

            WriteLine("Сервер запущен. Для списка команд введите /help", ConsoleColor.Green);
            while (true)
            {
                string Command = Console.ReadLine();
                if (Command == null)
                    break;
                SetCommand(Command.Trim());
            }
        }

        static IPAddress ReadIpAddress(string Text)
        {
            while (true)
            {
                Console.Write(Text);
                if (IPAddress.TryParse(Console.ReadLine(), out IPAddress Result))
                    return Result;
                WriteLine("Не верный IP адрес.", ConsoleColor.Red);
            }
        }

        static int ReadNumber(string Text)
        {
            while (true)
            {
                Console.Write(Text);
                if (int.TryParse(Console.ReadLine(), out int Result) && Result > 0)
                    return Result;
                WriteLine("Необходимо ввести положительное число.", ConsoleColor.Red);
            }
        }

        public static void WriteLine(string Text, ConsoleColor Color = ConsoleColor.White)
        {
            Console.ForegroundColor = Color;
            Console.WriteLine(Text);
            Console.ForegroundColor = ConsoleColor.White;
        }

        public static void StartServer()
        {
            TcpListener Listener = new TcpListener(IpAddress, Port);
            Listener.Start();
            while (true)
            {
                try
                {
                    using (TcpClient TcpClient = Listener.AcceptTcpClient())
                    {
                        NetworkStream Stream = TcpClient.GetStream();
                        byte[] Buffer = new byte[1024];
                        int Count = Stream.Read(Buffer, 0, Buffer.Length);
                        string Message = Encoding.UTF8.GetString(Buffer, 0, Count);
                        IPEndPoint EndPoint = (IPEndPoint)TcpClient.Client.RemoteEndPoint;
                        string Reply = GetReply(Message, EndPoint);
                        byte[] Data = Encoding.UTF8.GetBytes(Reply);
                        Stream.Write(Data, 0, Data.Length);
                    }
                }
                catch (Exception exp)
                {
                    WriteLine("Ошибка: " + exp.Message, ConsoleColor.Red);
                }
            }
        }

        public static string GetReply(string Message, IPEndPoint EndPoint)
        {
            string Ip = EndPoint.Address.ToString();
            string[] Data = Message.Split('|');
            if (BlackList.Contains(Ip))
            {
                WriteLine($"Клиент {Ip}:{EndPoint.Port} из чёрного списка, отказано.", ConsoleColor.Red);
                return "blocked|Ваш IP адрес находится в чёрном списке";
            }
            lock (Locker)
            {
                if (Data[0] == "token")
                {
                    if (AllClients.Count >= MaxClients)
                    {
                        WriteLine($"Клиент {Ip}:{EndPoint.Port}: нет свободных лицензий.", ConsoleColor.Yellow);
                        return "error|Нет свободных лицензий, попробуйте позже";
                    }
                    Client NewClient = new Client(Ip, EndPoint.Port);
                    AllClients.Add(NewClient);
                    WriteLine($"Подключён клиент {Ip}:{EndPoint.Port}, код {NewClient.Token}", ConsoleColor.Green);
                    return $"token|{NewClient.Token}|{NewClient.DateConnect:dd.MM.yyyy HH:mm:ss}|{NewClient.IpAddress}|{NewClient.Port}|{Duration}";
                }
                if (Data[0] == "check" && Data.Length > 1)
                {
                    Client Client = AllClients.Find(x => x.Token == Data[1]);
                    if (Client == null)
                        return "expired|Код недействителен, необходимо получить новый";
                    Client.DateCheck = DateTime.Now;
                    int Left = Duration - (int)Client.Duration().TotalSeconds;
                    return $"ok|{Left}";
                }
            }
            return "error|Неизвестная команда";
        }

        public static void CheckClients()
        {
            while (true)
            {
                lock (Locker)
                {
                    foreach (Client Client in AllClients.ToList())
                    {
                        if (Client.Duration().TotalSeconds >= Duration)
                        {
                            AllClients.Remove(Client);
                            WriteLine($"Клиент {Client.Token} отключён: истекло время работы.", ConsoleColor.Yellow);
                        }
                        else if ((DateTime.Now - Client.DateCheck).TotalSeconds >= ConfirmTime)
                        {
                            AllClients.Remove(Client);
                            WriteLine($"Клиент {Client.Token} отключён: код не подтверждён.", ConsoleColor.Yellow);
                        }
                    }
                }
                Thread.Sleep(1000);
            }
        }

        public static void SetCommand(string Command)
        {
            string[] Data = Command.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (Data.Length == 0)
                return;
            switch (Data[0])
            {
                case "/help":
                    WriteLine("/status - список подключённых клиентов");
                    WriteLine("/disconnect [код] - отключить клиента");
                    WriteLine("/ban [IP] - добавить IP адрес в чёрный список");
                    WriteLine("/unban [IP] - убрать IP адрес из чёрного списка");
                    WriteLine("/blacklist - показать чёрный список");
                    break;
                case "/status":
                    ShowClients();
                    break;
                case "/disconnect":
                    if (Data.Length < 2)
                    {
                        WriteLine("Использование: /disconnect [код]", ConsoleColor.Red);
                        break;
                    }
                    lock (Locker)
                    {
                        Client Client = AllClients.Find(x => x.Token == Data[1]);
                        if (Client == null)
                            WriteLine("Клиент с таким кодом не найден.", ConsoleColor.Red);
                        else
                        {
                            AllClients.Remove(Client);
                            WriteLine($"Клиент {Client.Token} отключён.", ConsoleColor.Green);
                        }
                    }
                    break;
                case "/ban":
                    if (Data.Length < 2 || !IPAddress.TryParse(Data[1], out _))
                    {
                        WriteLine("Использование: /ban [IP]", ConsoleColor.Red);
                        break;
                    }
                    if (BlackList.Add(Data[1]))
                    {
                        lock (Locker)
                            AllClients.RemoveAll(x => x.IpAddress == Data[1]);
                        WriteLine($"IP адрес {Data[1]} добавлен в чёрный список.", ConsoleColor.Green);
                    }
                    else
                        WriteLine("IP адрес уже в чёрном списке.", ConsoleColor.Yellow);
                    break;
                case "/unban":
                    if (Data.Length < 2)
                    {
                        WriteLine("Использование: /unban [IP]", ConsoleColor.Red);
                        break;
                    }
                    if (BlackList.Remove(Data[1]))
                        WriteLine($"IP адрес {Data[1]} убран из чёрного списка.", ConsoleColor.Green);
                    else
                        WriteLine("IP адрес не найден в чёрном списке.", ConsoleColor.Yellow);
                    break;
                case "/blacklist":
                    if (BlackList.IpAddresses.Count == 0)
                        WriteLine("Чёрный список пуст.");
                    foreach (string Ip in BlackList.IpAddresses)
                        WriteLine(Ip);
                    break;
                default:
                    WriteLine("Неизвестная команда. Введите /help", ConsoleColor.Red);
                    break;
            }
        }

        public static void ShowClients()
        {
            lock (Locker)
            {
                WriteLine($"Подключено клиентов: {AllClients.Count} из {MaxClients}", ConsoleColor.Cyan);
                foreach (Client Client in AllClients)
                {
                    TimeSpan Time = Client.Duration();
                    WriteLine($"{Client.DateConnect:dd.MM.yyyy HH:mm:ss} | {Time:hh\\:mm\\:ss} | {Client.IpAddress}:{Client.Port} | {Client.Token}");
                }
            }
        }
    }
}
