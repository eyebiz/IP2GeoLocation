using System;
using System.IO;
using System.Reflection;
using System.Windows.Forms;

namespace IP2GeoLocation
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application
        /// </summary>
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new Form1());
        }

        public static DateTime GetLinkerTime(TimeZoneInfo target = null)
        {
            var filePath = Environment.ProcessPath;
            if (string.IsNullOrEmpty(filePath))
                throw new InvalidOperationException("Unable to determine the application executable path.");

            const int c_PeHeaderOffset = 60;
            const int c_LinkerTimestampOffset = 8;
            var buffer = new byte[2048];
            using (var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                stream.ReadExactly(buffer);

            var offset = BitConverter.ToInt32(buffer, c_PeHeaderOffset);
            var secondsSince1970 = BitConverter.ToInt32(buffer, offset + c_LinkerTimestampOffset);
            var epoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var linkTimeUtc = epoch.AddSeconds(secondsSince1970);
            var tz = target ?? TimeZoneInfo.Local;
            var localTime = TimeZoneInfo.ConvertTimeFromUtc(linkTimeUtc, tz);
            return localTime;
        }
    }
}
