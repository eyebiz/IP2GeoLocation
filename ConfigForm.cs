using System;
using System.Configuration;
using System.Windows.Forms;

namespace IP2GeoLocation
{
    public partial class ConfigForm : Form
    {
        private const string RedactedPasswordText = "[REDACTED]";
        private string encryptedPassword;
        Configuration config;

        public ConfigForm()
        {
            InitializeComponent();
            config = Logic.OpenAppConfiguration();
            tbServer.Text = config.AppSettings.Settings["SSHserver"].Value;
            tbPort.Text = config.AppSettings.Settings["Port"].Value;
            tbUsername.Text = config.AppSettings.Settings["User"].Value;
            encryptedPassword = config.AppSettings.Settings["Pass"].Value;
            tbPassword.Text = string.Empty;
            tbPassword.PlaceholderText = string.IsNullOrEmpty(encryptedPassword) ? string.Empty : RedactedPasswordText;
        }

        private void btnConfigSave_Click(object sender, EventArgs e)
        {
            string passwordToSave = string.IsNullOrEmpty(tbPassword.Text) && !string.IsNullOrEmpty(encryptedPassword)
                ? encryptedPassword
                : Logic.EncryptString(Logic.ToSecureString(tbPassword.Text));
            config = Logic.OpenAppConfiguration();
            config.AppSettings.Settings["SSHserver"].Value = tbServer.Text;
            config.AppSettings.Settings["Port"].Value = tbPort.Text;
            config.AppSettings.Settings["User"].Value = tbUsername.Text;
            config.AppSettings.Settings["Pass"].Value = passwordToSave;

            try
            {
                config.Save(ConfigurationSaveMode.Full);
                Configuration savedConfig = Logic.OpenAppConfiguration();
                if (savedConfig.AppSettings.Settings["Pass"].Value != passwordToSave)
                {
                    MessageBox.Show("The password was not saved to " + Logic.ConfigFilePath, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                this.Close();
            }
            catch (ConfigurationErrorsException ex)
            {
                MessageBox.Show("Could not save settings to " + Logic.ConfigFilePath + Environment.NewLine + ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show("Could not save settings to " + Logic.ConfigFilePath + Environment.NewLine + ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            catch (System.IO.IOException ex)
            {
                MessageBox.Show("Could not save settings to " + Logic.ConfigFilePath + Environment.NewLine + ex.Message, "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void btnConfigDiscard_Click(object sender, EventArgs e)
        {
            this.Close();
        }
    }
}
