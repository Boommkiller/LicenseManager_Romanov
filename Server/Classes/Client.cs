using System;

namespace Server.Classes
{
    public class Client
    {
        public string Token { get; set; }
        public string IpAddress { get; set; }
        public int Port { get; set; }
        public DateTime DateConnect { get; set; }
        public DateTime DateCheck { get; set; }

        public Client(string IpAddress, int Port)
        {
            this.IpAddress = IpAddress;
            this.Port = Port;
            Token = GenerateToken();
            DateConnect = DateTime.Now;
            DateCheck = DateTime.Now;
        }

        public static string GenerateToken()
        {
            const string Chars = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789";
            Random random = new Random();
            char[] token = new char[12];
            for (int i = 0; i < token.Length; i++)
                token[i] = Chars[random.Next(Chars.Length)];
            return new string(token);
        }

        public TimeSpan Duration()
        {
            return DateTime.Now - DateConnect;
        }
    }
}
