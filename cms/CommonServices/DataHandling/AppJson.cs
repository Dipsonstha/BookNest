using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Threading.Tasks;

namespace CommonServices.DataHandling
{
    public class AppJson
    {
        private static bool IsValidJson(string strInput)
        {
            if (string.IsNullOrWhiteSpace(strInput)) { return false; }
            strInput = strInput.Trim();
            if ((strInput.StartsWith("{") && strInput.EndsWith("}")) || //For object
                (strInput.StartsWith("[") && strInput.EndsWith("]"))) //For array
            {
                try
                {
                    var obj = JToken.Parse(strInput);
                    return true;
                }
                catch (JsonReaderException jex)
                {
                    //Exception in parsing json
                    Console.WriteLine(jex.Message);
                    return false;
                }
                catch (Exception ex) //some other exception
                {
                    Console.WriteLine(ex.ToString());
                    return false;
                }
            }
            else
            {
                return false;
            }
        }
        public async Task<T> Deserialize<T>(string strjson)
        {
            try
            {
                if (string.IsNullOrEmpty(strjson))
                {
                    return default(T);
                }
                if (IsValidJson(strjson))
                {
                    var options = new JsonSerializerOptions()
                    {
                        NumberHandling = JsonNumberHandling.AllowReadingFromString | JsonNumberHandling.WriteAsString,
                        PropertyNameCaseInsensitive = true
                    };
                    T objT = await Task.Factory.StartNew(() => System.Text.Json.JsonSerializer.Deserialize<T>(strjson, options));
                    if (objT == null)
                    {
                        return default(T);
                    }
                    return objT;
                }
                return default;

            }
            catch (Exception)
            {
                return default;
            }
        }
        public string Serialize(object obj)
        {
            string result = System.Text.Json.JsonSerializer.Serialize(obj);
            return result;
        }
    }
}
