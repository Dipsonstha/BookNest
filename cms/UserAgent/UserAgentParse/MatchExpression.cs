using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace UserAgent.UserAgentParse
{
    public class MatchExpression
    {
        public List<Regex> Regexes { get; set; }
        public Action<Match, object> Action { get; set; }
    }
}
