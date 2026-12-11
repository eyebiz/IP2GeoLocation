using System.Text.Json;
using System.Text.Json.Serialization;
using Renci.SshNet;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Net.NetworkInformation;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace IP2GeoLocation
{
    class Logic
    {
        public static string ConfigFilePath => Path.Combine(AppContext.BaseDirectory, "IP2GeoLocation.config");

        private static readonly HttpClient httpClient = new HttpClient();
        static byte[] entropy = Encoding.Unicode.GetBytes("SaltMeUpForThisSoundsGood");

        public static string EncryptString(SecureString input)
        {
            byte[] encryptedData = ProtectedData.Protect(
                Encoding.Unicode.GetBytes(ToInsecureString(input)),
                entropy,
                DataProtectionScope.CurrentUser);
            return Convert.ToBase64String(encryptedData);
        }

        public static SecureString DecryptString(string encryptedData)
        {
            if (string.IsNullOrEmpty(encryptedData))
            {
                return ToSecureString(string.Empty);
            }

            byte[] decryptedData = ProtectedData.Unprotect(
                Convert.FromBase64String(encryptedData),
                entropy,
                DataProtectionScope.CurrentUser);
            return ToSecureString(Encoding.Unicode.GetString(decryptedData));
        }

        public static SecureString ToSecureString(string input)
        {
            SecureString secure = new SecureString();
            foreach (char c in input)
            {
                secure.AppendChar(c);
            }
            secure.MakeReadOnly();
            return secure;
        }

        public static string ToInsecureString(SecureString input)
        {
            string returnValue = string.Empty;
            IntPtr ptr = System.Runtime.InteropServices.Marshal.SecureStringToBSTR(input);
            try
            {
                returnValue = System.Runtime.InteropServices.Marshal.PtrToStringBSTR(ptr);
            }
            finally
            {
                System.Runtime.InteropServices.Marshal.ZeroFreeBSTR(ptr);
            }
            return returnValue;
        }

        public static Configuration OpenAppConfiguration()
        {
            var configFileMap = new ExeConfigurationFileMap { ExeConfigFilename = ConfigFilePath };
            return ConfigurationManager.OpenMappedExeConfiguration(configFileMap, ConfigurationUserLevel.None);
        }

        public void EnsureAppConfig()
        {
            string previousConfigPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "IP2GeoLocation",
                "IP2GeoLocation.config");

            if (File.Exists(ConfigFilePath))
            {
                Configuration portableConfig = OpenAppConfiguration();
                string portablePassword = portableConfig.AppSettings.Settings["Pass"].Value;
                if (!string.IsNullOrEmpty(portablePassword) && portablePassword != "secret-pass")
                {
                    return;
                }
            }

            if (File.Exists(previousConfigPath))
            {
                var previousConfigMap = new ExeConfigurationFileMap { ExeConfigFilename = previousConfigPath };
                Configuration previousConfig = ConfigurationManager.OpenMappedExeConfiguration(previousConfigMap, ConfigurationUserLevel.None);
                string previousPassword = previousConfig.AppSettings.Settings["Pass"].Value;
                if (!string.IsNullOrEmpty(previousPassword) && previousPassword != "secret-pass")
                {
                    File.Copy(previousConfigPath, ConfigFilePath, true);
                    return;
                }
            }

            if (File.Exists(ConfigFilePath))
            {
                return;
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"utf-8\" ?>");
            sb.AppendLine("<configuration>");
            sb.AppendLine("  <appSettings>");
            sb.AppendLine("    <add key=\"SSHserver\" value=\"10.0.0.1\" />");
            sb.AppendLine("    <add key=\"Port\" value=\"42022\" />");
            sb.AppendLine("    <add key=\"User\" value=\"root\" />");
            sb.AppendLine("    <add key=\"Pass\" value=\"\" />");
            sb.AppendLine("  </appSettings>");
            sb.AppendLine("</configuration>");
            File.WriteAllText(ConfigFilePath, sb.ToString());
        }

        public bool ValidateIPv4(string ipString)
        {
            if (ipString.Count(c => c == '.') != 3) return false;
            if (ipString.StartsWith("192.168.") || ipString.StartsWith("10.")) return false; // Remove LAN addresses
            return IPAddress.TryParse(ipString, out IPAddress address);
        }

        public string PingIP(string ip)
        {
            Ping p = new Ping();
            PingReply r;
            r = p.Send(ip);

            if (r.Status == IPStatus.Success)
            {
                 return "Ping to " + ip + " successful."
                   + " Response time: " + r.RoundtripTime.ToString() + " ms";
            }
            return "No response from " +ip;
        }

        public List<string> GetInfoFromSSHServer(SshClient client, string game)
        {
            SshCommand output;
            switch (game)
            {
                case "EA NHL":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep sport=3659 | awk '{print $7}' | sed 's/dst=//g'");
                    break;
                case "Destiny 2":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep sport=3097 | awk '{print $7}' | sed 's/dst=//g'");
                    break;
                case "Warframe":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep 'sport=495.' | awk '{print $7}' | sed 's/dst=//g'");
                    break;
                case "PS4 Party":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep src=10.0.0.104 | grep -v sport=3478 | grep -v sport=443 | grep -v dst=10.0.0.1 | awk '{print $7}' | sed 's/dst=//g'");
                    break;
                case "Note5":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep sport=8999 | awk '{print $7}' | sed 's/dst=//g'");
                    break;
                case "HTTPS":
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep dport=443 | awk '{print $8}' | sed 's/dst=//g'");
                    break;
                default:
                    output = client.RunCommand("cat /proc/net/nf_conntrack | grep sport=3659 | awk '{print $7}' | sed 's/dst=//g'");
                    break;
            }
            //var splitString = output.Result.Split(new[] { "\n" }, StringSplitOptions.None);
            var unsortedIPs = output.Result.Split('\n').ToList();
            //var unsortedIPs = output.Result.Split(new[] { "\n" }, StringSplitOptions.None).ToList();
            unsortedIPs.RemoveAll(elem => !ValidateIPv4(elem));
            unsortedIPs = unsortedIPs.Distinct().ToList();
            var sortedIPs = unsortedIPs
                .Select(Version.Parse)
                .OrderBy(arg => arg)
                .Select(arg => arg.ToString())
                .ToList();
            return sortedIPs;
        }

        public async Task<IpInfo> GetIpInfoAsync(string ip)
        {
            IpInfo ipInfo = new IpInfo();
            try
            {
                string info = await httpClient.GetStringAsync("http://ipinfo.io/" + ip);
                ipInfo = JsonSerializer.Deserialize<IpInfo>(info);

                // Insert full country name
                RegionInfo myRI1 = new RegionInfo(ipInfo.Country);
                ipInfo.Country = myRI1.EnglishName;
            }
            catch (Exception)
            {
            }
            return ipInfo;

        }

        public class IpInfo
        {

            [JsonPropertyName("ip")]
            public string IP { get; set; }

            [JsonPropertyName("hostname")]
            public string Hostname { get; set; } = "N/A";

            [JsonPropertyName("city")]
            public string City { get; set; } = "N/A";

            [JsonPropertyName("region")]
            public string Region { get; set; } = "N/A";

            [JsonPropertyName("country")]
            public string Country { get; set; } = "N/A";

            [JsonPropertyName("loc")]
            public string Loc { get; set; } = "N/A";

            [JsonPropertyName("org")]
            public string Org { get; set; } = "N/A";

            [JsonPropertyName("postal")]
            public string Postal { get; set; } = "N/A";
        }

    }
}
