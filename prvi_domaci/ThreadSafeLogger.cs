using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;

namespace prvi_domaci
{
    public static class ThreadSafeLogger
    {
        private static readonly object _logLock = new object();

        public static void Log(string message)
        {
            lock (_logLock)
            {
                Console.WriteLine($"[{DateTime.Now.ToString("dd-MM-yyyy HH-mm-ss")}] [Nit: {Thread.CurrentThread.ManagedThreadId}] - {message}");
            }
        }
    }
}
