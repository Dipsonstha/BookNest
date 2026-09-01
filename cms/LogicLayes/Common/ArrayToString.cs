using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace LogicLayers.Common
{
    public static class ArrayToString
    {
        public static string GetString(string[] value)
        {
            string files = string.Empty;
            for (int i = 0; i < value.Length; i++)
            {
                if (value[i] != string.Empty)
                {
                    files = files + "," + value[i];
                }
            }
            files = files.Substring(1);
            return files;
        }
        public static string[] GetArray(string value)
        {
            if (value == null)
            {
                return null;
            }
            string[] values = value.Split(',');
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = values[i].Trim();
            }
            return values;
        }
        public static string[] GetArray(string value, string seperater)
        {
            if (value == null)
            {
                return null;
            }
            string[] values = Regex.Split(value, @"\"+ seperater);
            for (int i = 0; i < values.Length; i++)
            {
                values[i] = values[i].Trim();
            }
            return values;
        }
        public static Guid StringtoGuid(string strGuid)
        {
            Guid objGuid = Guid.Empty;
            if (Guid.TryParse(strGuid, out objGuid))
            {
                return objGuid;
            }
            return objGuid;
        }
    }
}
