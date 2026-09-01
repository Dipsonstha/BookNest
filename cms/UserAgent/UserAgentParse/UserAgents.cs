using System;
using System.Collections.Generic;
using System.Text;

namespace UserAgent.UserAgentParse
{
    public class UserAgents
    {
        private string _userAgent;
        private ClientBrowser _browser;
        public ClientBrowser Browser
        {
            get
            {
                if (_browser == null)
                {
                    _browser = new ClientBrowser(_userAgent);
                }
                return _browser;
            }
        }
        public string Devices
        {
            get
            {
                string os = OS.Name +" " + OS.Version;
                string browser = Browser.Name +" " + Browser.Version;
                return os + "-" + browser;
            }
        }
        private ClientOS _os;
        public ClientOS OS
        {
            get
            {
                if (_os == null)
                {
                    _os = new ClientOS(_userAgent);
                }
                return _os;
            }
        }
        public UserAgents(string userAgent)
        {
            _userAgent = userAgent;
        }
    }
}
