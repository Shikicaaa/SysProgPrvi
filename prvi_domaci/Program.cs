using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.IO;

namespace prvi_domaci
{
    class Program
    {
        static void Main(string[] args)
        {
            var projectDir = Directory.GetParent(AppDomain.CurrentDomain.BaseDirectory).Parent.Parent.FullName;
            var rootDir = Path.Combine(projectDir, "web_files");
            Console.WriteLine(rootDir);
            if (!Directory.Exists(rootDir))
            {
                Directory.CreateDirectory(rootDir);
                Console.WriteLine($"Root file didnt exist, we created one. Please insert files/items inside it.");
            }

            var server = new WebServer("http://localhost:5050/", rootDir);

            try
            {
                server.Start();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Couldn't start server: {ex.Message}");
            }
        }
    }
}
