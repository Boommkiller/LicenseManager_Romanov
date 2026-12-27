using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Server.Classes
{
    public static class BlackList
    {
        static readonly string FileName = "blacklist.txt";
        public static List<string> IpAddresses = new List<string>();

        public static void Load()
        {
            if (File.Exists(FileName))
                IpAddresses = File.ReadAllLines(FileName).Where(x => x.Trim() != "").ToList();
        }

        public static void Save()
        {
            File.WriteAllLines(FileName, IpAddresses);
        }

        public static bool Contains(string IpAddress)
        {
            return IpAddresses.Contains(IpAddress);
        }

        public static bool Add(string IpAddress)
        {
            if (Contains(IpAddress))
                return false;
            IpAddresses.Add(IpAddress);
            Save();
            return true;
        }

        public static bool Remove(string IpAddress)
        {
            bool Result = IpAddresses.Remove(IpAddress);
            if (Result)
                Save();
            return Result;
        }
    }
}
