using System;
using System.Globalization;
namespace DoNotFeedTheAccess {
    internal static class Schedule {
        // The schedule rolls at 09:00. Column one is a word, columns
        // two to five are numbered. Keep the date next to its own entries.
        public static int FirstDay(int clockDay,int hour,string secondColumn) {
            int second;
            if(int.TryParse(secondColumn,out second) && second>1)return second-1;
            return Math.Max(1,clockDay-(hour<9?1:0));
        }

        // Work notices are half-open windows and can cross midnight.
        // Eligibility and the actual decision stay with the native dialog.
        public static bool Open(int from,int to,int hour) {
            if(from==to)return true;
            return from<to ? hour>=from && hour<to : hour>=from || hour<to;
        }
        public static string Hours(int from,int to) {
            return from==to?Words.Get("allHours"):Words.Get("shiftTime",
                from.ToString("00",CultureInfo.InvariantCulture)+":00",
                to.ToString("00",CultureInfo.InvariantCulture)+":00");
        }
    }
}
