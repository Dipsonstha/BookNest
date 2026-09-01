using ModelEntities.CommonEntities;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;

namespace CommonServices.DataHandling
{
    public static class StringManuplation
    {

        public static string GetNextComingDate(List<DateTime> dateTimes)
        {
            DateTime dt = DateTime.Now;
            DateTime nextDate = DateTime.MaxValue;
            foreach (var item in dateTimes)
            {
                if (item > dt && item < nextDate)
                {
                    nextDate = item;
                }
            }
            return nextDate.ToString("dd/MM/yyyy");
        }
        public static string GetFirstLastLetter(string name)
        {
            string[] names = name.Split(' ');
            string First = string.Empty;
            if (names != null)
            {
                First = names[0].Substring(0, 1);
            }
            if (names.Length == 2)
            {
                First += names[1].Substring(0, 1);
            }
            if (names.Length == 3)
            {
                First += names[2].Substring(0, 1);
            }
            return First.ToUpper();

        }
        public static int GetRandomValue(int range)
        {
            Random ran = new Random();
            int rInt = ran.Next(0, range);
            return rInt;
        }
        public static string DateChange(string date)
        {
            if (!string.IsNullOrEmpty(date))
            {
                string str = DateTime.Parse(date, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat).ToString("yyyy-MM-dd");
                return str;
            }
            return null;

        }
        public static string GetWeakDays(string datetime)
        {
            DateTime dateValue = DateTime.ParseExact(datetime, "dd/mm/yyyy", CultureInfo.InvariantCulture);
            return dateValue.DayOfWeek.ToString();
        }
        public static int[] IntArrayToInt(List<IntArray> arrayInfo)
        {
            if (arrayInfo != null || arrayInfo.Count != 0)
            {
                int i = 0;
                int[] intvals = new int[arrayInfo.Count];
                foreach (var item in arrayInfo)
                {
                    intvals[i] = item.IntValue;
                    i++;
                }
                return intvals;
            }
            return null;
        }
        public static string BoolToString(bool istrue)
        {
            if (istrue)
                return "YES";
            else
                return "NO";
        }

        public static TimeZoneInfo GetTimeZone(string timezone)
        {
            ReadOnlyCollection<TimeZoneInfo> tm = TimeZoneInfo.GetSystemTimeZones();
            foreach (var tz in tm)
            {
                if (tz.BaseUtcOffset.ToString().Contains(timezone))
                {
                    return tz;
                }
            }

            return null;
        }

        public static string RemoveTime(string dt)
        {
            string[] datetime = dt.Split("T");
            try
            {
                DateTime dtonly = DateTime.Parse(datetime[0]);
                string str = dtonly.ToString("dd/MM/yyyy");
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }

        public static DateTime ConvertToFlightDate(string dt)
        {
            // let convert the string date to DateTime and change into UTC
            DateTime systemDate = Convert.ToDateTime(dt);
            DateTime myutc = systemDate.ToUniversalTime();

            // let get the Time Zone From Given Date
            string[] time = new string[2];
            if (dt.Contains('+'))
            {
                time = dt.Split('+');
            }
            else if (dt.Contains('-'))
            {
                time = dt.Split('-');
            }
            TimeZoneInfo timeZone = GetTimeZone(time[1]);
            DateTime myActualTime = TimeZoneInfo.ConvertTime(myutc, timeZone);
            return myActualTime;
        }
        public static string FlightDate(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = ConvertToFlightDate(dt).ToString("dd/MM/yyyy");
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string RemoveSpecialCharacters(this string str)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char c in str)
            {
                if ((c >= '0' && c <= '9') || (c >= 'A' && c <= 'Z') || (c >= 'a' && c <= 'z') || c == '.' || c == '_')
                {
                    sb.Append(c);
                }
            }
            return sb.ToString();
        }
        public static string ArrayToString(string[] intarray)
        {
            try
            {
                ArrayList arrayList = new ArrayList();
                foreach (var item in intarray)
                {
                    if (!string.IsNullOrEmpty(item))
                    {
                        arrayList.Add(item);
                    }
                }
                string[] newarray = new string[arrayList.Count];
                for (int i = 0; i < newarray.Length; i++)
                {
                    newarray[i] = arrayList[i] as string;
                }

                string builder = string.Join(",", newarray);
                return builder.ToString();
            }
            catch
            {
                return string.Empty;
            }

        }
        public static string GuidArrayToString(Guid[] guidarray)
        {
            try
            {
                if (guidarray == null || guidarray.Length == 0)
                {
                    return string.Empty;
                }
                ArrayList arrayList = new ArrayList();
                foreach (var item in guidarray)
                {
                    //if (Guid.Empty != item)
                    //{
                    arrayList.Add(item);
                    //  }
                }
                string[] newarray = new string[arrayList.Count];
                for (int i = 0; i < newarray.Length; i++)
                {
                    newarray[i] = arrayList[i].ToString();
                }

                string builder = string.Join(",", newarray);
                return builder.ToString();
            }
            catch
            {
                return string.Empty;
            }

        }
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
        public static string[] GetArray(string value, string seperater)
        {
            if (value == null)
            {
                return null;
            }
            List<string> lststr = new List<string>();
            string[] values = Regex.Split(value, @"\" + seperater);
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i].Trim()))
                {
                    lststr.Add(values[i].Trim());
                }
            }
            return lststr.ToArray();
        }
        public static decimal GetPercentageoldtonewprice(decimal OldPrice, decimal price)
        {
            decimal discount = OldPrice - price;
            discount = (discount / OldPrice) * 100;
            return decimal.Round(discount, 2);
        }
        public static string[] GetArray(string value)
        {
            if (value == null)
            {
                return null;
            }
            string seperater = ",";
            List<string> lststr = new List<string>();
            string[] values = Regex.Split(value, @"\" + seperater);
            for (int i = 0; i < values.Length; i++)
            {
                if (!string.IsNullOrEmpty(values[i].Trim()))
                {
                    lststr.Add(values[i].Trim());
                }
            }
            return lststr.ToArray();
        }
        public static string ArrayToString(int[] intarray)
        {
            try
            {
                if (intarray == null || intarray.Length == 0)
                {
                    return string.Empty;
                }
                ArrayList arrayList = new ArrayList();
                foreach (var item in intarray)
                {
                    if (item != 0)
                    {
                        arrayList.Add(item);
                    }
                }
                string[] newarray = new string[arrayList.Count];
                for (int i = 0; i < newarray.Length; i++)
                {
                    newarray[i] = arrayList[i].ToString();
                }

                string builder = string.Join(",", newarray);
                return builder.ToString();
            }
            catch
            {
                return string.Empty;
            }

        }
        public static int[] StringToArrayInt(string str)
        {
            try
            {
                string[] arr = str.Split(',');
                int[] intarr = new int[arr.Length];
                for (int i = 0; i < intarr.Length; i++)
                {
                    intarr[i] = int.Parse(arr[i]);
                }
                return intarr;
            }
            catch (Exception)
            {

                return null;
            }

        }
        public static Guid[] StringToArrayGuid(string str)
        {
            try
            {
                string[] arr = str.Split(',');
                Guid[] guidarr = new Guid[arr.Length];
                for (int i = 0; i < guidarr.Length; i++)
                {
                    guidarr[i] = Guid.Parse(arr[i]);
                }
                return guidarr;
            }
            catch (Exception)
            {
                return null;
            }

        }
        public static string SqlDateConvert(DateTime dateTime)
        {
            string str = null;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                str = dateTime.ToString();
                return str;
            }
            catch (Exception ex)
            {

                str = ex.Message;
                return null;
            }
        }
        public static string ChangeUKtoNormal(string dateTime)
        {
            string str = null;
            try
            {
                DateTime dt = DateTime.Parse(dateTime, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                if (dt == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                str = dt.ToString("MM/dd/yyyy");
                return str;
            }
            catch (Exception ex)
            {

                str = ex.Message;
                return null;
            }
        }
        public static DateTime? SqlDateValid(string dateTime)
        {
            try
            {
                DateTime dt = DateTime.Parse(dateTime, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                if (dt == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                return dt;
            }
            catch (Exception ex)
            {

                string str = ex.Message;
                return null;
            }
        }
        public static DateTime? SqlDateValid(DateTime dateTime)
        {
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                return dateTime;
            }
            catch (Exception ex)
            {

                string str = ex.Message;
                return null;
            }
        }
        public static DateTime? SqlFilterFromDate(string dateTime)
        {
            try
            {
                DateTime dt = DateTime.Parse(dateTime, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat).AddDays(-1);
                if (dt == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                return dt;
            }
            catch (Exception ex)
            {

                string str = ex.Message;
                return null;
            }
        }
        public static DateTime? SqlFilterToDate(string dateTime)
        {
            try
            {

                DateTime dt = DateTime.Parse(dateTime, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat).AddDays(1);
                if (dt == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return null;
                }
                return dt;
            }
            catch (Exception ex)
            {

                string str = ex.Message;
                return null;
            }
        }
        public static string ConvertDateMMMMddYYYY(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("MMMM dd yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string ConvertDateddMMMyyyy(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dd-MMM-yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string ConvertDateddMMMyyyy(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dd-MMM-yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string ConvertDate(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {

                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("MM/dd/yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string ConvertDate(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dd/MM/yyyy");
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        //YYYY-MM-DD to DD/MM/YYYY
        public static DateTime ConvertStringtoDate(string dt)
        {
            string[] datearrray = dt.Split("-");
            try
            {
                DateTime dateTime = DateTime.Parse(datearrray[2] + "/" + datearrray[1] + "/" + datearrray[0]);
                return dateTime;
            }
            catch (Exception)
            {
                return DateTime.Now;
            }
        }
        public static string AddSpaceInAPICosting(string price)
        {
            string str = string.Empty;
            if (!string.IsNullOrEmpty(price))
            {
                str = price.Substring(0, 3) + " " + price.Substring(3);
            }
            return str;
        }
        public static string FindCurrencyFromAPICosting(string price)
        {
            string str = string.Empty;
            if (!string.IsNullOrEmpty(price))
            {
                str = price.Substring(0, 3);
            }
            return str;
        }
        public static string AddSpaceBeforeCapitalLetter(string str1)
        {
            string str = string.Empty;
            if (!string.IsNullOrEmpty(str1))
            {
                str = string.Concat(str1.Select(x => Char.IsUpper(x) ? " " + x : x.ToString())).TrimStart(' ');
            }
            return str;
        }

        public static string ConvertFlightDateFromTime(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = ConvertToFlightDate(dt).ToString("HH:mm");
                //str = dateTime.ToString("HH:mm");
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string ConvertDateFromTime(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("HH:mm");
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string GetDiffTime(string dt, string dt1)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                DateTime dateTime1 = DateTime.Parse(dt1);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                if (dateTime1 == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                dateTime = dateTime.ToUniversalTime();
                dateTime1 = dateTime1.ToUniversalTime();
                TimeSpan diff = dateTime - dateTime1;
                string[] tim = diff.ToString().Split(':');
                if (tim[0] != "00")
                {
                    str = tim[0] + " H ";
                }
                if (tim[1] != "00")
                {
                    str = str + tim[1] + " M ";
                }
                return str.Replace("-", string.Empty);
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string ConvertSearchFlightDate(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dd MMM yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string ConvertFlightDate(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string GetDayDate(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("dd");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string GetMonth(string dt)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                str = dateTime.ToString("MMM");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string DateChangeDuetoTime(string dt, string depttime, string arrtime)
        {
            string str = string.Empty;
            try
            {
                DateTime dateTime = DateTime.Parse(dt, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return str;
                }
                if (!string.IsNullOrEmpty(depttime) && !string.IsNullOrEmpty(arrtime))
                {
                    string[] dtime = depttime.Split(':');
                    string[] atime = arrtime.Split(':');
                    if (Convert.ToInt32(dtime[0]) > Convert.ToInt32(atime[0]))
                    {
                        dateTime = dateTime.AddDays(1);
                    }
                }
                else
                {
                    return str;
                }

                str = dateTime.ToString();
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static int GetAgeByDate(string dt)
        {
            int Years = 0;
            try
            {
                DateTime dateTime = DateTime.Parse(dt);

                Years = new DateTime(DateTime.Now.Subtract(dateTime).Ticks).Year - 1;
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM") || dateTime == DateTime.Parse("01/01/1900"))
                {
                    return Years;
                }

                return Years;
            }
            catch (Exception)
            {

                return Years;
            }
        }
        public static string TimeAgo(DateTime datetime)
        {
            const int SECOND = 1;
            const int MINUTE = 60 * SECOND;
            const int HOUR = 60 * MINUTE;
            const int DAY = 24 * HOUR;
            const int MONTH = 30 * DAY;

            var ts = new TimeSpan(DateTime.UtcNow.Ticks - datetime.Ticks);
            double delta = Math.Abs(ts.TotalSeconds);

            if (delta < 1 * MINUTE)
                return ts.Seconds == 1 ? "one second ago" : ts.Seconds + " seconds ago";

            if (delta < 2 * MINUTE)
                return "a minute ago";

            if (delta < 45 * MINUTE)
                return ts.Minutes + " minutes ago";

            if (delta < 90 * MINUTE)
                return "an hour ago";

            if (delta < 24 * HOUR)
                return ts.Hours + " hours ago";

            if (delta < 48 * HOUR)
                return "Yesterday";

            if (delta < 30 * DAY)
                return ts.Days + " days ago";

            if (delta < 12 * MONTH)
            {
                int months = Convert.ToInt32(Math.Floor((double)ts.Days / 30));
                return months <= 1 ? "one month ago" : months + " months ago";
            }
            else
            {
                int years = Convert.ToInt32(Math.Floor((double)ts.Days / 365));
                return years <= 1 ? "one year ago" : years + " years ago";
            }
        }
        public static string GetYearOnly(string date)
        {
            try
            {
                DateTime dt = DateTime.Parse(date);
                string y = dt.Year.ToString();
                return y;
            }
            catch (Exception)
            {
                return string.Empty;
            }

        }
        public static string DateTimePluginFormat(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                //hh:mm:ss:tt
                str = string.Format("{0:dd/MM/yyyy}", dateTime);
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string DateTimePluginFormatWithTime(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                //hh:mm:ss:tt
                str = string.Format("{0:dd/mm/yyyy hh:mm:ss:tt}", dateTime);
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string DateTimePluginFormatWithTime(string dt)
        {
            string str = string.Empty;
            DateTime dateTime = DateTime.Parse(dt);
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                //hh:mm:ss:tt
                str = string.Format("{0:dd/mm/yyyy hh:mm:ss:tt}", dateTime);
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }


        public static string LongDateForManually(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDate(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy hh:mm tt");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDateWithoutTime(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy ");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDate(string dt)
        {
            if (string.IsNullOrEmpty(dt))
            {
                return string.Empty;
            }
            string str = string.Empty;
            DateTime dateTime = DateTime.Parse(dt);
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy HH:mm");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDateWithoutTime(string dt)
        {
            if (string.IsNullOrEmpty(dt))
            {
                return string.Empty;
            }
            string str = string.Empty;
            DateTime dateTime = DateTime.Parse(dt);
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dddd, dd MMMM yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDateInNumber24HR(string dt)
        {
            if (string.IsNullOrEmpty(dt))
            {
                return string.Empty;
            }
            string str = string.Empty;
            DateTime dateTime = DateTime.Parse(dt);
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dd/mm/yyyy HH:MM");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDateInNumber24HR(DateTime dateTime)
        {
            string str = string.Empty;
            try
            {
                if (dateTime == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dateTime.ToString("dd/MM/yyyy HH:MM");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }
        public static string LongDateForManual(DateTime dt)
        {

            string str = string.Empty;
            try
            {
                if (dt == DateTime.Parse("1/1/0001 12:00:00 AM"))
                {
                    return str;
                }
                str = dt.ToString("dddd, dd MMMM yyyy");
                return str;
            }
            catch (Exception)
            {

                return string.Empty;
            }
        }

        public static bool IsFileOrImage(string str)
        {
            string[] imgTypes = new string[] { "png", "jpg", "gif", "jpeg" };
            string[] documentsTypes = new string[] { "doc", "docx", "xls", "xlsx", "pdf", "ppt", "pptx" };

            int lastIndex = str.LastIndexOf('.');
            var ext = (str.Substring(lastIndex + 1));
            if (imgTypes.Where(x => x == ext).Any())
            {
                return false;
            }
            else if (documentsTypes.Where(x => x == ext).Any())
            {
                return true;
            }

            return false;
        }
        public static string DateTimeXMLReqFormat(string dateTime)
        {
            string str = string.Empty;
            try
            {
                //str = DateTime.ParseExact(dateTime, "yyyy-MM-ddTHH:mm:ss",null).ToString();
                //DateTime tempDateTime = Convert.ToDateTime(dateTime);
                DateTime dt = DateTime.Parse(dateTime, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                str = string.Format("{0:yyyy-MM-ddTHH:mm:ss}", dt);
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }
        }
        public static string SSRDateFormate(string date)
        {
            string str = string.Empty;
            try
            {
                DateTime dt = DateTime.Parse(date, CultureInfo.GetCultureInfo("en-GB").DateTimeFormat);
                str = dt.ToString("dd-MMM-yy").ToUpper();
                str = str.Replace("-", string.Empty);
                return str;
            }
            catch (Exception)
            {
                return string.Empty;
            }

        }
        public static string AgeCategory(string age)
        {
            int agetoconvert = Int32.Parse(age);
            if (agetoconvert > 0 && agetoconvert < 2)
            {
                return "INF";
            }
            else if (agetoconvert > 2 && agetoconvert < 15)
            {
                return "CNN";
            }
            else
            {
                return "ADT";
            }

        }

        public static string GetNewFileName(string filenamestart, string fileExtension)
        {
            string strFileName = string.Empty;
            strFileName = DateTime.Now.ToString().
                Replace(" ", string.Empty).
                Replace("/", "-").Replace(":", "-");
            Random ran = new Random();
            strFileName = $"{filenamestart}_{ran.Next(0, 100)}_{strFileName}.{fileExtension}";
            return strFileName;
        }

        public static string GenerateSlug(this string phrase)
        {
            string empty = string.Empty;
            string str = phrase.RemoveDiacritics().ToLower();
            // invalid chars           
            str = Regex.Replace(str, @"[^a-z0-9\s-]", empty);
            // convert multiple spaces into one space   
            str = Regex.Replace(str, @"\s+", " ").Trim();
            if (str == empty)
            {
                str = phrase;
                str = str.Replace("(", empty);
                str = str.Replace(")", empty);
            }
            // cut and trim 
            str = str.Substring(0, str.Length <= 60 ? str.Length : 60).Trim();
            str = Regex.Replace(str, @"\s", "-"); // hyphens   
            return str;
        }
        public static string RemoveDiacritics(this string text)
        {
            var s = new string(text.Normalize(NormalizationForm.FormD)
                .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
                .ToArray());

            return s.Normalize(NormalizationForm.FormC);
        }
        public static void Checkfile(string rootdir, string filename)
        {
            if (!System.IO.File.Exists($"{rootdir}/Views/Home/{filename}"))
            {
                var file = System.IO.File.Create($"{rootdir}/Views/Home/{filename}");
                file.Close();
                if (!System.IO.File.Exists($"{rootdir}/Views/Preview/{filename}"))
                {
                    var pfile = System.IO.File.Create($"{rootdir}/Views/Home/{filename}");
                    pfile.Close();
                }
            }
        }
        public static string SubTractTwo(string str1, string str2)
        {
            string str = string.Empty;

            if (!string.IsNullOrEmpty(str1) && !string.IsNullOrEmpty(str2))
            {
                string substr = str1.Substring(0, 3);
                str = (decimal.Parse(str1.Substring(3)) - decimal.Parse(str2.Substring(3))).ToString();
                str = substr + " " + str;
            }

            return str;
        }
        public static string AddTwoNumberFromString(string str1, string str2)
        {
            string str = string.Empty;

            if (!string.IsNullOrEmpty(str1) && !string.IsNullOrEmpty(str2))
            {
                string substr = str1.Substring(0, 3);
                str = (decimal.Parse(str1.Substring(3)) + decimal.Parse(str2.Substring(3))).ToString();
                str = substr + " " + str;
            }

            return str;
        }
        public static string HtmlID(Guid id, int i)
        {
            string strid = id.ToString() + "_" + i;
            return strid;
        }
        public static string CheckExtention(string Files)
        {
            char delieter = '.';
            string MediaExtention = Files.Split(delieter).Last().ToLower();
            string[] ImgTypes = new string[] { "png", "jpg", "gif", "jpeg" };
            string[] VideoTypes = new string[] { "mp4", "flv", "mkv", "3gp" };
            string[] documentsTypes = new string[] { "doc", "docx", "xls", "xlsx", "pdf", "ppt", "pptx" };
            string[] collTypes = new string[] { "zip", "rar", "tar" };
            string MediaType = string.Empty;
            if (ImgTypes.Contains(MediaExtention))
            {
                MediaType = "Image";
            }
            else if (documentsTypes.Contains(MediaExtention))
            {
                MediaType = "File";
            }
            else if (collTypes.Contains(MediaExtention))
            {
                MediaType = "Compressed";
            }
            else if (VideoTypes.Contains(MediaExtention))
            {
                MediaType = "Video";
            }
            else
            {
                MediaType = "Unknown";
            }
            return MediaType;
        }
    }
}
